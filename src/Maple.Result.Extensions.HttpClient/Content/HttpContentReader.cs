// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System;
using System.IO;
using System.IO.Pipelines;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;

namespace Maple.Results.Extensions.HttpClient.Content;

/// <summary>
///     Reads the content of a response as text or as <i>JSON</i>, in the character set that its <c>Content-Type</c> header names.
/// </summary>
/// <remarks>
///     A character set that the runtime does not know (e.g., <c>windows-1252</c> without its provider, or the misspelt <c>utf8</c>) or does
///     not support (<c>utf-7</c>) counts as none: the text is read in the encoding of a byte order mark, else as UTF-8.
///     <see cref="HttpContent.ReadAsStringAsync(CancellationToken)" /> throws for it, which would turn the error page of a proxy into an
///     exception.
/// </remarks>
internal static class HttpContentReader
{
    #region consts

    private const int InitialBufferSize = 16 * 1024;

    // The order of FindByteOrderMarkEncoding: the mark of UTF-32 little endian starts with that of UTF-16 little endian.
    private static readonly Encoding[] ByteOrderMarkEncodings = [Encoding.UTF8, Encoding.UTF32, Encoding.Unicode, Encoding.BigEndianUnicode];

    #endregion

    /// <summary>
    ///     Whether the content is known to be empty without reading it: its length is zero.
    /// </summary>
    /// <remarks>The length of a content that is streamed (e.g., a chunked response) is not known; such a content is not empty here.</remarks>
    internal static bool IsEmpty(HttpContent content)
    {
        return content.Headers.ContentLength == 0;
    }

    /// <summary>
    ///     Whether the exception of a read from the stream of a content means that its body is corrupt.
    /// </summary>
    /// <remarks>
    ///     The stream of a <i>Brotli</i> body throws an <see cref="InvalidOperationException" /> for it, and those of the other formats an
    ///     <see cref="InvalidDataException" />. Only for a read from the stream does the type mean this; elsewhere, it is a bug in the
    ///     code of the caller, as an <see cref="ObjectDisposedException" /> is everywhere.
    /// </remarks>
    internal static bool IsCorruptBody(InvalidOperationException exception)
    {
        return exception is not ObjectDisposedException;
    }

