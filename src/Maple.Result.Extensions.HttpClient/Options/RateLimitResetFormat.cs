// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.HttpClient.Options;

/// <summary>
///     The format of the value of a reset header of a rate limit (<see cref="RateLimitResetCollection" />): the same header name means
///     different things in different APIs, so the options of a client name it.
/// </summary>
/// <remarks>
///     A number is digits, with a fraction after a <c>.</c> or without; white space at the ends of a value is ignored, and a part of a
///     tick (100 ns) is rounded up, so the hint is never earlier than the server said. A value that cannot be read gives no hint.
/// </remarks>
public enum RateLimitResetFormat
{
    /// <summary>
    ///     A Unix time: the seconds since 1970-01-01T00:00:00Z, e.g., <c>1792567680</c> or <c>1792567680.5</c> (GitHub
    ///     <c>x-ratelimit-reset</c>, GitLab <c>RateLimit-Reset</c>, X <c>x-rate-limit-reset</c>, Okta <c>X-Rate-Limit-Reset</c>,
    ///     Discord <c>X-RateLimit-Reset</c>). It is a time on the clock of the server, corrected with the <c>Date</c> header of the
    ///     response as a date of <c>Retry-After</c> is.
    /// </summary>
    UnixTime,

    /// <summary>
    ///     Seconds from when the response was received, e.g., <c>120</c> or <c>1.5</c> (Discord <c>X-RateLimit-Reset-After</c>, Reddit
    ///     <c>X-Ratelimit-Reset</c>). It is stored as a delay, as <c>Retry-After: 120</c> is.
    /// </summary>
    Seconds,

    /// <summary>
    ///     A date: <i>RFC 3339</i> with a <c>Z</c> or an offset and with seconds, e.g., <c>2026-10-21T07:28:00Z</c> (Anthropic
    ///     <c>anthropic-ratelimit-requests-reset</c> and its kin, Jira Cloud <c>X-RateLimit-Reset</c>), or an HTTP-date, e.g.,
    ///     <c>Wed, 21 Oct 2026 07:28:00 GMT</c> (GitLab <c>RateLimit-ResetTime</c>). A date without an offset gives no hint, as its
    ///     clock is not known. It is corrected with the <c>Date</c> header of the response as a date of <c>Retry-After</c> is.
    /// </summary>
    Date,

    /// <summary>
    ///     A duration from when the response was received, in the format of <c>time.ParseDuration</c> of Go, e.g., <c>1s</c>,
    ///     <c>6m0s</c> or <c>1.5h</c> (OpenAI <c>x-ratelimit-reset-requests</c> and <c>x-ratelimit-reset-tokens</c>): numbers with a
    ///     fraction or without, each with a unit (<c>ns</c>, <c>us</c>, <c>µs</c>, <c>μs</c>, <c>ms</c>, <c>s</c>, <c>m</c>, <c>h</c>),
    ///     or <c>0</c> alone, without a sign. It is stored as a delay.
    /// </summary>
    GoDuration
}
