// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.Resilience.Abstractions;
using Maple.Results.Http;
using System;
using System.Buffers;
using System.Collections;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;

namespace Maple.Results.Extensions.HttpClient;

/// <summary>
///     The headers of a response that are stored in the metadata of its error: each entry has the key of the metadata and the names
///     of one or more headers.
/// </summary>
/// <remarks>
///     <para>
///         It is the <see cref="MapleResultHttpClientOptions.MetadataFromHeaders" /> of the options and is empty by default: a header is
///         stored only because an entry names it. There is no setting for all headers, and the headers of the request are never read.
///         An entry is read on every error that is mapped from a response, also on the errors of <see cref="HttpClientErrors" />.
///     </para>
///     <para>
///         An entry stores the first of its headers that has a value, as a <see cref="string" />, e.g., to be read with
///         <c>TryGetMetadata&lt;string&gt;</c> of the core. A name is looked up in the headers of the response
///         (<see cref="HttpResponseMessage.Headers" />) and then in the headers of its content; the trailers are not read. The value is
///         the one of the field (<i>RFC 9110</i>, section 5.3): the lines of a header that was sent several times are joined with a
///         comma and a space, and the text is never read as a number or a <see cref="bool" />.
///     </para>
///     <para>
///         A value of a response is not trusted: control characters are removed, white space at both ends is trimmed, and the text is
///         cut to <see cref="MapleResultHttpClientOptions.MaxHeaderMetadataLength" /> characters. A header that has no value after that
///         counts as missing. The entry is set after the body was mapped, so it replaces a member of the body with the same key (in any
///         case), and before <see cref="MapleResultHttpClientOptions.ConfigureError" /> runs.
///     </para>
///     <para>
///         The collection becomes read-only together with its options; after that, <see cref="Add" /> throws an
///         <see cref="InvalidOperationException" />.
///     </para>
/// </remarks>
public sealed class HeaderMetadataCollection : IReadOnlyCollection<KeyValuePair<string, IReadOnlyList<string>>>
{
    #region consts

    private const string ReadOnlyMessage =
        "The headers are read-only, because their options were used or MakeReadOnly was called; create new options to add an entry.";