    /// <summary>
    ///     Reads the content as <i>JSON</i> from its stream, which is disposed afterwards; a content without bytes is empty.
    /// </summary>
    /// <remarks>
    ///     That a streamed content (e.g., a chunked response) is empty is known only after it is read: the first bytes are looked at
    ///     before the serializer reads them, so an empty content is told from one that is not <i>JSON</i>.
    /// </remarks>
    /// <returns>The value, which is <see langword="null" /> for the <i>JSON</i> value <c>null</c>, or that the content is empty.</returns>
    /// <exception cref="InvalidDataException">If the content is compressed and corrupt.</exception>
    /// <exception cref="JsonException">If the content is not <i>JSON</i> or not a <typeparamref name="T" />.</exception>
    internal static async Task<JsonContentValue<T>> ReadJsonAsync<T>(HttpContent content, JsonTypeInfo<T> jsonTypeInfo, CancellationToken cancellationToken)
    {
        var stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var utf8Stream = ToUtf8(stream, content);

        // The reader disposes the stream when it is completed. The serializer reads from it too, so a corrupt body is noticed inside the
        // reader, where no converter of the caller runs.
        var streamReader = PipeReader.Create(utf8Stream);
        var reader = new ContentPipeReader(streamReader);
        try
        {
            var readResult = await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
            var isEmpty = readResult.Buffer.IsEmpty
                && readResult.IsCompleted;

            // Nothing is consumed: the serializer reads the same bytes.
            reader.AdvanceTo(readResult.Buffer.Start);
            if (isEmpty)
                return new JsonContentValue<T>(default, true);

            var value = await JsonSerializer.DeserializeAsync(reader, jsonTypeInfo, cancellationToken).ConfigureAwait(false);

            return new JsonContentValue<T>(value, false);
        }
        finally
        {
            await reader.CompleteAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    ///     Reads the content as text, at most <paramref name="maxSize" /> bytes of it; an empty text when there is no content.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The bytes are counted as the stream of the content gives them (after a decompression of the handler), before they are
    ///         decoded. One byte more than the limit says whether the content is longer; the text of a longer content is its start, cut
    ///         before a character that the limit splits. <c>Content-Length</c> is not used: it can be missing or wrong.
    ///     </para>
    ///     <para>
    ///         The text is decoded as <see cref="HttpContent.ReadAsStringAsync(CancellationToken)" /> decodes it: in the character set
    ///         that <c>Content-Type</c> names, else in the one of a byte order mark, else in UTF-8, and without the byte order mark. A
    ///         character set that the runtime does not know counts as none. A stream that can seek (the one of a buffered content) is
    ///         put back where it was, so that the content can be read again.
    ///     </para>
    /// </remarks>
    /// <param name="content">The content.</param>
    /// <param name="maxSize">The greatest number of bytes that are read, or <see langword="null" /> for no limit.</param>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <exception cref="InvalidDataException">If the content is compressed and corrupt.</exception>
    internal static async Task<ContentText> ReadTextAsync(HttpContent content, int? maxSize, CancellationToken cancellationToken)
    {
        var stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var position = stream.CanSeek
            ? stream.Position
            : 0;

        // One byte more than the limit says whether the content is longer; without a limit, the largest array is the limit.
        var readLimit = maxSize is { } size
            ? Math.Min(size + 1L, Array.MaxLength)
            : Array.MaxLength;

        var initialSize = Math.Min(readLimit, InitialBufferSize);
        var buffer = new byte[initialSize];
        var count = 0;

        try
        {
            while (count < readLimit)
            {
                if (count == buffer.Length)
                {
                    var grownSize = (int)Math.Min(buffer.Length * 2L, readLimit);
                    Array.Resize(ref buffer, grownSize);
                }

                var unfilled = buffer.AsMemory(count);
                var bytesRead = await stream.ReadAsync(unfilled, cancellationToken).ConfigureAwait(false);
                if (bytesRead == 0)
                    break;

                count += bytesRead;
            }
        }
        catch (InvalidOperationException exception) when (IsCorruptBody(exception))
        {
            throw new InvalidDataException(exception.Message, exception);
        }
        finally
        {
            if (stream.CanSeek)
                stream.Position = position;
        }

        var isTruncated = count > maxSize;
        var length = isTruncated
            ? count - 1
            : count;

        var bytes = buffer.AsSpan(0, length);
        var text = Decode(bytes, content, isTruncated);

        return new ContentText(text, isTruncated);
    }

    #region helper methods

    /// <summary>
    ///     Decodes the bytes in the encoding of the content, without its byte order mark; the bytes of a character that a cut split
    ///     (<paramref name="isTruncated" />) are left out.
    /// </summary>
    private static string Decode(ReadOnlySpan<byte> bytes, HttpContent content, bool isTruncated)
    {
        var charSet = GetCharSet(content);
        var charSetEncoding = charSet is null
            ? null
            : FindEncoding(charSet);

        var encoding = charSetEncoding
            ?? FindByteOrderMarkEncoding(bytes)
            ?? Encoding.UTF8;

        if (bytes.StartsWith(encoding.Preamble))
            bytes = bytes[encoding.Preamble.Length..];

        // A decoder that is not flushed keeps the start of a character that is not complete, instead of a U+FFFD for it.
        var flush = !isTruncated;
        var decoder = encoding.GetDecoder();
        var charCount = decoder.GetCharCount(bytes, flush);
        var chars = new char[charCount];
        var length = decoder.GetChars(bytes, chars, flush);

        return new string(chars, 0, length);
    }

    /// <summary>
    ///     Returns the encoding of the byte order mark that the bytes start with, or <see langword="null" /> when they start with none.
    /// </summary>
    /// <remarks>
    ///     The same marks as <see cref="HttpContent.ReadAsStringAsync(CancellationToken)" />: UTF-8, UTF-32 little endian, and UTF-16 in
    ///     both orders. UTF-32 is checked before UTF-16, as its mark starts with that of UTF-16 little endian.
    /// </remarks>
    private static Encoding? FindByteOrderMarkEncoding(ReadOnlySpan<byte> bytes)
    {
        foreach (var encoding in ByteOrderMarkEncodings)
        {
            if (bytes.StartsWith(encoding.Preamble))
                return encoding;
        }

        return null;
    }

    /// <summary>
    ///     Returns the encoding of the character set, or <see langword="null" /> when the runtime does not know or support it.
    /// </summary>
    private static Encoding? FindEncoding(string charSet)
    {
        try
        {
            return Encoding.GetEncoding(charSet);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
        {
            // A NotSupportedException: UTF-7, which the runtime knows but does not decode, as it is not secure.
            return null;
        }
    }

    /// <summary>
    ///     Returns the character set that the <c>Content-Type</c> header names, or <see langword="null" /> when it names none.
    /// </summary>
    private static string? GetCharSet(HttpContent content)
    {
        var charSet = content.Headers.ContentType?.CharSet;
        if (string.IsNullOrWhiteSpace(charSet))
            return null;

        // As HttpContent does: at most one pair of quotes is removed.
        var isQuoted = charSet.Length > 2
            && charSet[0] == '"'
            && charSet[^1] == '"';

        return isQuoted
            ? charSet[1..^1]
            : charSet;
    }

    /// <summary>
    ///     Returns a stream that gives the content in UTF-8, which the <see cref="JsonSerializer" /> reads.
    /// </summary>
    private static Stream ToUtf8(Stream stream, HttpContent content)
    {
        var charSet = GetCharSet(content);
        if (charSet is null)
            return stream;

        // JSON is UTF-8 unless stated otherwise (RFC 8259, section 8.1), so an unknown character set is read as UTF-8 too.
        var encoding = FindEncoding(charSet);
        if (encoding is null
            || encoding.CodePage == Encoding.UTF8.CodePage)
        {
            return stream;
        }

        return Encoding.CreateTranscodingStream(stream, encoding, Encoding.UTF8);
    }

    #endregion
}
