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
using Maple.Results.Extensions.HttpClient.Headers;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;
using Maple.Results.Extensions.Resilience.Abstractions;
using Maple.Results.Http;
using System.Globalization;
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// The Retry-After header of an error response becomes the retry hint of the error (Rules 10 and 11 of #31), in the metadata format
/// of Maple.Result.Extensions.Resilience.Abstractions.
/// </summary>
public class HttpResponseMessageExtensionsRetryAfterUnitTests
{
    #region consts

    private const string DateHeader = "Wed, 21 Oct 2026 07:28:00 GMT";
    private const string DelayHeader = "120";
    private const string RetryAfterMsHeader = "retry-after-ms";
    private const string RetryAt = "2026-10-21T07:28:00+00:00";

    // The Date and the Retry-After of a server whose clock is an hour ahead: two minutes to wait.
    private const string ServerDate = "Wed, 21 Oct 2026 08:26:00 GMT";
    private const string ServerRetryAfter = "Wed, 21 Oct 2026 08:28:00 GMT";

    private const string XMsRetryAfterMsHeader = "x-ms-retry-after-ms";

    private static readonly DateTimeOffset ReceivedAt = new(2026, 10, 21, 7, 26, 0, TimeSpan.Zero);

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>
    /// Values of a header in milliseconds that give no hint: not a number, negative, with a sign, an exponent, a unit or a list, empty,
    /// and longer than a <see cref="TimeSpan" /> (its largest value is 922,337,203,685,477.5807 milliseconds).
    /// </summary>
    public static TheoryData<string> MillisecondsThatCannotBeParsed =>
    [
        "soon",
        "-5",
        "+1500",
        "1e3",
        "1500ms",
        "1,500",
        "1500, 2500",
        "NaN",
        "Infinity",
        "",
        ".",
        "922337203685478",
        "99999999999999999999999999999999"
    ];

    #region a delay

