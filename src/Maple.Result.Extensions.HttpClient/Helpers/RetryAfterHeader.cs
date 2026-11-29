// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Handlers;
using Maple.Results.Extensions.Resilience.Abstractions;
using System;
using System.Net;
using System.Net.Http;

namespace Maple.Results.Extensions.HttpClient.Helpers;

/// <summary>
///     The <c>Retry-After</c> header of an error response, read before its content: a delay with the time the response was received,
///     or a date. It becomes the retry hint of the error, after the mapper, so it wins over a hint of the body.
/// </summary>
internal readonly struct RetryAfterHeader
{
    private readonly TimeSpan? _delay;

    // When the response was received for a delay; when the wait ends for a date.
    private readonly DateTimeOffset _time;

    private RetryAfterHeader(TimeSpan? delay, DateTimeOffset time)
    {
        _delay = delay;
        _time = time;
    }

    /// <summary>
    ///     Reads the header of the response.
    /// </summary>
    /// <returns>
    ///     The header, or <see langword="null" /> if the status code is not 408, 413, 429, 502, 503 or 504, or the header is missing or
    ///     cannot be parsed.
    /// </returns>
    /// <remarks>
    ///     For a delay, the time of receipt is the one that the handler of <c>AddMapleResult</c> noted on the request; without it, the
    ///     clock of the options is read now (<see cref="MapleResultHttpClientOptions.TimeProvider" />, else
    ///     <see cref="TimeProvider.System" />). The clock is read only for a delay.
    /// </remarks>
    internal static RetryAfterHeader? Read(HttpResponseMessage response, MapleResultHttpClientOptions options)
    {
        if (!IsRetryStatus(response.StatusCode))
            return null;

        var header = response.Headers.RetryAfter;
        if (header?.Delta is { } delay)
        {
            var receivedAt = GetReceivedAt(response, options);
            return new RetryAfterHeader(delay, receivedAt);
        }

        if (header?.Date is { } retryAt)
            return new RetryAfterHeader(null, retryAt);

        return null;
    }

    /// <summary>
    ///     Stores the hint on the error; it replaces a hint of the body under the keys of
    ///     <see cref="ResilienceMetadataKeys" /> in any case.
    /// </summary>
    internal void AddTo(ErrorBuilder builder)
    {
        if (_delay is { } delay)
            builder.WithRetryAfter(delay, _time);
        else
            builder.WithRetryAfter(_time);
    }

    #region helper methods

    private static DateTimeOffset GetReceivedAt(HttpResponseMessage response, MapleResultHttpClientOptions options)
    {
        var request = response.RequestMessage;
        if (request is not null && request.Options.TryGetValue(MapleResultHttpHandler.ReceivedAtKey, out var receivedAt))
            return receivedAt;

        var timeProvider = options.TimeProvider ?? TimeProvider.System;

        return timeProvider.GetUtcNow();
    }

    /// <summary>
    ///     Whether <c>Retry-After</c> times a retry on the status code: 413 (<i>RFC 9110</i>, section 15.5.14), 429 (<i>RFC 6585</i>,
    ///     section 4) and 503 (<i>RFC 9110</i>, section 15.6.4), and 408, 502 and 504, whose errors are retryable by their category anyway
    ///     (the hint adds only when).
    /// </summary>
    /// <remarks>
    ///     A hint makes any error retryable (<c>IsRetryable</c> of the Resilience abstractions), so it is not read where the same request
    ///     fails again or has to change first (e.g., 400, 409, 412, 417, 424, 425 or 500), and not on 3xx, where it times a redirect.
    /// </remarks>
    private static bool IsRetryStatus(HttpStatusCode statusCode)
    {
        return statusCode
            is HttpStatusCode.RequestTimeout
            or HttpStatusCode.RequestEntityTooLarge
            or HttpStatusCode.TooManyRequests
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;
    }

    #endregion
}
