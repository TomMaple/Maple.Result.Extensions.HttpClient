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
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// The Retry-After header of an error response becomes the retry hint of the error (Rules 10 and 11 of #31), in the metadata format
/// of Maple.Result.Extensions.Resilience.Abstractions.
/// </summary>
public class HttpResponseMessageExtensionsRetryAfterUnitTests
{
    private const string DelayHeader = "120";
    private const string DateHeader = "Wed, 21 Oct 2026 07:28:00 GMT";
    private const string RetryAt = "2026-10-21T07:28:00+00:00";

    private static readonly DateTimeOffset ReceivedAt = new(2026, 10, 21, 7, 26, 0, TimeSpan.Zero);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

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
        error.TryGetMetadata<long>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120L);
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
        error.TryGetMetadata<long>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(0L);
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
        error.TryGetMetadata<long>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120L);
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
        result.Error.TryGetMetadata<long>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120L);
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
        result.Error.TryGetMetadata<long>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120L);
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
        result.Error.TryGetMetadata<long>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(5L);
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
        error.TryGetMetadata<long>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120L);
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
        error.TryGetMetadata<long>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120L);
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

    #region helper methods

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
