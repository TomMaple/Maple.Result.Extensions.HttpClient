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
using System;
using System.Net;
using System.Net.Http;

namespace Maple.Results.Extensions.HttpClient.Headers;

/// <summary>
///     The <c>Retry-After</c> header of an error response, read before its content: a delay with the time the response was received,
///     or a date. It becomes the retry hint of the error (<see cref="ErrorBuilderRetryAfterExtensions" />), after the mapper, so it wins
///     over a hint of the body.
/// </summary>
internal readonly struct RetryAfterHeader
{
    private RetryAfterHeader(TimeSpan? delay, DateTimeOffset time)
    {
        Delay = delay;
        Time = time;
    }

    /// <summary>
    ///     Gets the delay as it was received (e.g., <c>Retry-After: 120</c>), or <see langword="null" /> for a date.
    /// </summary>
    internal TimeSpan? Delay { get; }

    /// <summary>
    ///     Gets when the response was received for a delay, or when the wait ends for a date.
    /// </summary>
    internal DateTimeOffset Time { get; }

    /// <summary>
    ///     Reads the header of the response.
    /// </summary>
    /// <param name="response">The response.</param>
    /// <param name="options">The options: the status codes of the retry hint, and the clock.</param>
    /// <param name="statusCode">
    ///     The status code that the error maps from: the one of the response, or the <c>status</c> member of problem details of a success.
    /// </param>
    /// <returns>
    ///     The header, or <see langword="null" /> if the status code is not one of
    ///     <see cref="MapleResultHttpClientOptions.RetryAfterStatusCodes" /> (408, 413, 429, 502, 503 and 504 by default), or the header is
    ///     missing or cannot be parsed.
    /// </returns>
    /// <remarks>
    ///     For a delay, the time of receipt is the one that the handler of <c>AddMapleResult</c> noted on the request; without it, the
    ///     clock of the options is read now (<see cref="MapleResultHttpClientOptions.TimeProvider" />, else
    ///     <see cref="TimeProvider.System" />). The clock is read only for a delay.
    /// </remarks>
    internal static RetryAfterHeader? Read(HttpResponseMessage response, MapleResultHttpClientOptions options, HttpStatusCode statusCode)
    {
        if (!options.RetryAfterStatusCodes.Contains(statusCode))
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

    #region helper methods

    private static DateTimeOffset GetReceivedAt(HttpResponseMessage response, MapleResultHttpClientOptions options)
    {
        if (response.RequestMessage?.Options.TryGetValue(MapleResultHttpHandler.ReceivedAtKey, out var receivedAt) == true)
            return receivedAt;

        var timeProvider = options.TimeProvider ?? TimeProvider.System;

        return timeProvider.GetUtcNow();
    }

    #endregion
}
