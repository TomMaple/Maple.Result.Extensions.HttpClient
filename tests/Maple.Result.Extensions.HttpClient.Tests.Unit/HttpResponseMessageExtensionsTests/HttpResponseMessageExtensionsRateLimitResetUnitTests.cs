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
using Maple.Results.Extensions.HttpClient.Options;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;
using Maple.Results.Extensions.Resilience.Abstractions;
using System.Globalization;
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// The reset headers of a rate limit that the options name (#120) become the retry hint of an error, when no other header gave one
/// and the remaining quota is used up.
/// </summary>
public sealed class HttpResponseMessageExtensionsRateLimitResetUnitTests
{
    #region consts

    private const string RemainingHeader = "x-ratelimit-remaining";
    private const string ResetHeader = "x-ratelimit-reset";
    private const string RetryAtText = "2026-10-21T07:28:00+00:00";

    // The Date of a server whose clock is an hour ahead, and its reset two minutes later as a Unix time (2026-10-21T08:28:00Z).
    private const string ServerDate = "Wed, 21 Oct 2026 08:26:00 GMT";
    private const string ServerUnixTime = "1792571280";

    // 2026-10-21T07:28:00Z.
    private const string UnixTime = "1792567680";

    private static readonly DateTimeOffset ReceivedAt = new(2026, 10, 21, 7, 26, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset RetryAt = new(2026, 10, 21, 7, 28, 0, TimeSpan.Zero);

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>
    /// Values of a number that give no hint: not a number, negative, with a sign, an exponent, a unit or a list, empty, and too large.
    /// </summary>
    public static TheoryData<string> NumbersThatCannotBeParsed =>
    [
        "soon",
        "-5",
        "+120",
        "1e3",
        "120s",
        "1,5",
        "120, 130",
        "NaN",
        "",
        ".",
        "99999999999999999999999999999999"
    ];

    #region the formats

    [Theory]
    [InlineData(UnixTime, RetryAtText)]
    [InlineData("1792567680.5", "2026-10-21T07:28:00.5+00:00")]
    [InlineData(" 1792567680 ", RetryAtText)]
    [InlineData("0", "1970-01-01T00:00:00+00:00")]
    [InlineData("253402300799", "9999-12-31T23:59:59+00:00")]
    public async Task ToResultAsync_UnixTime_StoresTheDate(string value, string expectedRetryAt)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, value));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(DateTimeOffset.Parse(expectedRetryAt, CultureInfo.InvariantCulture));
        error.ShouldHaveItem<RetryAfter>().Delay.ShouldBeNull();
    }

    // A Unix time is on the clock of the server, as a date of Retry-After is (#64).
    [Fact]
    public async Task ToResultAsync_UnixTimeAndTheDateOfTheServer_StoresTheDateOnTheClockOfThisMachine()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, ServerUnixTime), ("Date", ServerDate));
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, timeProvider: timeProvider);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
        timeProvider.ReadCount.ShouldBe(1);
    }

    [Fact]
    public async Task ToResultAsync_UnixTimeAndTheDateOfTheServerWithAnAge_StoresTheDateAsItIs()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, ServerUnixTime), ("Date", ServerDate), ("Age", "30"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, timeProvider: timeProvider);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(new DateTimeOffset(2026, 10, 21, 8, 28, 0, TimeSpan.Zero));
        timeProvider.ReadCount.ShouldBe(0);
    }

    // The largest Unix time of a DateTimeOffset is 253402300799 (9999-12-31T23:59:59Z).
    [Theory]
    [MemberData(nameof(NumbersThatCannotBeParsed))]
    [InlineData("253402300800")]
    public async Task ToResultAsync_UnixTimeThatCannotBeParsed_AddsNothing(string value)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, value));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
    }

    [Theory]
    [InlineData("120", "120", RetryAtText)]
    [InlineData("1.5", "1.5", "2026-10-21T07:26:01.5+00:00")]
    [InlineData(" 120 ", "120", RetryAtText)]
    [InlineData("0", "0", "2026-10-21T07:26:00+00:00")]
    public async Task ToResultAsync_Seconds_StoresTheDelayAndWhenTheWaitEnds(string value, string expectedSeconds, string expectedRetryAt)
    {
        // Arrange
        var expectedDelay = TimeSpan.FromTicks((long)(decimal.Parse(expectedSeconds, CultureInfo.InvariantCulture) * TimeSpan.TicksPerSecond));
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, ("x-ratelimit-reset-after", value));
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var options = CreateOptions("x-ratelimit-reset-after", RateLimitResetFormat.Seconds, timeProvider: timeProvider);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().Delay.ShouldBe(expectedDelay);
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(DateTimeOffset.Parse(expectedRetryAt, CultureInfo.InvariantCulture));
        timeProvider.ReadCount.ShouldBe(1);
    }

    // A delay needs no Date: it counts from when the response was received.
    [Fact]
    public async Task ToResultAsync_SecondsAndTheDateOfTheServer_IgnoresTheDate()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, ("x-ratelimit-reset-after", "120"), ("Date", ServerDate));
        var options = CreateOptions("x-ratelimit-reset-after", RateLimitResetFormat.Seconds);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
    }

    // The largest delay of a TimeSpan is 922,337,203,685.4775807 seconds.
    [Theory]
    [MemberData(nameof(NumbersThatCannotBeParsed))]
    [InlineData("922337203686")]
    public async Task ToResultAsync_SecondsThatCannotBeParsed_AddsNothing(string value)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, ("x-ratelimit-reset-after", value));
        var options = CreateOptions("x-ratelimit-reset-after", RateLimitResetFormat.Seconds);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
    }

    // RFC 3339 (Anthropic, Jira Cloud) with a Z or an offset (also without its colon, as ISO 8601 allows), and an HTTP-date (GitLab
    // RateLimit-ResetTime).
    [Theory]
    [InlineData("2026-10-21T07:28:00Z", RetryAtText)]
    [InlineData("2026-10-21T07:28:00.5Z", "2026-10-21T07:28:00.5+00:00")]
    [InlineData("2026-10-21T07:28:00.1234567Z", "2026-10-21T07:28:00.1234567+00:00")]
    [InlineData("2026-10-21T09:28:00+02:00", RetryAtText)]
    [InlineData("2026-10-21T02:28:00-05:00", RetryAtText)]
    [InlineData("2026-10-21T09:28:00+0200", RetryAtText)]
    [InlineData(" 2026-10-21T07:28:00Z ", RetryAtText)]
    [InlineData("Wed, 21 Oct 2026 07:28:00 GMT", RetryAtText)]
    public async Task ToResultAsync_Date_StoresTheDate(string value, string expectedRetryAt)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, ("anthropic-ratelimit-requests-reset", value));
        var options = CreateOptions("anthropic-ratelimit-requests-reset", RateLimitResetFormat.Date);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(DateTimeOffset.Parse(expectedRetryAt, CultureInfo.InvariantCulture));
        error.ShouldHaveItem<RetryAfter>().Delay.ShouldBeNull();
    }

    [Theory]
    [InlineData("2026-10-21T08:28:00Z")]
    [InlineData("Wed, 21 Oct 2026 08:28:00 GMT")]
    public async Task ToResultAsync_DateAndTheDateOfTheServer_StoresTheDateOnTheClockOfThisMachine(string value)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, value), ("Date", ServerDate));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.Date);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
    }

    // Without an offset, the clock of the date is not known; without seconds or with a lower-case t, it is not RFC 3339 as the APIs
    // send it; a delay of Retry-After is not a date.
    [Theory]
    [InlineData("2026-10-21T07:28:00")]
    [InlineData("2026-10-21")]
    [InlineData("2026-10-21T07:28Z")]
    [InlineData("2026-10-21 07:28:00Z")]
    [InlineData("21 Oct 2026 07:28:00")]
    [InlineData("120")]
    [InlineData(UnixTime)]
    [InlineData("soon")]
    [InlineData("")]
    public async Task ToResultAsync_DateThatCannotBeParsed_AddsNothing(string value)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, value));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.Date);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
    }

    // The format of time.ParseDuration of Go (OpenAI x-ratelimit-reset-requests and -tokens): numbers with a fraction or without, each
    // with a unit, and 0 alone. A part of a tick (100 ns) is rounded up.
    [Theory]
    [InlineData("2m", "120")]
    [InlineData("2m0s", "120")]
    [InlineData("1m30s", "90")]
    [InlineData("1.5m", "90")]
    [InlineData("120s", "120")]
    [InlineData("1h", "3600")]
    [InlineData("1h1m1s", "3661")]
    [InlineData("1s1s", "2")]
    [InlineData("300ms", "0.3")]
    [InlineData("6m0.5s", "360.5")]
    [InlineData(".5s", "0.5")]
    [InlineData("5.s", "5")]
    [InlineData("1us", "0.000001")]
    [InlineData("1µs", "0.000001")]
    [InlineData("1μs", "0.000001")]
    [InlineData("100ns", "0.0000001")]
    [InlineData("1ns", "0.0000001")]
    [InlineData("0", "0")]
    [InlineData("0s", "0")]
    [InlineData(" 2m ", "120")]
    public async Task ToResultAsync_GoDuration_StoresTheDelay(string value, string expectedSeconds)
    {
        // Arrange
        var expectedDelay = TimeSpan.FromTicks((long)(decimal.Parse(expectedSeconds, CultureInfo.InvariantCulture) * TimeSpan.TicksPerSecond));
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, ("x-ratelimit-reset-requests", value));
        var options = CreateOptions("x-ratelimit-reset-requests", RateLimitResetFormat.GoDuration);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().Delay.ShouldBe(expectedDelay);
    }

    // No sign (Go reads + and -), no unit, a unit that Go does not know, white space inside, an exponent, and longer than a TimeSpan
    // (256,204,778 hours and a bit).
    [Theory]
    [InlineData("")]
    [InlineData("2")]
    [InlineData("-2m")]
    [InlineData("+2m")]
    [InlineData("2x")]
    [InlineData("2M")]
    [InlineData("2min")]
    [InlineData("2 m")]
    [InlineData("2m 30s")]
    [InlineData(".s")]
    [InlineData(".")]
    [InlineData("m")]
    [InlineData("2m3")]
    [InlineData("1e3s")]
    [InlineData("1.2.3s")]
    [InlineData("00")]
    [InlineData("256204779h")]
    [InlineData("200000000h100000000h")]
    [InlineData("99999999999999999999999999999h")]
    public async Task ToResultAsync_GoDurationThatCannotBeParsed_AddsNothing(string value)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, ("x-ratelimit-reset-requests", value));
        var options = CreateOptions("x-ratelimit-reset-requests", RateLimitResetFormat.GoDuration);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
    }

    // Two values (two lines of the header) do not say which one counts.
    [Theory]
    [InlineData(RateLimitResetFormat.UnixTime, UnixTime)]
    [InlineData(RateLimitResetFormat.Seconds, "120")]
    [InlineData(RateLimitResetFormat.Date, "2026-10-21T07:28:00Z")]
    [InlineData(RateLimitResetFormat.GoDuration, "2m")]
    public async Task ToResultAsync_ResetTwice_AddsNothing(RateLimitResetFormat format, string value)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, value), (ResetHeader, value));
        var options = CreateOptions(ResetHeader, format);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
    }

    #endregion

    #region the remaining quota

    [Theory]
    [InlineData("0")]
    [InlineData(" 0 ")]
    [InlineData("00")]
    public async Task ToResultAsync_RemainingIsZero_StoresTheReset(string remaining)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime), (RemainingHeader, remaining));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, RemainingHeader);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
    }

    // On any other response the reset says when the window ends, not how long to wait; a remaining header that is missing or cannot
    // be read does not say that the quota is used up (the spend-cap 429 of Anthropic, an ordinary 403 of GitHub).
    [Theory]
    [InlineData("1")]
    [InlineData("4999")]
    [InlineData("-1")]
    [InlineData("0.0")]
    [InlineData("none")]
    [InlineData("")]
    [InlineData("0, 0")]
    public async Task ToResultAsync_RemainingIsNotZero_AddsNothing(string remaining)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime), (RemainingHeader, remaining));
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, RemainingHeader, timeProvider);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
        timeProvider.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task ToResultAsync_RemainingHeaderMissing_AddsNothing()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, RemainingHeader);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
    }

    [Fact]
    public async Task ToResultAsync_RemainingTwice_AddsNothing()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime), (RemainingHeader, "0"), (RemainingHeader, "0"));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, RemainingHeader);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
    }

    // Without a remaining header, the reset counts on every status code of RateLimitResetStatusCodes.
    [Fact]
    public async Task ToResultAsync_NoRemainingHeaderNamed_StoresTheReset()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime), (RemainingHeader, "10"));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
    }

    #endregion

    #region the order of the headers

    [Theory]
    [InlineData("Retry-After", "5")]
    [InlineData("retry-after-ms", "5000")]
    [InlineData("x-ms-retry-after-ms", "5000")]
    public async Task ToResultAsync_ResetAndAHeaderOfTheHint_StoresTheHeaderOfTheHint(string headerName, string value)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime), (headerName, value));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().Delay.ShouldBe(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task ToResultAsync_ResetAndARetryAfterDate_StoresTheDateOfRetryAfter()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime), ("Retry-After", "Wed, 21 Oct 2026 07:30:00 GMT"));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(new DateTimeOffset(2026, 10, 21, 7, 30, 0, TimeSpan.Zero));
    }

    // A header that cannot be parsed passes on to the next one, as among the headers of the hint.
    [Theory]
    [InlineData("Retry-After", "soon")]
    [InlineData("retry-after-ms", "-5")]
    public async Task ToResultAsync_ResetAndAHeaderOfTheHintThatCannotBeParsed_StoresTheReset(string headerName, string value)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime), (headerName, value));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
    }

    // Decision 4: the first reset that counts, in the order of Add.
    [Fact]
    public async Task ToResultAsync_TwoResetsThatCount_StoresTheFirst()
    {
        // Arrange
        using var response = CreateResponse(
            HttpStatusCode.TooManyRequests,
            ("anthropic-ratelimit-requests-reset", "2026-10-21T07:30:00Z"),
            ("anthropic-ratelimit-requests-remaining", "0"),
            ("anthropic-ratelimit-tokens-reset", "2026-10-21T07:28:00Z"),
            ("anthropic-ratelimit-tokens-remaining", "0"));

        var options = CreateAnthropicOptions();

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(new DateTimeOffset(2026, 10, 21, 7, 30, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task ToResultAsync_FirstResetDoesNotCount_StoresTheSecond()
    {
        // Arrange
        using var response = CreateResponse(
            HttpStatusCode.TooManyRequests,
            ("anthropic-ratelimit-requests-reset", "2026-10-21T07:30:00Z"),
            ("anthropic-ratelimit-requests-remaining", "49"),
            ("anthropic-ratelimit-tokens-reset", "2026-10-21T07:28:00Z"),
            ("anthropic-ratelimit-tokens-remaining", "0"));

        var options = CreateAnthropicOptions();

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("soon")]
    public async Task ToResultAsync_FirstResetMissingOrCannotBeParsed_StoresTheSecond(string? firstReset)
    {
        // Arrange
        using var response = CreateResponse(
            HttpStatusCode.TooManyRequests,
            ("anthropic-ratelimit-requests-remaining", "0"),
            ("anthropic-ratelimit-tokens-reset", "2026-10-21T07:28:00Z"),
            ("anthropic-ratelimit-tokens-remaining", "0"));

        if (firstReset is not null)
            response.Headers.TryAddWithoutValidation("anthropic-ratelimit-requests-reset", firstReset);

        var options = CreateAnthropicOptions();

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
    }

    #endregion

    #region the status codes

    [Theory]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.RequestEntityTooLarge)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task ToResultAsync_ResetOnAStatusOfTheOptions_StoresTheReset(HttpStatusCode statusCode)
    {
        // Arrange
        using var response = CreateResponse(statusCode, (ResetHeader, UnixTime), (RemainingHeader, "0"));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, RemainingHeader);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
    }

    // APIs send these headers on every response: the last allowed request may get an ordinary 404 with nothing remaining. A 500 does not
    // say that a limit is used up either.
    [Theory]
    [InlineData(HttpStatusCode.MovedPermanently)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.NotImplemented)]
    public async Task ToResultAsync_ResetOnAnotherStatus_AddsNothing(HttpStatusCode statusCode)
    {
        // Arrange
        using var response = CreateResponse(statusCode, ("x-ratelimit-reset-after", "120"), (RemainingHeader, "0"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var options = CreateOptions("x-ratelimit-reset-after", RateLimitResetFormat.Seconds, RemainingHeader, timeProvider);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
        timeProvider.ReadCount.ShouldBe(0);
    }

    // The status codes of the options are only for the resets: Retry-After is read on every error status code.
    [Fact]
    public async Task ToResultAsync_ResetAndRetryAfterOnAnotherStatus_StoresRetryAfter()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.NotFound, (ResetHeader, UnixTime), (RemainingHeader, "0"), ("Retry-After", "5"));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, RemainingHeader);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().Delay.ShouldBe(TimeSpan.FromSeconds(5));
    }

    // A Retry-After that cannot be parsed passes on to the resets, which are not read on this status code.
    [Fact]
    public async Task ToResultAsync_ResetAndRetryAfterThatCannotBeParsedOnAnotherStatus_AddsNothing()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.NotFound, (ResetHeader, UnixTime), (RemainingHeader, "0"), ("Retry-After", "soon"));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, RemainingHeader);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
        error.IsRetryable().ShouldBeFalse();
    }

    [Fact]
    public async Task ToResultAsync_ResetOnAStatusThatWasRemoved_AddsNothing()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.BadGateway, (ResetHeader, UnixTime), (RemainingHeader, "0"));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, RemainingHeader);
        options.RateLimitResetStatusCodes.Remove(HttpStatusCode.BadGateway);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
    }

    [Fact]
    public async Task ToResultAsync_StatusCodesClearedAndRetryAfter_StoresRetryAfter()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime), (RemainingHeader, "0"), ("Retry-After", "5"));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, RemainingHeader);
        options.RateLimitResetStatusCodes.Clear();

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().Delay.ShouldBe(TimeSpan.FromSeconds(5));
    }

    // The recipe of GitHub in the guide Retry Hint: the primary rate limit answers 403 or 429 with x-ratelimit-remaining: 0.
    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task ToResultAsync_GitHubRecipe_StoresTheResetOfTheUsedUpLimit(HttpStatusCode statusCode)
    {
        // Arrange
        using var response = CreateResponse(statusCode, ("x-ratelimit-reset", ServerUnixTime), ("x-ratelimit-remaining", "0"), ("Date", ServerDate));
        var options = CreateGitHubOptions();

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
        error.IsRetryable().ShouldBeTrue();
    }

    // An ordinary 403 of GitHub (e.g., no access to a repository) has quota left: it stays not retryable.
    [Fact]
    public async Task ToResultAsync_GitHubRecipeOnAForbiddenWithQuotaLeft_AddsNothing()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.Forbidden, ("x-ratelimit-reset", ServerUnixTime), ("x-ratelimit-remaining", "4999"),
            ("Date", ServerDate));

        var options = CreateGitHubOptions();

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
        error.IsRetryable().ShouldBeFalse();
    }

    [Theory]
    [InlineData("""{"status":404}""")]
    [InlineData("""{"status":200}""")]
    [InlineData("""{"detail":"Try later."}""")]
    public async Task ToResultAsync_AnotherStatusInTheBodyOfASuccess_IgnoresTheReset(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, body);
        response.Headers.TryAddWithoutValidation(ResetHeader, UnixTime);
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
    }

    // The status member of problem details of a success takes the place of the status code, as for the headers of the hint.
    [Fact]
    public async Task ToResultAsync_StatusOfTheOptionsInTheBodyOfASuccess_StoresTheReset()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, """{"status":429}""");
        response.Headers.TryAddWithoutValidation(ResetHeader, UnixTime);
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
    }

    #endregion

    #region the clock

    [Fact]
    public async Task ToResultAsync_SecondsAndATimeOfReceiptOnTheRequest_CountsFromThatTime()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, ("x-ratelimit-reset-after", "120"));
        response.RequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/orders");
        response.RequestMessage.Options.Set(MapleResultHttpHandler.ReceivedAtKey, ReceivedAt);
        var timeProvider = new FakeTimeProvider(ReceivedAt.AddMinutes(5));
        var options = CreateOptions("x-ratelimit-reset-after", RateLimitResetFormat.Seconds, timeProvider: timeProvider);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
        timeProvider.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task ToResultAsync_GoDurationWithABodyThatTakesTime_CountsFromBeforeTheBodyIsRead()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var content = new SlowHttpContent("""{ "title": "Too many requests." }""", timeProvider, TimeSpan.FromSeconds(30));
        using var response = ResponseFactory.Create(HttpStatusCode.TooManyRequests, content);
        response.Headers.TryAddWithoutValidation("x-ratelimit-reset-tokens", "2m0s");
        var options = CreateOptions("x-ratelimit-reset-tokens", RateLimitResetFormat.GoDuration, timeProvider: timeProvider);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Title.ShouldBe("Too many requests.");
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public async Task ToResultAsync_UnixTimeWithoutADate_DoesNotReadTheClock()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime));
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, timeProvider: timeProvider);

        // Act
        await ReadErrorAsync(response, options);

        // Assert
        timeProvider.ReadCount.ShouldBe(0);
    }

    #endregion

    #region the body and the functions

    [Fact]
    public async Task ToResultAsync_ResetAndAHintInTheBody_KeepsOnlyTheHintOfTheReset()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.TooManyRequests, """{ "retryAfter": { "seconds": 5 } }""");
        response.Headers.TryAddWithoutValidation(ResetHeader, UnixTime);
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().Delay.ShouldBeNull();
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public async Task ToResultAsync_ResetThatDoesNotCountAndAHintInTheBody_KeepsTheHintOfTheBody()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.TooManyRequests, """{ "retryAfter": { "seconds": 5 } }""");
        response.Headers.TryAddWithoutValidation(ResetHeader, UnixTime);
        response.Headers.TryAddWithoutValidation(RemainingHeader, "3");
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, RemainingHeader);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().Delay.ShouldBe(TimeSpan.FromSeconds(5));
    }

    // The headers have arrived, so the hint is there even when the body cannot be read.
    [Fact]
    public async Task ToResultAsync_ResetAndABodyThatCannotBeRead_StoresTheHintOnUnreadableContent()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new HttpIOException(HttpRequestError.ResponseEnded, "The response ended prematurely."));
        using var response = ResponseFactory.Create(HttpStatusCode.TooManyRequests, content);
        response.Headers.TryAddWithoutValidation(ResetHeader, UnixTime);
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBe(RetryAt);
    }

    // ConfigureError runs last, so the caller can still change the hint.
    [Fact]
    public async Task ToResultAsync_ResetAndConfigureErrorThatSetsAHint_KeepsTheHintOfConfigureError()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime));
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime);
        options.ConfigureError = (_, builder) => builder.Set(new RetryAfter(TimeSpan.FromSeconds(5)));

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().Delay.ShouldBe(TimeSpan.FromSeconds(5));
        error.ShouldHaveItem<RetryAfter>().RetryAt.ShouldBeNull();
    }

    [Fact]
    public async Task ToResultAsync_NoResetNamed_AddsNothing()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime), (RemainingHeader, "0"));
        var options = new MapleResultHttpClientOptions { TimeProvider = new FakeTimeProvider(ReceivedAt) };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        AssertNoHint(error);
    }

    #endregion

    #region round trip with the readers of the Resilience abstractions

    [Fact]
    public async Task ToResultAsync_UnixTime_RetryAfterGivesADate()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, UnixTime));
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.UnixTime, timeProvider: timeProvider);
        var error = await ReadErrorAsync(response, options);

        // Act
        var isRead = error.TryGet<RetryAfter>(out var retryAfter);

        // Assert
        isRead.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Date);
        retryAfter.GetRemaining(timeProvider).ShouldBe(TimeSpan.FromMinutes(2));
        error.IsRetryable().ShouldBeTrue();
    }

    [Fact]
    public async Task ToResultAsync_GoDuration_RetryAfterGivesADelay()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, ("x-ratelimit-reset-tokens", "6m0s"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var options = CreateOptions("x-ratelimit-reset-tokens", RateLimitResetFormat.GoDuration, timeProvider: timeProvider);
        var error = await ReadErrorAsync(response, options);
        timeProvider.Advance(TimeSpan.FromMinutes(1));

        // Act
        var isRead = error.TryGet<RetryAfter>(out var retryAfter);

        // Assert
        isRead.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Delay);
        retryAfter.Delay.ShouldBe(TimeSpan.FromMinutes(6));
        retryAfter.GetRemaining(timeProvider).ShouldBe(TimeSpan.FromMinutes(5));
    }

    // A reset in the past is stored as it is: the wait is over.
    [Fact]
    public async Task ToResultAsync_ResetInThePast_StoresItAndTheWaitIsOver()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, (ResetHeader, "2026-10-21T07:00:00Z"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var options = CreateOptions(ResetHeader, RateLimitResetFormat.Date, timeProvider: timeProvider);
        var error = await ReadErrorAsync(response, options);

        // Act
        var isRead = error.TryGet<RetryAfter>(out var retryAfter);

        // Assert
        isRead.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.GetRemaining(timeProvider).ShouldBe(TimeSpan.Zero);
        error.IsRetryable().ShouldBeTrue();
    }

    #endregion

    #region helper methods

    private static void AssertNoHint(Error error)
    {
        error.Has<RetryAfter>().ShouldBeFalse();
    }

    /// <summary>
    /// The options of the recipe of Anthropic in the guide Retry Hint, with two of its four limits.
    /// </summary>
    private static MapleResultHttpClientOptions CreateAnthropicOptions()
    {
        return new MapleResultHttpClientOptions
        {
            TimeProvider = new FakeTimeProvider(ReceivedAt),
            RateLimitResets =
            {
                { "anthropic-ratelimit-requests-reset", RateLimitResetFormat.Date, "anthropic-ratelimit-requests-remaining" },
                { "anthropic-ratelimit-tokens-reset", RateLimitResetFormat.Date, "anthropic-ratelimit-tokens-remaining" }
            }
        };
    }

    /// <summary>
    /// The options of the recipe of GitHub in the guide Retry Hint.
    /// </summary>
    private static MapleResultHttpClientOptions CreateGitHubOptions()
    {
        return new MapleResultHttpClientOptions
        {
            TimeProvider = new FakeTimeProvider(ReceivedAt),
            RateLimitResetStatusCodes = { HttpStatusCode.Forbidden },
            RateLimitResets = { { "x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining" } }
        };
    }

    private static MapleResultHttpClientOptions CreateOptions(string headerName, RateLimitResetFormat format, string? remainingHeaderName = null,
        FakeTimeProvider? timeProvider = null)
    {
        var options = new MapleResultHttpClientOptions { TimeProvider = timeProvider ?? new FakeTimeProvider(ReceivedAt) };
        options.RateLimitResets.Add(headerName, format, remainingHeaderName);

        return options;
    }

    /// <summary>
    /// An error response without a body, with the headers as given, in their order (not validated, as a server may send anything).
    /// </summary>
    private static HttpResponseMessage CreateResponse(HttpStatusCode statusCode, params (string Name, string Value)[] headers)
    {
        var response = ResponseFactory.Create(statusCode);
        foreach (var (name, value) in headers)
            response.Headers.TryAddWithoutValidation(name, value);

        return response;
    }

    private static async Task<Error> ReadErrorAsync(HttpResponseMessage response, MapleResultHttpClientOptions options)
    {
        var result = await response.ToResultAsync(options, CancellationToken);
        result.Error.ShouldNotBeNull();

        return result.Error;
    }

    #endregion
}
