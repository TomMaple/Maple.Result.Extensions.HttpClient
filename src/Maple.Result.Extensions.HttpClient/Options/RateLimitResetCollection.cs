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
using System;
using System.Collections;
using System.Collections.Generic;

namespace Maple.Results.Extensions.HttpClient.Options;

/// <summary>
///     The reset headers of the rate limits of an API that are read as the retry hint of an error, each with its format and the
///     header that says whether the limit is used up.
/// </summary>
/// <remarks>
///     <para>
///         It is the <see cref="MapleResultHttpClientOptions.RateLimitResets" /> of the options and is empty by default: the same name
///         (e.g., <c>X-RateLimit-Reset</c>) is a Unix time in one API, seconds from now or a date in another, so a reset is never read
///         by guessing.
///     </para>
///     <para>
///         A reset is read on the status codes of <see cref="MapleResultHttpClientOptions.RateLimitResetStatusCodes" />, only when no
///         other header gave a hint (<c>retry-after-ms</c>, <c>x-ms-retry-after-ms</c>, <c>Retry-After</c>). It counts when its
///         remaining header has one value that is <c>0</c>, or when the entry names none; on any other response the reset says when
///         the window of the limit ends, not how long to wait. The first entry that counts and whose value can be read is the hint, in
///         the order of <see cref="Add" />. A header is read from the headers of the response, not those of its content, and a
///         header with two values gives nothing.
///     </para>
///     <para>
///         The collection becomes read-only together with its options; after that, the methods that change it throw an
///         <see cref="InvalidOperationException" />.
///     </para>
/// </remarks>
public sealed class RateLimitResetCollection : IReadOnlyCollection<RateLimitReset>
{
    #region consts

    private const string ReadOnlyMessage =
        "The rate limit resets are read-only, because their options were used or MakeReadOnly was called; create new options to change them.";

    // The headers that are read for the hint before any reset.
    private static readonly string[] RetryHintHeaderNames = ["Retry-After", RetryHint.RetryAfterMsHeaderName, RetryHint.XMsRetryAfterMsHeaderName];

    #endregion

    #region fields

    private readonly List<RateLimitReset> _entries = [];
    private volatile bool _isReadOnly;

    #endregion

    #region constructors

    internal RateLimitResetCollection()
    {
    }

    #endregion

    /// <summary>
    ///     Gets the number of entries.
    /// </summary>
    public int Count => _entries.Count;

    /// <summary>
    ///     Adds a reset header, read after the entries that were added before it.
    /// </summary>
    /// <param name="headerName">The name of the reset header, e.g., <c>x-ratelimit-reset</c>; the names ignore the case.</param>
    /// <param name="format">The format of its value.</param>
    /// <param name="remainingHeaderName">
    ///     The name of the header with what is left of the limit, e.g., <c>x-ratelimit-remaining</c>: the reset counts only when it is
    ///     <c>0</c>. <see langword="null" /> (the default): the reset counts on every response of
    ///     <see cref="MapleResultHttpClientOptions.RateLimitResetStatusCodes" />. Several entries can name the same remaining header.
    /// </param>
    /// <remarks>
    ///     A mistake in the configuration is reported here, when the application starts, and not when a response is mapped.
    /// </remarks>
    /// <exception cref="ArgumentNullException">If <paramref name="headerName" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    ///     <para>
    ///         If <paramref name="headerName" /> or <paramref name="remainingHeaderName" /> is not a field name (a token of
    ///         <i>RFC 9110</i>, section 5.1) or is, in any case, <c>Authorization</c>, <c>Proxy-Authorization</c>, <c>Cookie</c>,
    ///         <c>Set-Cookie</c>, <c>Authentication-Info</c> or <c>Proxy-Authentication-Info</c>.
    ///     </para>
    ///     <para>
    ///         If <paramref name="headerName" /> is, in any case, <c>Retry-After</c>, <c>retry-after-ms</c> or
    ///         <c>x-ms-retry-after-ms</c>, which are read already, or the header of another entry.
    ///     </para>
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">If <paramref name="format" /> is not a defined value.</exception>
    /// <exception cref="InvalidOperationException">If the options of the collection are read-only.</exception>
    public void Add(string headerName, RateLimitResetFormat format, string? remainingHeaderName = null)
    {
        ArgumentNullException.ThrowIfNull(headerName);
        EnsureMutable();
        HeaderNameRules.Validate(headerName, nameof(headerName));
        ValidateResetHeaderName(headerName);
        ValidateRemainingHeaderName(remainingHeaderName);
        ValidateFormat(format);

        var entry = new RateLimitReset(headerName, format, remainingHeaderName);
        _entries.Add(entry);
    }

