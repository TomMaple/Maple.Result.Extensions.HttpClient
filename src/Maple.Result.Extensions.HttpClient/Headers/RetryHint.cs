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
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace Maple.Results.Extensions.HttpClient.Headers;

/// <summary>
///     The retry hint of the headers of an error response, read before its content: a delay with the time the response was received,
///     or a date. It becomes the retry hint of the error (<see cref="ErrorBuilderRetryHintExtensions" />), after the mapper, so it wins
///     over a hint of the body.
/// </summary>
/// <remarks>
///     <para>
///         The headers are read in the order of <i>Azure.Core</i>: <c>retry-after-ms</c>, <c>x-ms-retry-after-ms</c> (a delay in
///         milliseconds, also with a fraction), then <c>Retry-After</c> (a delay in whole seconds, or a date). A header that is missing
///         or cannot be parsed passes on to the next one.
///     </para>
///     <para>
///         A date is on the clock of the server, and so is the <c>Date</c> header of the same response (<i>RFC 9110</i>, section
///         6.6.1): the date minus <c>Date</c> is counted from when the response was received, so a difference of the two clocks does
///         not lengthen or shorten the wait.
///     </para>
/// </remarks>
internal readonly struct RetryHint
{
    #region consts

    private const string AgeHeaderName = "Age";
    private const string DateHeaderName = "Date";
    private const string RetryAfterMsHeaderName = "retry-after-ms";
    private const string XMsRetryAfterMsHeaderName = "x-ms-retry-after-ms";

    // The largest number of milliseconds of a TimeSpan: 922,337,203,685,477.5807.
    private static readonly decimal MaxMilliseconds = (decimal)TimeSpan.MaxValue.Ticks / TimeSpan.TicksPerMillisecond;

    #endregion

    #region constructors

    private RetryHint(TimeSpan? delay, DateTimeOffset time)
    {
        Delay = delay;
        Time = time;
    }

    #endregion

    /// <summary>
    ///     Gets the delay as it was received (e.g., <c>Retry-After: 120</c> or <c>retry-after-ms: 1500</c>), or
    ///     <see langword="null" /> for a date.
    /// </summary>
    internal TimeSpan? Delay { get; }

    /// <summary>
    ///     Gets when the response was received for a delay, or when the wait ends for a date.
    /// </summary>
    internal DateTimeOffset Time { get; }

    /// <summary>
    ///     Reads the hint of the headers of the response.
    /// </summary>
    /// <param name="response">The response.</param>
    /// <param name="options">The options: the status codes of the retry hint, and the clock.</param>
    /// <param name="statusCode">
    ///     The status code that the error maps from: the one of the response, or the <c>status</c> member of problem details of a success.
    /// </param>
    /// <returns>
    ///     The hint, or <see langword="null" /> if the status code is not one of
    ///     <see cref="MapleResultHttpClientOptions.RetryAfterStatusCodes" /> (408, 413, 429, 502, 503 and 504 by default), or no header
    ///     gives one.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///         For a delay, the time of receipt is the one that the handler of <c>AddMapleResult</c> noted on the request; without it,
    ///         the clock of the options is read now (<see cref="MapleResultHttpClientOptions.TimeProvider" />, else
    ///         <see cref="TimeProvider.System" />).
    ///     </para>
    ///     <para>
    ///         A date is corrected with the <c>Date</c> header (<see cref="CorrectWithTheDateOfTheServer" />), with the time of receipt
    ///         as for a delay. The clock is read only for a delay and for a date that is corrected.
    ///     </para>
    /// </remarks>
    internal static RetryHint? Read(HttpResponseMessage response, MapleResultHttpClientOptions options, HttpStatusCode statusCode)
    {
        if (!options.RetryAfterStatusCodes.Contains(statusCode))
            return null;

        var retryAfter = response.Headers.RetryAfter;
        var delay = ReadMilliseconds(response.Headers, RetryAfterMsHeaderName)
                    ?? ReadMilliseconds(response.Headers, XMsRetryAfterMsHeaderName)
                    ?? retryAfter?.Delta;

        if (delay is { } value)
        {
            var receivedAt = GetReceivedAt(response, options);
            return new RetryHint(value, receivedAt);
        }

        if (retryAfter?.Date is { } serverRetryAt)
        {
            var retryAt = CorrectWithTheDateOfTheServer(response, options, serverRetryAt);
            return new RetryHint(null, retryAt);
        }

        return null;
    }

    #region helper methods

    /// <summary>
    ///     Moves a date of the server onto the clock of this machine: the time of receipt plus the date minus the <c>Date</c> header of
    ///     the response.
    /// </summary>
    /// <returns>
    ///     The corrected date, before the time of receipt when <c>Date</c> is later than the date (the wait is over); or the date as it
    ///     is when the response has no <c>Date</c> with one value that can be parsed, has an <c>Age</c> header (a response from a cache
    ///     has the <c>Date</c> of the origin, <i>RFC 9111</i>, section 5.1), or the correction is outside the range of
    ///     <see cref="DateTimeOffset" />.
    /// </returns>
    private static DateTimeOffset CorrectWithTheDateOfTheServer(HttpResponseMessage response, MapleResultHttpClientOptions options, DateTimeOffset retryAt)
    {
        var headers = response.Headers;

        // A response from a cache has the Date of the origin; two values of Date (two lines of the header) do not say which one counts.
        if (headers.NonValidated.Contains(AgeHeaderName)
            || !headers.NonValidated.TryGetValues(DateHeaderName, out var values)
            || values.Count != 1
            || headers.Date is not { } date)
        {
            return retryAt;
        }

        var receivedAt = GetReceivedAt(response, options);
        var ticks = receivedAt.UtcTicks + (retryAt.UtcTicks - date.UtcTicks);

        // A correction outside the range of DateTimeOffset cannot be stored.
        if (ticks < DateTimeOffset.MinValue.UtcTicks
            || ticks > DateTimeOffset.MaxValue.UtcTicks)
        {
            return retryAt;
        }

        return new DateTimeOffset(ticks, TimeSpan.Zero);
    }

    private static DateTimeOffset GetReceivedAt(HttpResponseMessage response, MapleResultHttpClientOptions options)
    {
        if (response.RequestMessage?.Options.TryGetValue(MapleResultHttpHandler.ReceivedAtKey, out var receivedAt) == true)
            return receivedAt;

        var timeProvider = options.TimeProvider ?? TimeProvider.System;

        return timeProvider.GetUtcNow();
    }

    /// <summary>
    ///     Reads a header whose value is a delay in milliseconds: digits, with a fraction after a <c>.</c> or without, and white space at
    ///     its ends. A fraction of a tick is rounded up, so the delay is never shorter than the header says.
    /// </summary>
    /// <returns>
    ///     The delay, or <see langword="null" /> if the header is missing, has more than one value, or its value is not such a number
    ///     (e.g., a sign, an exponent or a unit) or is longer than a <see cref="TimeSpan" />.
    /// </returns>
    private static TimeSpan? ReadMilliseconds(HttpResponseHeaders headers, string headerName)
    {
        // Two values (two lines of the header) do not say which one counts.
        if (!headers.NonValidated.TryGetValues(headerName, out var values)
            || values.Count != 1)
        {
            return null;
        }

        var text = values.ToString().AsSpan().Trim(" \t");
        if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var milliseconds)
            || milliseconds > MaxMilliseconds)
        {
            return null;
        }

        var exactTicks = milliseconds * TimeSpan.TicksPerMillisecond;
        var ticks = (long)decimal.Ceiling(exactTicks);

        return TimeSpan.FromTicks(ticks);
    }

    #endregion
}
