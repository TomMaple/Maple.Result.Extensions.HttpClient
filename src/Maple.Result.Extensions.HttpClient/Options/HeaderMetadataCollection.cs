// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Headers;
using Maple.Results.Extensions.HttpClient.Helpers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;

namespace Maple.Results.Extensions.HttpClient.Options;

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
///         The collection becomes read-only together with its options; after that, the methods that change it throw an
///         <see cref="InvalidOperationException" />.
///     </para>
/// </remarks>
public sealed class HeaderMetadataCollection : IReadOnlyCollection<KeyValuePair<string, IReadOnlyList<string>>>
{
    #region consts

    private const string ReadOnlyMessage =
        "The headers are read-only, because their options were used or MakeReadOnly was called; create new options to change them.";

    #endregion

    #region fields

    private readonly List<KeyValuePair<string, IReadOnlyList<string>>> _entries = [];
    private volatile bool _isReadOnly;

    #endregion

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
    ///         problem details (e.g., <c>type</c>, <c>title</c>, <c>status</c>), a member of the retry hint (<c>retryAfter</c>,
    ///         <c>retryable</c>) or the key of another entry.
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
    ///     Removes every entry, so that no header is stored.
    /// </summary>
    /// <exception cref="InvalidOperationException">If the options of the collection are read-only.</exception>
    public void Clear()
    {
        EnsureMutable();

        _entries.Clear();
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

    /// <summary>
    ///     Removes the entry with the <paramref name="key" />, e.g., to add it again with other headers; it is the last entry then.
    /// </summary>
    /// <param name="key">The key of the metadata, e.g., <c>requestId</c>; it ignores the case.</param>
    /// <returns><see langword="true" /> if the entry was removed; <see langword="false" /> if no entry has the key.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="key" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">If the options of the collection are read-only.</exception>
    public bool Remove(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        EnsureMutable();

        var removedCount = _entries.RemoveAll(entry => string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase));

        return removedCount > 0;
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
            HeaderNameRules.Validate(name, nameof(headerNames));

        return names;
    }

    private void EnsureMutable()
    {
        if (_isReadOnly)
            throw new InvalidOperationException(ReadOnlyMessage);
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

        if (ExtensionMemberNames.IsStandard(key))
        {
            throw new ArgumentException(
                $"The metadata key ‘{key}’ is reserved. It matches (case-insensitively) a member of problem details, which is a field "
                + "of the error and never metadata.",
                nameof(key));
        }

        if (ExtensionMemberNames.IsRetryHint(key))
        {
            throw new ArgumentException(
                $"The metadata key ‘{key}’ is reserved. It matches (case-insensitively) a member of the retry hint (‘retryAfter’, ‘retryable’), "
                + "which this package reads from the headers and the body.",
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