    // 413: RFC 9110, section 15.5.14; 429: RFC 6585, section 4; 503: RFC 9110, section 15.6.4; 408, 502 and 504 are retryable by their
    // category anyway, and the hint adds when.
    [Theory]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.RequestEntityTooLarge)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task ToResultAsync_DelayOnARetryStatus_StoresTheDelayAndWhenTheWaitEnds(HttpStatusCode statusCode)
    {
        // Arrange
        using var response = CreateResponse(statusCode, DelayHeader);
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public async Task ToResultAsync_ZeroDelay_StoresZeroAndTheTimeOfReceipt()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.ServiceUnavailable, "0");
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(0m);
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe("2026-10-21T07:26:00+00:00");
    }

    [Fact]
    public async Task ToResultAsync_Delay_ReadsTheClockOnce()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.ServiceUnavailable, DelayHeader);
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        await ReadErrorAsync(response, timeProvider);

        // Assert
        timeProvider.ReadCount.ShouldBe(1);
    }

    // The delay counts from the moment the response is received (RFC 9110, section 10.2.3), not from when its body has been read.
    [Fact]
    public async Task ToResultAsync_DelayWithABodyThatTakesTime_CountsFromBeforeTheBodyIsRead()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var content = new SlowHttpContent("""{ "title": "Try again later." }""", timeProvider, TimeSpan.FromSeconds(30));
        using var response = ResponseFactory.Create(HttpStatusCode.ServiceUnavailable, content);
        response.Headers.TryAddWithoutValidation("Retry-After", DelayHeader);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.Title.ShouldBe("Try again later.");
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public async Task ToResultAsync_DelayWithoutATimeProvider_CountsFromTheSystemClock()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.ServiceUnavailable, DelayHeader);
        var before = DateTimeOffset.UtcNow;

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        var after = DateTimeOffset.UtcNow;
        result.Error.ShouldNotBeNull();
        result.Error.TryGetRetryAfter(out var retryAfter).ShouldBeTrue();
        retryAfter.RetryAt.ShouldNotBeNull();
        retryAfter.RetryAt.Value.ShouldBeGreaterThanOrEqualTo(before.AddSeconds(120));
        retryAfter.RetryAt.Value.ShouldBeLessThanOrEqualTo(after.AddSeconds(121));
    }

    // The handler of AddMapleResult notes the time when the response arrives, which is earlier than the call of ToResultAsync.
    [Fact]
    public async Task ToResultAsync_DelayAndATimeOfReceiptOnTheRequest_CountsFromThatTime()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.ServiceUnavailable, DelayHeader);
        response.RequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/orders");
        response.RequestMessage.Options.Set(MapleResultHttpHandler.ReceivedAtKey, ReceivedAt);
        var timeProvider = new FakeTimeProvider(ReceivedAt.AddMinutes(5));

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
        timeProvider.ReadCount.ShouldBe(0);
    }

    #endregion

    #region a delay in milliseconds

    // retry-after-ms and x-ms-retry-after-ms (Azure.Core, the SDKs of OpenAI and Anthropic): a delay in milliseconds. The hint keeps the
    // fraction of a second, also in the date; only a part of a tick (100 ns) is rounded up, so the hint is never earlier than asked.
    [Theory]
    [InlineData(RetryAfterMsHeader, "120000", "120", RetryAt)]
    [InlineData(XMsRetryAfterMsHeader, "120000", "120", RetryAt)]
    [InlineData(RetryAfterMsHeader, "1500", "1.5", "2026-10-21T07:26:01.5+00:00")]
    [InlineData(RetryAfterMsHeader, "1500.5", "1.5005", "2026-10-21T07:26:01.5005+00:00")]
    [InlineData(RetryAfterMsHeader, "0.5", "0.0005", "2026-10-21T07:26:00.0005+00:00")]
    [InlineData(RetryAfterMsHeader, "0.00001", "0.0000001", "2026-10-21T07:26:00.0000001+00:00")]
    [InlineData(RetryAfterMsHeader, "0", "0", "2026-10-21T07:26:00+00:00")]
    [InlineData(RetryAfterMsHeader, " 1000 ", "1", "2026-10-21T07:26:01+00:00")]
    public async Task ToResultAsync_DelayInMilliseconds_StoresTheDelayAndWhenTheWaitEnds(string headerName, string value, string expectedSeconds,
        string expectedRetryAt)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, (headerName, value));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(decimal.Parse(expectedSeconds, CultureInfo.InvariantCulture));
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(expectedRetryAt);
        timeProvider.ReadCount.ShouldBe(1);
    }

    [Theory]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.RequestEntityTooLarge)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task ToResultAsync_DelayInMillisecondsOnARetryStatus_StoresTheDelay(HttpStatusCode statusCode)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(statusCode, (RetryAfterMsHeader, "120000"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
    }

    [Theory]
    [InlineData(HttpStatusCode.MovedPermanently)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ToResultAsync_DelayInMillisecondsOnAnotherStatus_AddsNothing(HttpStatusCode statusCode)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(statusCode, (RetryAfterMsHeader, "120000"), (XMsRetryAfterMsHeader, "120000"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterSeconds);
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterDate);
        timeProvider.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task ToResultAsync_DelayInMillisecondsOnAStatusThatTheOptionsAdd_StoresTheDelay()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.Conflict, (RetryAfterMsHeader, "120000"));
        var options = new MapleResultHttpClientOptions { TimeProvider = new FakeTimeProvider(ReceivedAt), RetryAfterStatusCodes = { HttpStatusCode.Conflict } };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
    }

    [Fact]
    public async Task ToResultAsync_DelayInMillisecondsWithABodyThatTakesTime_CountsFromBeforeTheBodyIsRead()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var content = new SlowHttpContent("""{ "title": "Try again later." }""", timeProvider, TimeSpan.FromSeconds(30));
        using var response = ResponseFactory.Create(HttpStatusCode.ServiceUnavailable, content);
        response.Headers.TryAddWithoutValidation(RetryAfterMsHeader, "120000");

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.Title.ShouldBe("Try again later.");
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public async Task ToResultAsync_DelayInMillisecondsAndATimeOfReceiptOnTheRequest_CountsFromThatTime()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.ServiceUnavailable, (RetryAfterMsHeader, "120000"));
        response.RequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/orders");
        response.RequestMessage.Options.Set(MapleResultHttpHandler.ReceivedAtKey, ReceivedAt);
        var timeProvider = new FakeTimeProvider(ReceivedAt.AddMinutes(5));

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
        timeProvider.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task ToResultAsync_DelayInMillisecondsAndAHintInTheBody_KeepsOnlyTheHintOfTheHeader()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, """{ "retryAfterSeconds": 5 }""", (RetryAfterMsHeader, "120000"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public async Task ToResultAsync_DelayInMillisecondsAndABodyThatCannotBeRead_StoresTheHintOnUnreadableContent()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new HttpIOException(HttpRequestError.ResponseEnded, "The response ended prematurely."));
        using var response = ResponseFactory.Create(HttpStatusCode.ServiceUnavailable, content);
        response.Headers.TryAddWithoutValidation(XMsRetryAfterMsHeader, "120000");
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
    }

    [Fact]
    public async Task ToResultAsync_DelayInMilliseconds_TryGetRetryAfterGivesTheTimeThatIsLeft()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, (RetryAfterMsHeader, "1500"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var error = await ReadErrorAsync(response, timeProvider);
        timeProvider.Advance(TimeSpan.FromSeconds(1));

        // Act
        var isRead = error.TryGetRetryAfter(out var retryAfter, timeProvider);

        // Assert
        isRead.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Delay);
        retryAfter.Delay.ShouldBe(TimeSpan.FromMilliseconds(1500));
        retryAfter.GetRemaining(timeProvider).ShouldBe(TimeSpan.FromMilliseconds(500));
        error.IsRetryable().ShouldBeTrue();
    }

    #endregion

    #region the order of the headers

    // The order of Azure.Core: retry-after-ms, then x-ms-retry-after-ms, then Retry-After.
    [Fact]
    public async Task ToResultAsync_RetryAfterMsAndXMsRetryAfterMs_StoresRetryAfterMs()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, (XMsRetryAfterMsHeader, "30000"), (RetryAfterMsHeader, "1500"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(1.5m);
    }

    [Theory]
    [InlineData(RetryAfterMsHeader, DelayHeader)]
    [InlineData(XMsRetryAfterMsHeader, DelayHeader)]
    [InlineData(RetryAfterMsHeader, DateHeader)]
    public async Task ToResultAsync_DelayInMillisecondsAndRetryAfter_StoresTheDelayInMilliseconds(string headerName, string retryAfter)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, ("Retry-After", retryAfter), (headerName, "1500"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(1.5m);
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe("2026-10-21T07:26:01.5+00:00");
    }

    // A value that gives no hint passes on to the next header; Azure.Core would skip x-ms-retry-after-ms here.
    [Theory]
    [MemberData(nameof(MillisecondsThatCannotBeParsed))]
    public async Task ToResultAsync_RetryAfterMsThatCannotBeParsed_ReadsXMsRetryAfterMs(string value)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, (RetryAfterMsHeader, value), (XMsRetryAfterMsHeader, "1500"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(1.5m);
    }

    [Theory]
    [MemberData(nameof(MillisecondsThatCannotBeParsed))]
    public async Task ToResultAsync_DelayInMillisecondsThatCannotBeParsed_ReadsRetryAfter(string value)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, (RetryAfterMsHeader, value), (XMsRetryAfterMsHeader, value), ("Retry-After", DelayHeader));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
    }

    [Theory]
    [MemberData(nameof(MillisecondsThatCannotBeParsed))]
    public async Task ToResultAsync_DelayInMillisecondsThatCannotBeParsedAlone_AddsNothing(string value)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, (RetryAfterMsHeader, value));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterSeconds);
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterDate);
        timeProvider.ReadCount.ShouldBe(0);
    }

    // Two values of one header (two lines, or a list) do not say which one counts.
    [Fact]
    public async Task ToResultAsync_RetryAfterMsTwice_ReadsTheNextHeader()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, (RetryAfterMsHeader, "1500"), (RetryAfterMsHeader, "2500"), ("Retry-After", DelayHeader));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
    }

    #endregion

    #region a date

    [Theory]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.RequestEntityTooLarge)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task ToResultAsync_DateOnARetryStatus_StoresTheDateOnly(HttpStatusCode statusCode)
    {
        // Arrange
        using var response = CreateResponse(statusCode, DateHeader);
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterSeconds);
        timeProvider.ReadCount.ShouldBe(0);
    }

    #endregion

    #region a date and the Date header

    // A date is on the clock of the server, and so is the Date header of the same response (RFC 9110, section 6.6.1): the date minus Date
    // needs no shared clock, and counts from when the response was received. Received at 07:26:00 here.
    [Theory]
    [InlineData("Wed, 21 Oct 2026 07:28:00 GMT", "Wed, 21 Oct 2026 07:26:00 GMT", RetryAt)]
    [InlineData(ServerRetryAfter, ServerDate, RetryAt)]
    [InlineData("Wed, 21 Oct 2026 06:58:00 GMT", "Wed, 21 Oct 2026 06:56:00 GMT", RetryAt)]
    [InlineData("Wed, 21 Oct 2026 07:28:00 GMT", "Wed, 21 Oct 2026 07:25:59 GMT", "2026-10-21T07:28:01+00:00")]
    [InlineData("Thu, 22 Oct 2026 07:26:00 GMT", "Wed, 21 Oct 2026 07:26:00 GMT", "2026-10-22T07:26:00+00:00")]
    public async Task ToResultAsync_DateAndTheDateOfTheServer_StoresTheDateOnTheClockOfThisMachine(string retryAfter, string date, string expectedRetryAt)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, ("Retry-After", retryAfter), ("Date", date));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(expectedRetryAt);
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterSeconds);
        timeProvider.ReadCount.ShouldBe(1);
    }

    [Theory]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.RequestEntityTooLarge)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task ToResultAsync_DateAndTheDateOfTheServerOnARetryStatus_StoresTheCorrectedDate(HttpStatusCode statusCode)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(statusCode, ("Retry-After", ServerRetryAfter), ("Date", ServerDate));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
    }

    // The corrected date is still a date: a reader is not told that the server sent seconds.
    [Fact]
    public async Task ToResultAsync_DateAndTheDateOfTheServer_TryGetRetryAfterGivesADate()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.ServiceUnavailable, ("Retry-After", ServerRetryAfter), ("Date", ServerDate));
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var error = await ReadErrorAsync(response, timeProvider);
        timeProvider.Advance(TimeSpan.FromSeconds(30));

        // Act
        var isRead = error.TryGetRetryAfter(out var retryAfter, timeProvider);

        // Assert
        isRead.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Date);
        retryAfter.Delay.ShouldBeNull();
        retryAfter.RetryAt.ShouldBe(ReceivedAt.AddMinutes(2));
        retryAfter.GetRemaining(timeProvider).ShouldBe(TimeSpan.FromSeconds(90));
    }

    [Fact]
    public async Task ToResultAsync_DateAndTheDateOfTheServerAndATimeOfReceiptOnTheRequest_CountsFromThatTime()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.ServiceUnavailable, ("Retry-After", ServerRetryAfter), ("Date", ServerDate));
        response.RequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/orders");
        response.RequestMessage.Options.Set(MapleResultHttpHandler.ReceivedAtKey, ReceivedAt);
        var timeProvider = new FakeTimeProvider(ReceivedAt.AddMinutes(5));

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
        timeProvider.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task ToResultAsync_DateAndTheDateOfTheServerWithABodyThatTakesTime_CountsFromBeforeTheBodyIsRead()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var content = new SlowHttpContent("""{ "title": "Try again later." }""", timeProvider, TimeSpan.FromSeconds(30));
        using var response = ResponseFactory.Create(HttpStatusCode.ServiceUnavailable, content);
        response.Headers.TryAddWithoutValidation("Retry-After", ServerRetryAfter);
        response.Headers.TryAddWithoutValidation("Date", ServerDate);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.Title.ShouldBe("Try again later.");
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
    }

    // A Date that cannot be parsed, or two of them (which one counts is not said), is no Date: the date is stored as it is, without the
    // clock.
    [Theory]
    [InlineData("yesterday")]
    [InlineData("")]
    [InlineData("1793000000")]
    [InlineData("21 Oct 2026")]
    public async Task ToResultAsync_DateAndADateThatCannotBeParsed_StoresTheDateAsItIs(string date)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, ("Retry-After", ServerRetryAfter), ("Date", date));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe("2026-10-21T08:28:00+00:00");
        timeProvider.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task ToResultAsync_DateAndTwoDates_StoresTheDateAsItIs()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, ("Retry-After", ServerRetryAfter), ("Date", ServerDate), ("Date", "Wed, 21 Oct 2026 07:26:00 GMT"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe("2026-10-21T08:28:00+00:00");
        timeProvider.ReadCount.ShouldBe(0);
    }

    // A response from a cache has the Date of the origin, not of when it was sent (RFC 9111, section 5.1): the Date is ignored, as the
    // AWS SDKs do, also when the value of Age cannot be parsed.
    [Theory]
    [InlineData("30")]
    [InlineData("0")]
    [InlineData("-5")]
    public async Task ToResultAsync_DateAndTheDateOfTheServerWithAnAge_StoresTheDateAsItIs(string age)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.ServiceUnavailable, ("Retry-After", ServerRetryAfter), ("Date", ServerDate), ("Age", age));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe("2026-10-21T08:28:00+00:00");
        timeProvider.ReadCount.ShouldBe(0);
    }

    // No special case: the date is before the time of receipt, so the wait is over, and the error is retryable by its hint. The date is
    // not compared with the clock of this machine, which would mix the two clocks.
    [Fact]
    public async Task ToResultAsync_DateBeforeTheDateOfTheServer_StoresADateBeforeTheTimeOfReceipt()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.ServiceUnavailable, ("Retry-After", "Wed, 21 Oct 2026 07:28:00 GMT"), ("Date", "Wed, 21 Oct 2026 07:30:00 GMT"));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe("2026-10-21T07:24:00+00:00");
        error.TryGetRetryAfter(out var retryAfter, timeProvider).ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.GetRemaining(timeProvider).ShouldBe(TimeSpan.Zero);
        error.IsRetryable().ShouldBeTrue();
    }

    // A correction outside the range of DateTimeOffset cannot be stored: the date is stored as it is.
    [Theory]
    [InlineData("Mon, 01 Jan 0001 00:00:00 GMT", "Fri, 31 Dec 9999 23:59:59 GMT", "0001-01-01T00:00:00+00:00")]
    [InlineData("Fri, 31 Dec 9999 23:59:59 GMT", "Mon, 01 Jan 0001 00:00:00 GMT", "9999-12-31T23:59:59+00:00")]
    public async Task ToResultAsync_DateWhoseCorrectionOverflows_StoresTheDateAsItIs(string retryAfter, string date, string expectedRetryAt)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.ServiceUnavailable, ("Retry-After", retryAfter), ("Date", date));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(expectedRetryAt);
    }

    // A delay needs no Date: it already counts from when the response was received.
    [Fact]
    public async Task ToResultAsync_DelayAndTheDateOfTheServer_IgnoresTheDate()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.ServiceUnavailable, ("Retry-After", DelayHeader), ("Date", ServerDate));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
    }

    // The body is not the header, and its server may not be the one that wrote Date.
    [Fact]
    public async Task ToResultAsync_DateInTheBodyAndTheDateOfTheServer_StoresTheDateOfTheBodyAsItIs()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.ServiceUnavailable, """{ "retryAfterDate": "2026-10-21T08:28:00+00:00" }""", ("Date", ServerDate));
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe("2026-10-21T08:28:00+00:00");
        timeProvider.ReadCount.ShouldBe(0);
    }

    #endregion

    #region no hint

    // On 3xx the header times a redirect (RFC 9110, section 10.2.3). On the others the same request fails again or has to change first
    // (409 Conflict, 412 Precondition Failed, 417 Expectation Failed, 424 Failed Dependency, 425 Too Early), and a hint would make the error
    // retryable.
    [Theory]
    [InlineData(HttpStatusCode.MovedPermanently)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.PreconditionFailed)]
    [InlineData(HttpStatusCode.ExpectationFailed)]
    [InlineData(HttpStatusCode.FailedDependency)]
    [InlineData((HttpStatusCode)425)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ToResultAsync_DelayOnAnotherStatus_AddsNothing(HttpStatusCode statusCode)
    {
        // Arrange
        using var response = CreateResponse(statusCode, DelayHeader);
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterSeconds);
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterDate);
        timeProvider.ReadCount.ShouldBe(0);
    }

    [Theory]
    [InlineData("soon")]
    [InlineData("-5")]
    [InlineData("1.5")]
    [InlineData("120 seconds")]
    [InlineData("21 Oct 2026")]
    public async Task ToResultAsync_HeaderThatCannotBeParsed_AddsNothing(string header)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.ServiceUnavailable, header);
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterSeconds);
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterDate);
    }

    [Fact]
    public async Task ToResultAsync_NoHeader_AddsNothingAndDoesNotReadTheClock()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.ServiceUnavailable, null);
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterSeconds);
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterDate);
        timeProvider.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task ToResultAsync_NoHeaderAndAHintInTheBody_KeepsTheHintOfTheBody()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.ServiceUnavailable, null, """{ "retryAfterSeconds": 5 }""");
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TryGetMetadata<int>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(5);
    }

    #endregion

    #region the header wins over the body

    [Fact]
    public async Task ToResultAsync_DelayAndAHintInTheBodyInAnyCase_KeepsOnlyTheHintOfTheHeader()
    {
        // Arrange
        const string Body = """{ "RetryAfterSeconds": 5, "RETRYAFTERDATE": "2020-01-01T00:00:00+00:00" }""";
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, DelayHeader, Body);
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        var hintKeys = error.Metadata.Keys
            .Where(key => key.StartsWith("retryAfter", StringComparison.OrdinalIgnoreCase))
            .ToList();

        hintKeys.ShouldBe([ResilienceMetadataKeys.RetryAfterSeconds, ResilienceMetadataKeys.RetryAfterDate], ignoreOrder: true);
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public async Task ToResultAsync_DateAndADelayInTheBody_KeepsOnlyTheDateOfTheHeader()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, DateHeader, """{ "retryAfterSeconds": 5 }""");
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterSeconds);
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public async Task ToResultAsync_DelayAndADetailTemplatedInTheBody_KeepsTheTemplate()
    {
        // Arrange
        const string Body = """{ "detailTemplated": { "templateId": "rate.limited", "params": { "limit": 100 } } }""";
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, DelayHeader, Body);
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.DetailTemplated.ShouldBe(new TemplatedMessage("rate.limited", ("limit", 100)));
    }

    [Fact]
    public async Task ToResultAsync_DelayAndAFunctionThatReturnsAHint_KeepsTheHintOfTheHeader()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.ServiceUnavailable, DelayHeader);
        var options = new MapleResultHttpClientOptions { TimeProvider = new FakeTimeProvider(ReceivedAt) };

        // Act
        var result = await response.ToResultAsync<object>(
            (_, context) => ErrorBuilder
                .Unavailable(ErrorUri.None, context.DefaultTitle)
                .WithRetryAfter(TimeSpan.FromSeconds(5))
                .Build(),
            options,
            CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
    }

    [Fact]
    public async Task ToResultAsync_DelayAndAFunctionThatChangesTheBuilder_KeepsTheHintOfTheHeader()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.ServiceUnavailable, DelayHeader);
        var options = new MapleResultHttpClientOptions { TimeProvider = new FakeTimeProvider(ReceivedAt) };

        // Act
        var result = await response.ToResultAsync<object>((_, _, builder) => builder.WithRetryAfter(TimeSpan.FromSeconds(5)), options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
    }

    // ConfigureError runs last, so the caller can still change the hint.
    [Fact]
    public async Task ToResultAsync_DelayAndConfigureErrorThatSetsAHint_KeepsTheHintOfConfigureError()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.ServiceUnavailable, DelayHeader);
        var options = new MapleResultHttpClientOptions
        {
            TimeProvider = new FakeTimeProvider(ReceivedAt),
            ConfigureError = (_, builder) => builder.WithRetryAfter(TimeSpan.FromSeconds(5))
        };

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(5m);
        result.Error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterDate);
    }

    #endregion

    #region a failure while reading the body

    // The headers have arrived, so the hint is there even when the body cannot be read (Rule 16 of #28).
    [Fact]
    public async Task ToResultAsync_DelayAndABodyThatCannotBeRead_StoresTheHintOnUnreadableContent()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new HttpIOException(HttpRequestError.ResponseEnded, "The response ended prematurely."));
        using var response = ResponseFactory.Create(HttpStatusCode.ServiceUnavailable, content);
        response.Headers.TryAddWithoutValidation("Retry-After", DelayHeader);
        var timeProvider = new FakeTimeProvider(ReceivedAt);

        // Act
        var error = await ReadErrorAsync(response, timeProvider);

        // Assert
        error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe(RetryAt);
    }

    #endregion

    #region the status codes of the options

    [Fact]
    public async Task ToResultAsync_DelayOnAStatusThatTheOptionsAdd_StoresTheDelay()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.Conflict, DelayHeader);
        var options = new MapleResultHttpClientOptions { TimeProvider = new FakeTimeProvider(ReceivedAt), RetryAfterStatusCodes = { HttpStatusCode.Conflict } };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
        error.IsRetryable().ShouldBeTrue();
    }

    // A hint makes any error retryable, so the members of the body are read only where the header is: also when every member is accepted.
    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ToResultAsync_HintInTheBodyOnAnotherStatus_IsDropped(HttpStatusCode statusCode)
    {
        // Arrange
        const string Body = """{ "retryable": true, "retryAfterSeconds": 5, "retryAfterDate": "2026-10-21T07:28:00+00:00" }""";
        using var response = CreateResponse(statusCode, null, Body);
        var options = new MapleResultHttpClientOptions { TimeProvider = new FakeTimeProvider(ReceivedAt) };
        options.MetadataFromBody.Add(_ => true);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Metadata.Keys.ShouldBe([HttpMetadataKeys.HttpStatusCode]);
        error.IsRetryable().ShouldBeFalse();
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, false)]
    [InlineData(HttpStatusCode.TooManyRequests, false)]
    [InlineData(HttpStatusCode.Conflict, true)]
    public async Task ToResultAsync_RetryableInTheBodyOnARetryStatus_IsRead(HttpStatusCode statusCode, bool retryable)
    {
        // Arrange
        var body = retryable
            ? """{ "retryable": true }"""
            : """{ "retryable": false }""";

        using var response = CreateResponse(statusCode, null, body);
        var options = new MapleResultHttpClientOptions { TimeProvider = new FakeTimeProvider(ReceivedAt), RetryAfterStatusCodes = { HttpStatusCode.Conflict } };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<bool>(ResilienceMetadataKeys.Retryable, out var value).ShouldBeTrue();
        value.ShouldBe(retryable);
        error.IsRetryable().ShouldBe(retryable);
    }

    #endregion

    #region round trip with the readers of the Resilience abstractions

    [Fact]
    public async Task ToResultAsync_Delay_TryGetRetryAfterGivesTheTimeThatIsLeft()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.TooManyRequests, DelayHeader);
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var error = await ReadErrorAsync(response, timeProvider);
        timeProvider.Advance(TimeSpan.FromSeconds(30));

        // Act
        var isRead = error.TryGetRetryAfter(out var retryAfter, timeProvider);

        // Assert
        isRead.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Delay);
        retryAfter.Delay.ShouldBe(TimeSpan.FromSeconds(120));
        retryAfter.RetryAt.ShouldBe(ReceivedAt.AddSeconds(120));
        retryAfter.GetRemaining(timeProvider).ShouldBe(TimeSpan.FromSeconds(90));
    }

    [Fact]
    public async Task ToResultAsync_Date_TryGetRetryAfterGivesTheTimeThatIsLeft()
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.ServiceUnavailable, DateHeader);
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var error = await ReadErrorAsync(response, timeProvider);

        // Act
        var isRead = error.TryGetRetryAfter(out var retryAfter, timeProvider);

        // Assert
        isRead.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Date);
        retryAfter.Delay.ShouldBeNull();
        retryAfter.GetRemaining(timeProvider).ShouldBe(TimeSpan.FromMinutes(2));
    }

    #endregion

    #region the recipes of the guide Retry Hint

    // "The server says whether to retry": x-should-retry is read in ConfigureError, and wins over the category and the hint.
    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, "false", false)]
    [InlineData(HttpStatusCode.BadRequest, "true", true)]
    public async Task ToResultAsync_ShouldRetryRecipe_StoresTheAnswerOfTheServer(HttpStatusCode statusCode, string shouldRetry, bool expected)
    {
        // Arrange
        using var response = CreateResponseWithHeaders(statusCode, ("Retry-After", DelayHeader), ("x-should-retry", shouldRetry));
        var options = CreateShouldRetryOptions();

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<bool>(ResilienceMetadataKeys.Retryable, out var retryable).ShouldBeTrue();
        retryable.ShouldBe(expected);
        error.IsRetryable().ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("maybe")]
    public async Task ToResultAsync_ShouldRetryRecipeWithoutAnAnswer_StoresNoFlag(string? shouldRetry)
    {
        // Arrange
        using var response = CreateResponse(HttpStatusCode.ServiceUnavailable, DelayHeader);
        if (shouldRetry is not null)
            response.Headers.TryAddWithoutValidation("x-should-retry", shouldRetry);

        var options = CreateShouldRetryOptions();

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.Retryable);
        error.IsRetryable().ShouldBeTrue();
    }

    // "Rate limits": the limit and what is left of it are stored as text with MetadataFromHeaders.
    [Fact]
    public async Task ToResultAsync_RateLimitRecipe_StoresTheLimitAndWhatIsLeft()
    {
        // Arrange
        using var response = CreateResponseWithHeaders(HttpStatusCode.TooManyRequests, ("X-RateLimit-Limit", "60"), ("X-RateLimit-Remaining", "0"), ("X-RateLimit-Reset", "1793000000"));
        var options = new MapleResultHttpClientOptions
        {
            MetadataFromHeaders =
            {
                { "rateLimitLimit", "X-RateLimit-Limit" },
                { "rateLimitRemaining", "X-RateLimit-Remaining" }
            }
        };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>("rateLimitLimit", out var limit).ShouldBeTrue();
        limit.ShouldBe("60");
        error.TryGetMetadata<string>("rateLimitRemaining", out var remaining).ShouldBeTrue();
        remaining.ShouldBe("0");
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterSeconds);
        error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterDate);
    }

    #endregion

    #region helper methods

    /// <summary>
    /// The options of the recipe “The server says whether to retry” of the guide Retry Hint.
    /// </summary>
    private static MapleResultHttpClientOptions CreateShouldRetryOptions()
    {
        return new MapleResultHttpClientOptions
        {
            TimeProvider = new FakeTimeProvider(ReceivedAt),
            ConfigureError = (context, builder) =>
            {
                if (context.Response.Headers.TryGetValues("x-should-retry", out var values)
                    && bool.TryParse(values.SingleOrDefault(), out var shouldRetry))
                {
                    builder.WithRetryable(shouldRetry);
                }
            }
        };
    }

    /// <summary>
    /// An error response, with the Retry-After header as given (not validated, as a server may send anything) and a problem details
    /// body when one is given.
    /// </summary>
    private static HttpResponseMessage CreateResponse(HttpStatusCode statusCode, string? retryAfter, string? body = null)
    {
        var response = body is null
            ? ResponseFactory.Create(statusCode)
            : ResponseFactory.CreateProblemDetails(statusCode, body);

        if (retryAfter is not null)
            response.Headers.TryAddWithoutValidation("Retry-After", retryAfter);

        return response;
    }

    /// <summary>
    /// An error response with the headers as given, in their order (not validated), and a problem details body when one is given.
    /// </summary>
    private static HttpResponseMessage CreateResponseWithHeaders(HttpStatusCode statusCode, params (string Name, string Value)[] headers)
    {
        return CreateResponseWithHeaders(statusCode, null, headers);
    }

    /// <inheritdoc cref="CreateResponseWithHeaders(HttpStatusCode, ValueTuple{string, string}[])" />
    private static HttpResponseMessage CreateResponseWithHeaders(HttpStatusCode statusCode, string? body, params (string Name, string Value)[] headers)
    {
        var response = CreateResponse(statusCode, null, body);
        foreach (var (name, value) in headers)
            response.Headers.TryAddWithoutValidation(name, value);

        return response;
    }

    private static Task<Error> ReadErrorAsync(HttpResponseMessage response, TimeProvider timeProvider)
    {
        var options = new MapleResultHttpClientOptions { TimeProvider = timeProvider };

        return ReadErrorAsync(response, options);
    }

    private static async Task<Error> ReadErrorAsync(HttpResponseMessage response, MapleResultHttpClientOptions options)
    {
        var result = await response.ToResultAsync(options, CancellationToken);
        result.Error.ShouldNotBeNull();

        return result.Error;
    }

    #endregion
}