    /// <summary>
    ///     Removes every entry, so that no reset is read.
    /// </summary>
    /// <exception cref="InvalidOperationException">If the options of the collection are read-only.</exception>
    public void Clear()
    {
        EnsureMutable();

        _entries.Clear();
    }

    /// <summary>
    ///     Returns an enumerator of the entries, in the order in which they were added.
    /// </summary>
    /// <returns>The enumerator.</returns>
    public IEnumerator<RateLimitReset> GetEnumerator()
    {
        return _entries.GetEnumerator();
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    /// <summary>
    ///     Removes the entry of a reset header, e.g., to add it again with another format; it is read after the other entries then.
    /// </summary>
    /// <param name="headerName">The name of the reset header, e.g., <c>x-ratelimit-reset</c>; it ignores the case.</param>
    /// <returns><see langword="true" /> if the entry was removed; <see langword="false" /> if no entry has the reset header.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="headerName" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">If the options of the collection are read-only.</exception>
    public bool Remove(string headerName)
    {
        ArgumentNullException.ThrowIfNull(headerName);
        EnsureMutable();

        var removedCount = _entries.RemoveAll(entry => string.Equals(entry.HeaderName, headerName, StringComparison.OrdinalIgnoreCase));

        return removedCount > 0;
    }

    #region internal methods

    /// <summary>
    ///     Adds the entries of the <paramref name="source" /> collection, which were checked when they were added, to the new collection
    ///     of a copy of the options (see <see cref="MapleResultHttpClientOptions.Copy" />); the entries cannot be changed, so they are
    ///     shared.
    /// </summary>
    internal void CopyFrom(RateLimitResetCollection source)
    {
        _entries.AddRange(source._entries);
    }

    /// <summary>
    ///     Returns the entry at the <paramref name="index" />, without the enumerator that a <see langword="foreach" /> over the
    ///     interface allocates.
    /// </summary>
    internal RateLimitReset GetEntry(int index)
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

    private void EnsureMutable()
    {
        if (_isReadOnly)
            throw new InvalidOperationException(ReadOnlyMessage);
    }

    private static void ValidateFormat(RateLimitResetFormat format)
    {
        if (!Enum.IsDefined(format))
        {
            throw new ArgumentOutOfRangeException(
                nameof(format),
                format,
                "The format is not a value of RateLimitResetFormat: UnixTime, Seconds, Date or GoDuration.");
        }
    }

    private static void ValidateRemainingHeaderName(string? remainingHeaderName)
    {
        if (remainingHeaderName is not null)
            HeaderNameRules.Validate(remainingHeaderName, nameof(remainingHeaderName));
    }

    private void ValidateResetHeaderName(string headerName)
    {
        foreach (var retryHintHeaderName in RetryHintHeaderNames)
        {
            if (string.Equals(retryHintHeaderName, headerName, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    $"The header ‘{headerName}’ is read as the retry hint already, before any reset: ‘retry-after-ms’, "
                    + "‘x-ms-retry-after-ms’ and ‘Retry-After’ need no entry.",
                    nameof(headerName));
            }
        }

        foreach (var entry in _entries)
        {
            if (string.Equals(entry.HeaderName, headerName, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    $"The header ‘{headerName}’ is the header of another entry (‘{entry.HeaderName}’); the names ignore the case. A "
                    + "header has one format.",
                    nameof(headerName));
            }
        }
    }

    #endregion
}