    // The credentials of a request and the answer of the server to them (RFC 9110, sections 11.6 and 11.7), and cookies (RFC 6265).
    private static readonly FrozenSet<string> CredentialHeaderNames = new[]
    {
        "Authentication-Info",
        "Authorization",
        "Cookie",
        "Proxy-Authentication-Info",
        "Proxy-Authorization",
        "Set-Cookie"
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    // RFC 9110, section 5.6.2: token = 1*tchar.
    private static readonly SearchValues<char> FieldNameCharacters =
        SearchValues.Create("!#$%&'*+-.^_`|~0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

    private static readonly FrozenSet<string> PackageKeys = new[]
    {
        HttpErrorMetadataKeys.ExceptionMessage,
        HttpErrorMetadataKeys.ExceptionType,
        HttpErrorMetadataKeys.ProblemStatusCode,
        HttpMetadataKeys.HttpRequestError,
        HttpMetadataKeys.HttpStatusCode,
        ResilienceMetadataKeys.RetryAfterDate,
        ResilienceMetadataKeys.RetryAfterSeconds,
        ResilienceMetadataKeys.Retryable
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    #endregion

    #region read-only fields

    private readonly List<KeyValuePair<string, IReadOnlyList<string>>> _entries = [];

    #endregion

    private volatile bool _isReadOnly;

    #region constructors

    internal HeaderMetadataCollection()
    {
    }

    #endregion

    /// <summary>
    ///     Gets the number of entries.
    /// </summary>
    public int Count => _entries.Count;

    /// <summary>
    ///     Adds an entry: the first of the headers that a response has is stored in the metadata of its error under the
    ///     <paramref name="key" />.
    /// </summary>
    /// <param name="key">
    ///     The key of the metadata, in the style of the other keys (camel case, e.g., <c>requestId</c>). The keys ignore the case.
    /// </param>
    /// <param name="headerNames">
    ///     The names of the headers, e.g., <c>X-Request-ID</c>, in the order in which they are looked up; the names ignore the case.
    ///     Several entries can name the same header. The names are given one by one or as a collection, which is read once and copied.
    /// </param>
    /// <remarks>
    ///     A mistake in the configuration is reported here, when the application starts, and not when a response is mapped. A header
    ///     that carries credentials is never stored, as the metadata of an error is logged and written into problem details that other
    ///     services read.
    /// </remarks>
    /// <exception cref="ArgumentNullException">If <paramref name="key" /> or <paramref name="headerNames" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    ///     <para>
    ///         If <paramref name="key" /> is empty or white space, starts or ends with white space, or matches (in any case) a member of
    ///         problem details (e.g., <c>type</c>, <c>title</c>, <c>status</c>), a key of <see cref="HttpErrorMetadataKeys" />, a key of
    ///         the retry hint (<c>retryAfterSeconds</c>, <c>retryAfterDate</c>, <c>retryable</c>) or the key of another entry.
    ///     </para>
    ///     <para>
    ///         If <paramref name="headerNames" /> is empty, or one of the names is not a field name (a token of <i>RFC 9110</i>,
    ///         section 5.1) or is, in any case, <c>Authorization</c>, <c>Proxy-Authorization</c>, <c>Cookie</c>, <c>Set-Cookie</c>,
    ///         <c>Authentication-Info</c> or <c>Proxy-Authentication-Info</c>.
    ///     </para>
    /// </exception>
    /// <exception cref="InvalidOperationException">If the options of the collection are read-only.</exception>
    public void Add(string key, params IEnumerable<string> headerNames)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(headerNames);
        EnsureMutable();
        ValidateKey(key);

        var names = CopyHeaderNames(headerNames);
        var readOnlyNames = Array.AsReadOnly(names);
        var entry = new KeyValuePair<string, IReadOnlyList<string>>(key, readOnlyNames);
        _entries.Add(entry);
    }

    /// <summary>
    ///     Returns an enumerator of the entries, in the order in which they were added: the key of the metadata and the names of its
    ///     headers.
    /// </summary>
    /// <returns>The enumerator.</returns>
    public IEnumerator<KeyValuePair<string, IReadOnlyList<string>>> GetEnumerator()
    {
        return _entries.GetEnumerator();
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    #region internal methods

    /// <summary>
    ///     Adds the entries of the <paramref name="source" /> collection, which were checked when they were added, to the new collection
    ///     of a copy of the options (see <see cref="MapleResultHttpClientOptions.Copy" />); their lists of names are read-only, so they
    ///     are shared.
    /// </summary>
    internal void CopyFrom(HeaderMetadataCollection source)
    {
        _entries.AddRange(source._entries);
    }

    /// <summary>
    ///     Returns the entry at the <paramref name="index" />, without the enumerator that a <see langword="foreach" /> over the
    ///     interface allocates.
    /// </summary>
    internal KeyValuePair<string, IReadOnlyList<string>> GetEntry(int index)
    {
        return _entries[index];
    }

    /// <summary>
    ///     Makes the collection read-only, with its options; calling it again does nothing.
    /// </summary>
    internal void MakeReadOnly()
    {
        _isReadOnly = true;
    }

    #endregion

    #region helper methods

    private static string[] CopyHeaderNames(IEnumerable<string> headerNames)
    {
        var names = headerNames.ToArray();
        if (names.Length == 0)
            throw new ArgumentException("An entry needs the name of at least one header.", nameof(headerNames));

        foreach (var name in names)
            ValidateHeaderName(name, nameof(headerNames));

        return names;
    }

    private void EnsureMutable()
    {
        if (_isReadOnly)
            throw new InvalidOperationException(ReadOnlyMessage);
    }

    private static void ValidateHeaderName(string? headerName, string parameterName)
    {
        if (string.IsNullOrEmpty(headerName)
            || headerName.AsSpan().ContainsAnyExcept(FieldNameCharacters))
        {
            throw new ArgumentException(
                $"‘{headerName}’ is not the name of a header. A name is a token (RFC 9110, section 5.1), e.g., ‘X-Request-ID’: "
                + "letters, digits and some punctuation, without white space or a colon.",
                parameterName);
        }

        if (CredentialHeaderNames.Contains(headerName))
        {
            throw new ArgumentException(
                $"The header ‘{headerName}’ carries credentials and is never stored: the metadata of an error is logged, and it is "
                + "written into problem details that other services read.",
                parameterName);
        }
    }

    private void ValidateKey(string key)
    {
        if (char.IsWhiteSpace(key[0])
            || char.IsWhiteSpace(key[^1]))
        {
            throw new ArgumentException(
                $"The metadata key ‘{key}’ starts or ends with white space. A key is not trimmed; remove the white space.",
                nameof(key));
        }

        if (!Error.IsValidMetadataKey(key))
        {
            throw new ArgumentException(
                $"The metadata key ‘{key}’ is reserved. It matches (case-insensitively) a member of problem details, which is a field "
                + "of the error and never metadata.",
                nameof(key));
        }

        if (PackageKeys.Contains(key))
        {
            throw new ArgumentException(
                $"The metadata key ‘{key}’ is reserved. It matches (case-insensitively) a key that this package or the retry hint "
                + "writes: ‘httpStatusCode’, ‘problemStatusCode’, ‘exceptionType’, ‘exceptionMessage’, ‘httpRequestError’, ‘retryAfterSeconds’, "
                + "‘retryAfterDate’, ‘retryable’.",
                nameof(key));
        }

        foreach (var entry in _entries)
        {
            if (string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    $"The metadata key ‘{key}’ is the key of another entry (‘{entry.Key}’); the keys ignore the case. Add the names "
                    + "of the headers to one entry, or choose another key.",
                    nameof(key));
            }
        }
    }

    #endregion
}
