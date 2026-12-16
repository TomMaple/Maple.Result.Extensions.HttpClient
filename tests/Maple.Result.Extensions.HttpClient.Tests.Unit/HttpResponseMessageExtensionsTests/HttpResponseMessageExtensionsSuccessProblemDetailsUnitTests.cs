// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.TestData;
using Maple.Results.Extensions.Resilience.Abstractions;
using Maple.Results.Http;
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// Problem details of a response with a success status: <see cref="MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError" />, on by default (#56).
/// </summary>
public class HttpResponseMessageExtensionsSuccessProblemDetailsUnitTests
{
    #region consts

    private const string FixedTitle = "The response reports a problem.";

    private const string Problem = """
        {
          "type": "https://example.com/problems/out-of-stock",
          "title": "Out of stock",
          "status": 409,
          "detail": "Item 7 is not in stock."
        }
        """;

    private static readonly DateTimeOffset ReceivedAt = new(2026, 10, 21, 7, 26, 0, TimeSpan.Zero);

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static MapleResultHttpClientOptions OptionOff => new() { MapSuccessProblemDetailsAsError = false };

    #region the option

    // The default: a server that sends problem details states that the body is a problem, whatever the status code says.
    [Fact]
    public async Task ToResultFromJsonAsync_DefaultOptions_ReturnsTheErrorOfTheBody()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, Problem);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
        result.Error.TypeUri.ToString().ShouldBe("https://example.com/problems/out-of-stock");
        result.Error.Title.ShouldBe("Out of stock");
        result.Error.Detail.ShouldBe("Item 7 is not in stock.");
    }

    [Fact]
    public async Task ToResultAsync_DefaultOptions_ReturnsTheErrorOfTheBody()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, Problem);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
        result.Error.Title.ShouldBe("Out of stock");
    }

    // Turned off, the status code alone decides, and the members that Order does not have are skipped.
    [Fact]
    public async Task ToResultFromJsonAsync_OptionOff_ReadsTheValue()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, Problem);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(OptionOff, CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(new Order(0, null));
    }

    [Fact]
    public async Task ToResultAsync_OptionOff_IsASuccess()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, Problem);

        // Act
        var result = await response.ToResultAsync(OptionOff, CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    // The options of the request, as AddMapleResult sets them, count as those of the call.
    [Fact]
    public async Task ToResultAsync_OptionOffOnTheRequest_IsASuccess()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://shop.example.com/orders");
        request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, OptionOff);
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, Problem);
        response.RequestMessage = request;

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Theory]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.Accepted)]
    [InlineData(HttpStatusCode.PartialContent)]
    [InlineData((HttpStatusCode)299)]
    public async Task ToResultAsync_AnySuccessStatus_ReturnsTheErrorOfTheBody(HttpStatusCode statusCode)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(statusCode, Problem);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
        result.Error.TryGetMetadata<int>(HttpMetadataKeys.HttpStatusCode, out var httpStatusCode).ShouldBeTrue();
        httpStatusCode.ShouldBe((int)statusCode);
    }

    #endregion

    #region the media type

    [Theory]
    [InlineData("application/problem+json")]
    [InlineData("APPLICATION/PROBLEM+JSON")]
    [InlineData("application/problem+json; charset=utf-8")]
    [InlineData("Application/Problem+Json; charset=UTF-8")]
    public async Task ToResultAsync_ProblemJsonWithAnyCaseAndParameters_ReturnsTheErrorOfTheBody(string contentType)
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.OK, Problem, contentType);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Title.ShouldBe("Out of stock");
    }

    // application/json and the other +json types are those of a normal success body, which often has a title, a status or a type.
    [Theory]
    [InlineData("application/json")]
    [InlineData("application/vnd.api+json")]
    [InlineData("application/problem+xml")]
    [InlineData("text/plain")]
    [InlineData(null)]
    public async Task ToResultAsync_AnyOtherMediaType_IsASuccess(string? contentType)
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.OK, Problem, contentType);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    // A task with a title and a status is not a problem: only the media type decides, never the members of the body.
    [Fact]
    public async Task ToResultFromJsonAsync_JsonBodyWithTheMembersOfAProblem_ReadsTheValue()
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.OK, """{"id":7,"customer":"Ann","title":"Buy milk","status":409}""");

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(new Order(7, "Ann"));
    }

    #endregion

    #region the status of the body

    [Theory]
    [InlineData(400)]
    [InlineData(404)]
    [InlineData(409)]
    [InlineData(422)]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(599)]
    public async Task ToResultAsync_ErrorStatusInTheBody_HasTheCategoryOfThatStatus(int status)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, $$"""{"status":{{status}}}""");

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(MapleResultHttpClientOptions.GetDefaultCategory((HttpStatusCode)status));
    }

    [Fact]
    public async Task ToResultAsync_ErrorStatusInTheBody_IsPassedToMapStatus()
    {
        // Arrange
        var received = new List<HttpStatusCode>();
        var options = new MapleResultHttpClientOptions
        {
            MapStatus = statusCode =>
            {
                received.Add(statusCode);

                return ErrorCategory.Validation;
            }
        };

        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, Problem);

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Validation);
        received.ShouldBe([HttpStatusCode.Conflict]);
    }

    [Fact]
    public async Task ToResultAsync_ErrorStatusInTheBodyAndNoTitle_HasThePhraseOfThatStatus()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, """{"status":409,"detail":"Item 7 is not in stock."}""");

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Title.ShouldBe("Conflict");
        result.Error.Detail.ShouldBe("Item 7 is not in stock.");
    }

    // The status of the body is not an error code (or not a status code at all): nothing to map, as for an error of a success status.
    [Theory]
    [InlineData("""{"detail":"Item 7 is not in stock."}""")]
    [InlineData("""{"status":100}""")]
    [InlineData("""{"status":200}""")]
    [InlineData("""{"status":302}""")]
    [InlineData("""{"status":399}""")]
    [InlineData("""{"status":99}""")]
    [InlineData("""{"status":600}""")]
    [InlineData("""{"status":-409}""")]
    [InlineData("""{"status":409.5}""")]
    [InlineData("""{"status":4.09e2}""")]
    [InlineData("""{"status":"409"}""")]
    [InlineData("""{"status":null}""")]
    [InlineData("""{"status":true}""")]
    [InlineData("""{"status":{"code":409}}""")]
    [InlineData("""{"status":4294967705}""")]
    public async Task ToResultAsync_NoErrorStatusInTheBody_IsAFailureWithAFixedTitle(string body)
    {
        // Arrange
        var mapStatusCalls = 0;
        var options = new MapleResultHttpClientOptions
        {
            MapStatus = _ =>
            {
                mapStatusCalls++;

                return null;
            }
        };

        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, body);

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
        result.Error.Title.ShouldBe(FixedTitle);
        mapStatusCalls.ShouldBe(0);
    }

    // As for every member: when it is repeated, the last one is read.
    [Fact]
    public async Task ToResultAsync_RepeatedStatusInTheBody_ReadsTheLastOne()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, """{"status":503,"status":409}""");

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
        result.Error.TryGetMetadata<int>(HttpErrorMetadataKeys.ProblemStatusCode, out var problemStatusCode).ShouldBeTrue();
        problemStatusCode.ShouldBe(409);
    }

    #endregion

    #region the metadata

    [Fact]
    public async Task ToResultAsync_ErrorStatusInTheBody_StoresBothStatusCodes()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, Problem);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<int>(HttpMetadataKeys.HttpStatusCode, out var httpStatusCode).ShouldBeTrue();
        httpStatusCode.ShouldBe(200);
        result.Error.TryGetMetadata<int>(HttpErrorMetadataKeys.ProblemStatusCode, out var problemStatusCode).ShouldBeTrue();
        problemStatusCode.ShouldBe(409);
    }

    // Any status code is stored, so that a body that contradicts the status line shows; only an error code maps to a category.
    [Theory]
    [InlineData(100)]
    [InlineData(200)]
    [InlineData(302)]
    [InlineData(399)]
    [InlineData(599)]
    public async Task ToResultAsync_StatusCodeInTheBody_IsStored(int status)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, $$"""{"status":{{status}}}""");

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<int>(HttpErrorMetadataKeys.ProblemStatusCode, out var problemStatusCode).ShouldBeTrue();
        problemStatusCode.ShouldBe(status);
    }

    [Theory]
    [InlineData("""{"detail":"Item 7 is not in stock."}""")]
    [InlineData("""{"status":99}""")]
    [InlineData("""{"status":600}""")]
    [InlineData("""{"status":409.5}""")]
    [InlineData("""{"status":"409"}""")]
    [InlineData("""{"status":null}""")]
    public async Task ToResultAsync_NoStatusCodeInTheBody_StoresNone(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, body);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ProblemStatusCode);
        result.Error.TryGetMetadata<int>(HttpMetadataKeys.HttpStatusCode, out var httpStatusCode).ShouldBeTrue();
        httpStatusCode.ShouldBe(200);
    }

    // The entry describes the response, so it replaces one that ConfigureError or a function of the caller adds.
    [Fact]
    public async Task ToResultAsync_MapErrorAddsTheKey_StoresTheStatusOfTheBody()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, Problem);

        // Act
        var result = await response.ToResultAsync<ApiError>((_, _, builder) => builder.WithMetadata(HttpErrorMetadataKeys.ProblemStatusCode, 500), cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<int>(HttpErrorMetadataKeys.ProblemStatusCode, out var problemStatusCode).ShouldBeTrue();
        problemStatusCode.ShouldBe(409);
    }

    // The status line of an error response decides, as before #56: the status of its body is neither used nor stored.
    [Fact]
    public async Task ToResultAsync_ErrorResponseWithAnotherStatusInTheBody_StoresNone()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, """{"status":503}""");

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
        result.Error.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ProblemStatusCode);
    }

    #endregion

    #region a body that cannot be used

    // The media type says that it is a problem, so it stays an error, as an error body over the limit does (#54).
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Out of stock")]
    [InlineData("""{"status":409""")]
    [InlineData("""[{"status":409}]""")]
    [InlineData("409")]
    [InlineData("null")]
    public async Task ToResultFromJsonAsync_BodyThatIsNotAProblem_IsAFailureWithAFixedTitle(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, body);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
        result.Error.Title.ShouldBe(FixedTitle);
        result.Error.TypeUri.ShouldBe(ErrorUri.None);
        result.Error.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ProblemStatusCode);
    }

    [Fact]
    public async Task ToResultAsync_BodyOverTheLimit_IsAFailureWithAFixedTitle()
    {
        // Arrange
        HttpErrorContext? received = null;
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 32, ConfigureError = (context, _) => received = context };
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, Problem);

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
        result.Error.Title.ShouldBe(FixedTitle);
        result.Error.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ProblemStatusCode);
        received.ShouldNotBeNull();
        received.IsContentTruncated.ShouldBeTrue();
        received.ProblemStatusCode.ShouldBeNull();
    }

    [Fact]
    public async Task ToResultAsync_BodyThatCannotBeRead_ReturnsUnreadableContent()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new HttpIOException(HttpRequestError.ResponseEnded, "The response ended prematurely."), "application/problem+json");
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        result.Error.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ProblemStatusCode);
    }

    #endregion

    #region the retry hint

    [Fact]
    public async Task ToResultAsync_RetryStatusInTheBody_ReadsTheRetryAfterHeader()
    {
        // Arrange
        using var response = CreateResponseWithRetryAfter("""{"status":503}""");

        // Act
        var result = await response.ToResultAsync(CreateOptionsWithTime(), CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
    }

    [Fact]
    public async Task ToResultAsync_RetryStatusInTheBody_ReadsTheRetryAfterMsHeader()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, """{"status":503}""");
        response.Headers.TryAddWithoutValidation("retry-after-ms", "1500");

        // Act
        var result = await response.ToResultAsync(CreateOptionsWithTime(), CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(1.5m);
    }

    [Fact]
    public async Task ToResultAsync_RetryStatusInTheBody_CorrectsTheRetryAfterDateWithTheDateOfTheServer()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, """{"status":503}""");
        response.Headers.TryAddWithoutValidation("Retry-After", "Wed, 21 Oct 2026 08:28:00 GMT");
        response.Headers.TryAddWithoutValidation("Date", "Wed, 21 Oct 2026 08:26:00 GMT");

        // Act
        var result = await response.ToResultAsync(CreateOptionsWithTime(), CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldBe("2026-10-21T07:28:00+00:00");
    }

    [Theory]
    [InlineData("""{"status":409}""")]
    [InlineData("""{"status":200}""")]
    [InlineData("""{"detail":"Try later."}""")]
    public async Task ToResultAsync_NoRetryStatusInTheBody_IgnoresTheRetryAfterMsHeader(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, body);
        response.Headers.TryAddWithoutValidation("retry-after-ms", "1500");

        // Act
        var result = await response.ToResultAsync(CreateOptionsWithTime(), CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterSeconds);
        result.Error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterDate);
    }

    [Theory]
    [InlineData("""{"status":409}""")]
    [InlineData("""{"status":200}""")]
    [InlineData("""{"detail":"Try later."}""")]
    public async Task ToResultAsync_NoRetryStatusInTheBody_IgnoresTheRetryAfterHeader(string body)
    {
        // Arrange
        using var response = CreateResponseWithRetryAfter(body);

        // Act
        var result = await response.ToResultAsync(CreateOptionsWithTime(), CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterSeconds);
        result.Error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterDate);
    }

    [Fact]
    public async Task ToResultAsync_RetryStatusInTheBody_ReadsTheRetryHintOfTheBody()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, """{"status":503,"retryable":true,"retryAfterSeconds":30}""");

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<bool>(ResilienceMetadataKeys.Retryable, out var retryable).ShouldBeTrue();
        retryable.ShouldBeTrue();
        result.Error.TryGetMetadata<int>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(30);
    }

    [Theory]
    [InlineData("""{"status":409,"retryable":true,"retryAfterSeconds":30}""")]
    [InlineData("""{"retryable":true,"retryAfterSeconds":30}""")]
    public async Task ToResultAsync_NoRetryStatusInTheBody_IgnoresTheRetryHintOfTheBody(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, body);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.Retryable);
        result.Error.Metadata.Keys.ShouldNotContain(ResilienceMetadataKeys.RetryAfterSeconds);
    }

    // The status codes are those of the options: 409 is not one by default.
    [Fact]
    public async Task ToResultAsync_StatusInTheBodyAddedToRetryAfterStatusCodes_ReadsTheRetryAfterHeader()
    {
        // Arrange
        var options = CreateOptionsWithTime();
        options.RetryAfterStatusCodes.Add(HttpStatusCode.Conflict);
        using var response = CreateResponseWithRetryAfter(Problem);

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
    }

    #endregion

    #region the context and the functions of the caller

    [Fact]
    public async Task ToResultAsync_ConfigureError_ReceivesBothStatusCodesAndTheDefaultsOfTheBody()
    {
        // Arrange
        HttpErrorContext? received = null;
        var options = new MapleResultHttpClientOptions { ConfigureError = (context, _) => received = context };
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, Problem);

        // Act
        _ = await response.ToResultAsync(options, CancellationToken);

        // Assert
        received.ShouldNotBeNull();
        received.StatusCode.ShouldBe(HttpStatusCode.OK);
        received.Response.IsSuccessStatusCode.ShouldBeTrue();
        received.ProblemStatusCode.ShouldBe(HttpStatusCode.Conflict);
        received.DefaultCategory.ShouldBe(ErrorCategory.Conflict);
        received.DefaultTitle.ShouldBe("Conflict");
        received.Content.ShouldBe(Problem);
        received.IsContentTruncated.ShouldBeFalse();
    }

    [Fact]
    public async Task ToResultAsync_NoStatusInTheBody_ContextHasTheDefaultsOfAFailure()
    {
        // Arrange
        HttpErrorContext? received = null;
        var options = new MapleResultHttpClientOptions { ConfigureError = (context, _) => received = context };
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, """{"status":200}""");

        // Act
        _ = await response.ToResultAsync(options, CancellationToken);

        // Assert
        received.ShouldNotBeNull();
        received.ProblemStatusCode.ShouldBe(HttpStatusCode.OK);
        received.DefaultCategory.ShouldBe(ErrorCategory.Failure);
        received.DefaultTitle.ShouldBe(FixedTitle);
    }

    [Fact]
    public async Task ToResultAsync_ErrorResponse_ContextHasNoProblemStatusCode()
    {
        // Arrange
        HttpErrorContext? received = null;
        var options = new MapleResultHttpClientOptions { ConfigureError = (context, _) => received = context };
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, Problem);

        // Act
        _ = await response.ToResultAsync(options, CancellationToken);

        // Assert
        received.ShouldNotBeNull();
        received.ProblemStatusCode.ShouldBeNull();
    }

    [Fact]
    public async Task ToResultFromJsonAsync_MapErrorWithABuilder_RunsWithTheBodyAndTheCategoryOfItsStatus()
    {
        // Arrange
        ApiError? receivedBody = null;
        HttpErrorContext? receivedContext = null;
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, """{"status":409,"code":"out-of-stock","message":"Item 7 is not in stock."}""");

        // Act
        var result = await response.ToResultFromJsonAsync<Order, ApiError>(
            (body, context, builder) =>
            {
                receivedBody = body;
                receivedContext = context;
                builder.WithDetail(body?.Message);
            },
            cancellationToken: CancellationToken);

        // Assert
        receivedBody.ShouldBe(new ApiError("out-of-stock", "Item 7 is not in stock."));
        receivedContext.ShouldNotBeNull();
        receivedContext.StatusCode.ShouldBe(HttpStatusCode.OK);
        receivedContext.ProblemStatusCode.ShouldBe(HttpStatusCode.Conflict);
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
        result.Error.Title.ShouldBe("Conflict");
        result.Error.Detail.ShouldBe("Item 7 is not in stock.");
    }

    [Fact]
    public async Task ToResultAsync_MapErrorWithAFunction_ReturnsTheErrorOfTheFunction()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, """{"status":409,"code":"out-of-stock"}""");

        // Act
        var result = await response.ToResultAsync<ApiError>((body, context) => Error.Conflict(ErrorUri.None, body?.Code ?? context.DefaultTitle), cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
        result.Error.Title.ShouldBe("out-of-stock");
        result.Error.TryGetMetadata<int>(HttpErrorMetadataKeys.ProblemStatusCode, out var problemStatusCode).ShouldBeTrue();
        problemStatusCode.ShouldBe(409);
    }

    [Fact]
    public async Task ToResultFromJsonAsync_TaskOfARequest_ReturnsTheErrorOfTheBody()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, Problem);
        var responseTask = Task.FromResult(response);

        // Act
        var result = await responseTask.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
        result.Error.Title.ShouldBe("Out of stock");
    }

    #endregion

    #region helper methods

    private static MapleResultHttpClientOptions CreateOptionsWithTime()
    {
        return new MapleResultHttpClientOptions { TimeProvider = new FakeTimeProvider(ReceivedAt) };
    }

    private static HttpResponseMessage CreateResponseWithRetryAfter(string body)
    {
        var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, body);
        response.Headers.TryAddWithoutValidation("Retry-After", "120");

        return response;
    }

    #endregion
}
