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
using Maple.Results.Extensions.HttpClient.Helpers;
using Maple.Results.Extensions.HttpClient.Options;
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
///         The headers are read in one order: those of <i>Azure.Core</i>, <c>retry-after-ms</c>, <c>x-ms-retry-after-ms</c> (a delay in
///         milliseconds, also with a fraction) and <c>Retry-After</c> (a delay in whole seconds, or a date), then the resets of
///         <see cref="MapleResultHttpClientOptions.RateLimitResets" /> in the order in which they were added, each only when its limit
///         is used up. A header that is missing, has two values or cannot be parsed passes on to the next one.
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
    internal const string RetryAfterMsHeaderName = "retry-after-ms";
    internal const string XMsRetryAfterMsHeaderName = "x-ms-retry-after-ms";

    // The largest Unix time of a DateTimeOffset, in ticks: 9999-12-31T23:59:59.9999999Z.
    private static readonly long MaxUnixTimeTicks = DateTimeOffset.MaxValue.UtcTicks - DateTimeOffset.UnixEpoch.UtcTicks;

    // RFC 3339 with a Z or an offset, with seconds, and with a fraction of up to seven digits (a tick) or without.
    private static readonly string[] Rfc3339Formats = ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz"];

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
    /// <param name="options">The options: the resets of rate limits with their status codes, and the clock.</param>
    /// <param name="statusCode">
    ///     The status code that the error maps from: the one of the response, or the <c>status</c> member of problem details of a success.
    /// </param>
    /// <returns>
    ///     The hint, or <see langword="null" /> if no header gives one that is read on the status code.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///         The headers <c>retry-after-ms</c>, <c>x-ms-retry-after-ms</c> and <c>Retry-After</c> are read on every 4xx and 5xx; on any
    ///         other status code they do not time a retry (e.g., on a 3xx a redirect). The resets are read only on the
    ///         <see cref="MapleResultHttpClientOptions.RateLimitResetStatusCodes" />.
    ///     </para>
    ///     <para>
    ///         For a delay, the time of receipt is the one that the handler of <c>AddMapleResult</c> noted on the request; without it,
    ///         the clock of the options is read now (<see cref="MapleResultHttpClientOptions.TimeProvider" />, else
    ///         <see cref="TimeProvider.System" />).
    ///     </para>
    ///     <para>
    ///         A date (also a reset that is a Unix time or a date) is corrected with the <c>Date</c> header
    ///         (<see cref="CorrectWithTheDateOfTheServer" />), with the time of receipt as for a delay. The clock is read only for a delay
    ///         and for a date that is corrected, and at most once.
    ///     </para>
    /// </remarks>
    internal static RetryHint? Read(HttpResponseMessage response, MapleResultHttpClientOptions options, HttpStatusCode statusCode)
    {
        if (HttpStatusCodeRanges.IsError(statusCode)
            && ReadRetryAfter(response, options) is { } retryAfter)
        {
            return retryAfter;
        }

        // APIs send the resets on every response, so they count only where the status code can mean that a limit is used up.
        return options.RateLimitResetStatusCodes.Contains(statusCode)
            ? ReadRateLimitResets(response, options)
            : null;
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
            || !headers.NonValidated.TryGetValues(DateHeaderName, out var dateValues)
            || dateValues.Count != 1
            || headers.Date is not { } serverDate)
        {
            return retryAt;
        }

        var receivedAt = GetReceivedAt(response, options);
        var correctedTicks = receivedAt.UtcTicks + (retryAt.UtcTicks - serverDate.UtcTicks);

        // A correction outside the range of DateTimeOffset cannot be stored.
        if (correctedTicks < DateTimeOffset.MinValue.UtcTicks
            || correctedTicks > DateTimeOffset.MaxValue.UtcTicks)
        {
            return retryAt;
        }

        return new DateTimeOffset(correctedTicks, TimeSpan.Zero);
    }

    private static DateTimeOffset GetReceivedAt(HttpResponseMessage response, MapleResultHttpClientOptions options)
    {
        if (response.RequestMessage?.Options.TryGetValue(MapleResultHttpHandler.ReceivedAtKey, out var receivedAt) == true)
            return receivedAt;

        var timeProvider = options.TimeProvider ?? TimeProvider.System;

        return timeProvider.GetUtcNow();
    }

    /// <summary>
    ///     Returns whether the limit of a reset is used up: its remaining header has one value that is a whole number equal to
    ///     <c>0</c>, or the entry names no remaining header. A remaining header that is missing or cannot be read says nothing.
    /// </summary>
    private static bool IsLimitUsedUp(HttpResponseHeaders headers, string? remainingHeaderName)
    {
        if (remainingHeaderName is null)
            return true;

        return TryReadSingleValue(headers, remainingHeaderName, out var remainingText)
               && long.TryParse(remainingText, NumberStyles.None, CultureInfo.InvariantCulture, out var remaining)
               && remaining == 0;
    }

    /// <summary>
    ///     Reads a date of <see cref="RateLimitResetFormat.Date" />: <i>RFC 3339</i> with a <c>Z</c> or an offset, or an HTTP-date, which
    ///     is read by the parser of <c>Retry-After</c>.
    /// </summary>
    /// <returns>The date, or <see langword="null" /> for any other text, also a date without an offset.</returns>
    private static DateTimeOffset? ReadDate(ReadOnlySpan<char> text)
    {
        if (DateTimeOffset.TryParseExact(text, Rfc3339Formats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
            return date;

        var dateText = text.ToString();

        return RetryConditionHeaderValue.TryParse(dateText, out var retryCondition)
            ? retryCondition.Date
            : null;
    }

    /// <summary>
    ///     Reads a delay: a number of units (<see cref="HeaderNumberReader" />), rounded up to a tick.
    /// </summary>
    /// <returns>The delay, or <see langword="null" /> if the text is not such a number, or it is longer than a <see cref="TimeSpan" />.</returns>
    private static TimeSpan? ReadDelay(ReadOnlySpan<char> text, long ticksPerUnit)
    {
        if (!HeaderNumberReader.TryRead(text, out var number))
            return null;

        return HeaderNumberReader.ToTicks(number, ticksPerUnit, TimeSpan.MaxValue.Ticks) is { } ticks
            ? TimeSpan.FromTicks(ticks)
            : null;
    }

    /// <summary>
    ///     Reads a header whose value is a delay in a unit, e.g., <c>retry-after-ms</c> in milliseconds.
    /// </summary>
    /// <returns>
    ///     The delay, or <see langword="null" /> if the header is missing, has more than one value, or its value is not a number
    ///     (e.g., a sign, an exponent or a unit) or is longer than a <see cref="TimeSpan" />.
    /// </returns>
    private static TimeSpan? ReadDelayHeader(HttpResponseHeaders headers, string headerName, long ticksPerUnit)
    {
        return TryReadSingleValue(headers, headerName, out var delayText)
            ? ReadDelay(delayText, ticksPerUnit)
            : null;
    }

    /// <summary>
    ///     Reads the hint of a reset whose limit is used up: a delay counted from when the response was received, or a date corrected
    ///     with the <c>Date</c> header.
    /// </summary>
    /// <returns>The hint, or <see langword="null" /> if the limit is not used up, or the reset header is missing or cannot be read.</returns>
    private static RetryHint? ReadRateLimitReset(HttpResponseMessage response, MapleResultHttpClientOptions options, RateLimitReset reset)
    {
        var headers = response.Headers;
        if (!IsLimitUsedUp(headers, reset.RemainingHeaderName)
            || !TryReadSingleValue(headers, reset.HeaderName, out var resetText))
        {
            return null;
        }

        if (ReadResetDelay(reset.Format, resetText) is { } delay)
        {
            var receivedAt = GetReceivedAt(response, options);
            return new RetryHint(delay, receivedAt);
        }

        if (ReadResetDate(reset.Format, resetText) is { } serverRetryAt)
        {
            var retryAt = CorrectWithTheDateOfTheServer(response, options, serverRetryAt);
            return new RetryHint(null, retryAt);
        }

        return null;
    }

    /// <summary>
    ///     Reads the resets of <see cref="MapleResultHttpClientOptions.RateLimitResets" /> in their order: the first that counts and
    ///     can be read is the hint.
    /// </summary>
    private static RetryHint? ReadRateLimitResets(HttpResponseMessage response, MapleResultHttpClientOptions options)
    {
        var resets = options.RateLimitResets;
        for (var index = 0; index < resets.Count; index++)
        {
            var reset = resets.GetEntry(index);
            var hint = ReadRateLimitReset(response, options, reset);
            if (hint is not null)
                return hint;
        }

        return null;
    }

    /// <summary>
    ///     Reads the value of a reset that is a time on the clock of the server: a Unix time or a date.
    /// </summary>
    /// <returns>The time, or <see langword="null" /> for a format of a delay, or a value that cannot be read.</returns>
    private static DateTimeOffset? ReadResetDate(RateLimitResetFormat format, ReadOnlySpan<char> text)
    {
        return format switch
        {
            RateLimitResetFormat.UnixTime => ReadUnixTime(text),
            RateLimitResetFormat.Date => ReadDate(text),
            _ => null
        };
    }

    /// <summary>
    ///     Reads the value of a reset that is a delay: seconds or a duration of Go.
    /// </summary>
    /// <returns>The delay, or <see langword="null" /> for a format of a time, or a value that cannot be read.</returns>
    private static TimeSpan? ReadResetDelay(RateLimitResetFormat format, ReadOnlySpan<char> text)
    {
        return format switch
        {
            RateLimitResetFormat.Seconds => ReadDelay(text, TimeSpan.TicksPerSecond),
            RateLimitResetFormat.GoDuration => GoDurationReader.Read(text),
            _ => null
        };
    }

    /// <summary>
    ///     Reads the headers that say when to retry: <c>retry-after-ms</c>, <c>x-ms-retry-after-ms</c> and <c>Retry-After</c>, in this
    ///     order; the first that can be parsed is the hint.
    /// </summary>
    private static RetryHint? ReadRetryAfter(HttpResponseMessage response, MapleResultHttpClientOptions options)
    {
        var headers = response.Headers;
        var retryAfter = headers.RetryAfter;
        var headerDelay = ReadDelayHeader(headers, RetryAfterMsHeaderName, TimeSpan.TicksPerMillisecond)
            ?? ReadDelayHeader(headers, XMsRetryAfterMsHeaderName, TimeSpan.TicksPerMillisecond)
            ?? retryAfter?.Delta;

        if (headerDelay is { } delay)
        {
            var receivedAt = GetReceivedAt(response, options);
            return new RetryHint(delay, receivedAt);
        }

        if (retryAfter?.Date is { } serverRetryAt)
        {
            var retryAt = CorrectWithTheDateOfTheServer(response, options, serverRetryAt);
            return new RetryHint(null, retryAt);
        }

        return null;
    }

    /// <summary>
    ///     Reads a Unix time: the seconds since 1970-01-01T00:00:00Z, also with a fraction, rounded up to a tick.
    /// </summary>
    /// <returns>The time in UTC, or <see langword="null" /> if the text is not a number, or the time is after the year 9999.</returns>
    private static DateTimeOffset? ReadUnixTime(ReadOnlySpan<char> text)
    {
        if (!HeaderNumberReader.TryRead(text, out var seconds))
            return null;

        return HeaderNumberReader.ToTicks(seconds, TimeSpan.TicksPerSecond, MaxUnixTimeTicks) is { } ticks
            ? new DateTimeOffset(DateTimeOffset.UnixEpoch.UtcTicks + ticks, TimeSpan.Zero)
            : null;
    }

    /// <summary>
    ///     Reads the value of a header that has one, without white space at its ends.
    /// </summary>
    /// <returns>
    ///     <see langword="true" /> if the header is there with one value; <see langword="false" /> if it is missing or has two values (two
    ///     lines of the header do not say which one counts).
    /// </returns>
    private static bool TryReadSingleValue(HttpResponseHeaders headers, string headerName, out ReadOnlySpan<char> value)
    {
        if (!headers.NonValidated.TryGetValues(headerName, out var values)
            || values.Count != 1)
        {
            value = default;
            return false;
        }

        value = values
            .ToString()
            .AsSpan()
            .Trim(" \t");

        return true;
    }

    #endregion
}
