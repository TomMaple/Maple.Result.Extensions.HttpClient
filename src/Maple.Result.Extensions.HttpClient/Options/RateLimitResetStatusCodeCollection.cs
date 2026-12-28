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
///     The status codes of an error response whose retry hint is read: its headers <c>retry-after-ms</c>, <c>x-ms-retry-after-ms</c> and
///     <c>Retry-After</c>, the resets of <see cref="MapleResultHttpClientOptions.RateLimitResets" />, and the members <c>retryAfter</c> and
///     <c>retryable</c> of its body.
/// </summary>
/// <remarks>
///     <para>
///         It is the <see cref="MapleResultHttpClientOptions.RateLimitResetStatusCodes" /> of the options. It starts with 408, 413, 429, 500,
///         502, 503 and 504: 413 (<i>RFC 9110</i>, section 15.5.14), 429 (<i>RFC 6585</i>, section 4) and 503 (<i>RFC 9110</i>, section 15.6.4),
///         where <c>Retry-After</c> times a retry; 408, 502 and 504, whose errors are retryable by their category anyway (the hint adds
///         only when); and 500, which is not retryable by its category (<see cref="ErrorCategory.Critical" />), so that a server that sends
///         a hint with it says that a retry can help.
///     </para>
///     <para>
///         A hint makes any error retryable (<c>IsRetryable</c> of <i>Maple.Result.Extensions.Resilience.Abstractions</i>), so a code is
///         added only for a server that sends a hint on it on purpose, e.g., 409 for a resource that is locked for a while. On any other
///         code the headers are not read and the two members are dropped, also when <see cref="MapleResultHttpClientOptions.MetadataFromBody" />
///         accepts every member. GitHub answers its primary rate limit with a 403 too, so its recipe adds 403.
///     </para>
///     <para>
///         A code cannot be removed; <see cref="MapleResultHttpClientOptions.ConfigureError" /> can remove the hint of an error with
///         <c>builder.Remove&lt;RetryAfter&gt;()</c>. The collection becomes read-only together with its options; after that, <see cref="Add" /> throws an
///         <see cref="InvalidOperationException" />.
///     </para>
/// </remarks>
public sealed class RateLimitResetStatusCodeCollection : IReadOnlyCollection<HttpStatusCode>
{
    #region consts

    private const string ReadOnlyMessage =
        "The status codes are read-only, because their options were used or MakeReadOnly was called; create new options to add a code.";

    #endregion

    #region fields

    private readonly SortedSet<HttpStatusCode> _statusCodes =
    [
        HttpStatusCode.RequestTimeout,
        HttpStatusCode.RequestEntityTooLarge,
        HttpStatusCode.TooManyRequests,
        HttpStatusCode.InternalServerError,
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
    ///     If <paramref name="statusCode" /> is below 400: a success has no retry hint, and on a 3xx <c>Retry-After</c> times a redirect
    ///     (<i>RFC 9110</i>, section 10.2.3).
    /// </exception>
    /// <exception cref="InvalidOperationException">If the options of the collection are read-only.</exception>
    public void Add(HttpStatusCode statusCode)
    {
        if (_isReadOnly)
            throw new InvalidOperationException(ReadOnlyMessage);

        if ((int)statusCode < 400)
        {
            throw new ArgumentOutOfRangeException(
                nameof(statusCode),
                statusCode,
                "A retry hint is read only on an error status code (400 or greater): a success has none, and on a 3xx Retry-After times a redirect.");
        }

        _statusCodes.Add(statusCode);
    }

    /// <summary>
    ///     Returns whether the collection has the status code.
    /// </summary>
    /// <param name="statusCode">The status code.</param>
    /// <returns><see langword="true" /> if the retry hint is read on the status code.</returns>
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

    #region internal methods

    /// <summary>
    ///     Adds the status codes of the <paramref name="source" /> collection, which were checked when they were added, to the new
    ///     collection of a copy of the options (see <see cref="MapleResultHttpClientOptions.Copy" />).
    /// </summary>
    internal void CopyFrom(RateLimitResetStatusCodeCollection source)
    {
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
}
