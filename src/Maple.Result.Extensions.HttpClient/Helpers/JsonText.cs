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
using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Helpers;

/// <summary>
///     Writes and reads the <i>JSON</i> texts of the extension items of the package, without reflection.
/// </summary>
internal static class JsonText
{
    #region consts

    // The text is for another .NET process and for a log, not for HTML, so typographic characters and quotes stay readable.
    private static readonly JsonWriterOptions WriterOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    #endregion

    /// <summary>
    ///     Returns the text of an object whose members the function writes.
    /// </summary>
    internal static string WriteObject<TState>(TState state, Action<Utf8JsonWriter, TState> writeMembers)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, WriterOptions))
        {
            writer.WriteStartObject();
            writeMembers(writer, state);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>
    ///     Reads a text that is an object; the element does not depend on a document that has to be disposed.
    /// </summary>
    /// <returns>
    ///     <see langword="false" /> if the text is <see langword="null" />, not <i>JSON</i> or not an object, or if it has a text or a name that
    ///     is not valid Unicode, which the items of the core do not read either.
    /// </returns>
    internal static bool TryReadObject([NotNullWhen(true)] string? text, out JsonElement element)
    {
        element = default;

        if (text is null
            || JsonEscapes.HasLoneSurrogate(text))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            element = document.RootElement.Clone();
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            // An ArgumentException: the string itself, not an escape in it, has a lone surrogate.
            return false;
        }

        return element.ValueKind == JsonValueKind.Object;
    }
}
