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
using System.Collections;
using System.Collections.Generic;
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Options;

/// <summary>
///     The status codes of an error response on which the resets of <see cref="MapleResultHttpClientOptions.RateLimitResets" /> are read as
///     its retry hint.
/// </summary>
/// <remarks>
///     <para>
///         It is the <see cref="MapleResultHttpClientOptions.RateLimitResetStatusCodes" /> of the options. It starts with 408, 413, 429, 502,
///         503 and 504. It is only for the resets: the headers <c>retry-after-ms</c>, <c>x-ms-retry-after-ms</c> and <c>Retry-After</c>
///         are read on every 4xx and 5xx.
///     </para>
///     <para>
///         APIs send the headers of their rate limits on every response, so a reset says when to retry only where the status code can mean
///         that a limit is used up: when the last allowed request gets a 404, nothing remains of the limit, but the 404 is no reason to
///         repeat the request. A hint makes any error retryable (<c>IsRetryable</c> of
///         <i>Maple.Result.Extensions.Resilience.Abstractions</i>), so a code is added only for an API that answers a used up limit with it,
///         e.g., 403 for GitHub.
///     </para>
///     <para>
///         The collection becomes read-only together with its options; after that, the methods that change it throw an
///         <see cref="InvalidOperationException" />.
///     </para>
/// </remarks>
public sealed class RateLimitResetStatusCodeCollection : IReadOnlyCollection<HttpStatusCode>
{
    #region consts

    private const string ReadOnlyMessage =
        "The status codes are read-only, because their options were used or MakeReadOnly was called; create new options to change them.";

    #endregion

    #region fields

    private readonly SortedSet<HttpStatusCode> _statusCodes =
    [
        HttpStatusCode.RequestTimeout,
        HttpStatusCode.RequestEntityTooLarge,
        HttpStatusCode.TooManyRequests,
        HttpStatusCode.BadGateway,
        HttpStatusCode.ServiceUnavailable,
        HttpStatusCode.GatewayTimeout
    ];

    private volatile bool _isReadOnly;

    #endregion

    #region constructors

    internal RateLimitResetStatusCodeCollection()
    {
    }

    #endregion

    /// <summary>
    ///     Gets the number of status codes.
    /// </summary>
    public int Count => _statusCodes.Count;

    /// <summary>
    ///     Adds a status code; a code that is in the collection already is kept once.
    /// </summary>
    /// <param name="statusCode">The status code, 400 or greater.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     If <paramref name="statusCode" /> is below 400: a success and a redirect have no retry hint.
    /// </exception>
    /// <exception cref="InvalidOperationException">If the options of the collection are read-only.</exception>
    public void Add(HttpStatusCode statusCode)
    {
        EnsureMutable();

        if ((int)statusCode < 400)
        {
            throw new ArgumentOutOfRangeException(
                nameof(statusCode),
                statusCode,
                "The reset of a rate limit is read only on an error status code (400 or greater): a success and a redirect have no retry hint.");
        }

        _statusCodes.Add(statusCode);
    }

    /// <summary>
    ///     Removes every status code, also those that a new collection starts with, so that no reset is read.
    /// </summary>
    /// <exception cref="InvalidOperationException">If the options of the collection are read-only.</exception>
    public void Clear()
    {
        EnsureMutable();

        _statusCodes.Clear();
    }

    /// <summary>
    ///     Returns whether the collection has the status code.
    /// </summary>
    /// <param name="statusCode">The status code.</param>
    /// <returns><see langword="true" /> if the resets are read on the status code.</returns>
    public bool Contains(HttpStatusCode statusCode)
    {
        return _statusCodes.Contains(statusCode);
    }

    /// <summary>
    ///     Returns an enumerator of the status codes, in ascending order.
    /// </summary>
    /// <returns>The enumerator.</returns>
    public IEnumerator<HttpStatusCode> GetEnumerator()
    {
        return _statusCodes.GetEnumerator();
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    /// <summary>
    ///     Removes a status code, which can also be one that a new collection starts with (e.g., 502).
    /// </summary>
    /// <param name="statusCode">The status code.</param>
    /// <returns><see langword="true" /> if the status code was removed; <see langword="false" /> if the collection does not have it.</returns>
    /// <exception cref="InvalidOperationException">If the options of the collection are read-only.</exception>
    public bool Remove(HttpStatusCode statusCode)
    {
        EnsureMutable();

        return _statusCodes.Remove(statusCode);
    }

    #region internal methods

    /// <summary>
    ///     Gives the new collection of a copy of the options (see <see cref="MapleResultHttpClientOptions.Copy" />) the status codes of the
    ///     <paramref name="source" /> collection, which were checked when they were added, in place of its default ones.
    /// </summary>
    internal void CopyFrom(RateLimitResetStatusCodeCollection source)
    {
        // A new collection starts with the default status codes, some of which may have been removed from the source.
        _statusCodes.Clear();
        _statusCodes.UnionWith(source._statusCodes);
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

    #endregion
}
