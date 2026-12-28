// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.ErrorExtensions;
using Maple.Results.Extensions.HttpClient.Options;
using Maple.Results.Extensions.HttpClient.Tests.Aot.TestingInfrastructure;
using Maple.Results.Extensions.Resilience.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
using System.Net;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Aot;

/// <summary>
/// The uses of the public API that must work in a Native AOT application: every overload of <c>ToResultAsync</c> and <c>ToResultFromJsonAsync</c>, the problem details
/// reader, the options (also those of a client of IHttpClientFactory), the retry hint of Retry-After and of the resets of rate limits, and the errors of this package. The
/// rules themselves are tested by the unit tests.
/// </summary>
internal static class Scenarios
{
    #region consts

    private const string JsonMediaType = "application/json";

    private const string ProblemJsonMediaType = "application/problem+json";

    #endregion

    internal static IReadOnlyList<Scenario> GetAll()
    {
        return
        [
            new Scenario("Reads reflection-free: reflection-based System.Text.Json is off", CheckReflectionIsOffAsync),
            new Scenario("Reads a success body as T with a source-generated context", ReadSuccessValueAsync),
            new Scenario("Reads a success without a value", ReadSuccessAsync),
            new Scenario("Reads a 204 and the JSON value null as an absent value with ToResultFromJsonOrDefaultAsync", ReadAbsentValueAsync),
            new Scenario("Reads a number as a value type", ReadValueTypeAsync),
            new Scenario("Reads a JSON string sent as text/plain as a string", ReadJsonStringAsTextAsync),
            new Scenario("Reads problem details with the default options", ReadProblemDetailsAsync),
            new Scenario("Reads members of problem details as extension items and as metadata of a type", ReadProblemDetailsWithTypesAsync),
            new Scenario("Reads the errors of ASP.NET Core with a naming policy", ReadValidationProblemDetailsAsync),
            new Scenario("Maps an error body with a function that returns the error", MapErrorBodyToErrorAsync),
            new Scenario("Maps an error body with a function that changes the builder", MapErrorBodyWithBuilderAsync),
            new Scenario("Reads the options stored on the request", ReadRequestOptionsAsync),
            new Scenario("Reads the options of a client of IHttpClientFactory (AddMapleResult)", ReadClientOptionsAsync),
            new Scenario("Stores a Retry-After delay as the retry hint (a RetryAfter item)", ReadRetryAfterDelayAsync),
            new Scenario("Stores a Retry-After date as the retry hint (a RetryAfter item)", ReadRetryAfterDateAsync),
            new Scenario("Corrects a Retry-After date with the Date of the response, on the clock of this machine", ReadRetryAfterDateWithDateAsync),
            new Scenario("Stores a retry-after-ms delay, with its fraction of a second, as the retry hint", ReadRetryAfterMsAsync),
            new Scenario("Stores a reset of a rate limit in Unix time, when its limit is used up, as the retry hint (GitHub)", ReadRateLimitResetUnixTimeAsync),
            new Scenario("Stores a reset of a rate limit in RFC 3339 as the retry hint (Anthropic)", ReadRateLimitResetDateAsync),
            new Scenario("Stores a reset of a rate limit in the duration format of Go as the retry hint (OpenAI)", ReadRateLimitResetGoDurationAsync),
            new Scenario("Stores a header that the options name in the metadata of the error", ReadHeaderMetadataAsync),
            new Scenario("Returns InvalidSuccessContent for a body that is not a T", ReadInvalidSuccessValueAsync),
            new Scenario("Returns UnreadableContent when the content cannot be read", ReadUnreadableContentAsync),
            new Scenario("Returns the error of the status code for an error body over MaxErrorContentSize", ReadTruncatedErrorBodyAsync),
            new Scenario("Maps problem details of a success to an error by default", ReadSuccessProblemDetailsAsync),
            new Scenario("Maps a response through the task of a request", ReadTaskResponseAsync),
            new Scenario("Returns RequestFailed with the options of a client of AddMapleResult", ReadRequestFailedAsync),
            new Scenario("Returns RequestTimedOut for the timeout of a client", ReadRequestTimedOutAsync),
            new Scenario("Throws NotSupportedException for a T without metadata", ReadValueWithoutMetadataAsync),
            new Scenario("Throws InvalidOperationException for JSON options without a resolver", ReadWithoutResolverAsync)
        ];
    }

    #region scenarios

    private static Task CheckReflectionIsOffAsync()
    {
        Expect.True(!JsonSerializer.IsReflectionEnabledByDefault);
        return Task.CompletedTask;
    }

    private static async Task MapErrorBodyToErrorAsync()
    {
        // Arrange
        const string Body = """{ "code": "order.locked", "message": "The order is locked." }""";
        using var response = ResponseFactory.Create(HttpStatusCode.Conflict, Body, JsonMediaType);

        // Act
        var result = await response.ToResultFromJsonAsync<Order, ApiError>(
            (body, context) => ErrorBuilder
                .Conflict(ErrorUri.Tag("tag:example.com,2026:" + body?.Code), body?.Message ?? context.DefaultTitle)
                .Build(),
            CreateOptions());

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.Equal(ErrorCategory.Conflict, error.Category);
        Expect.Equal(ErrorUri.Tag("tag:example.com,2026:order.locked"), error.TypeUri);
        Expect.Equal("The order is locked.", error.Title);
        Expect.True(error.TryGetHttpStatusCode(out var statusCode));
        Expect.Equal(HttpStatusCode.Conflict, statusCode);
    }

    private static async Task MapErrorBodyWithBuilderAsync()
    {
        // Arrange
        const string Body = """{ "code": "order.locked", "message": "The order is locked." }""";
        using var response = ResponseFactory.Create(HttpStatusCode.Conflict, Body, JsonMediaType);

        // Act
        var result = await response.ToResultAsync<ApiError>(
            (body, _, builder) => builder.WithDetail(body?.Message),
            CreateOptions());

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.Equal(ErrorCategory.Conflict, error.Category);
        Expect.Equal("Conflict", error.Title);
        Expect.Equal("The order is locked.", error.Detail);
    }

    private static async Task ReadAbsentValueAsync()
    {
        // Arrange
        using var noContentResponse = ResponseFactory.Create(HttpStatusCode.NoContent);
        using var nullResponse = ResponseFactory.Create(HttpStatusCode.OK, "null", JsonMediaType);

        // Act
        var noContentResult = await noContentResponse.ToResultFromJsonOrDefaultAsync<Order>(CreateOptions());
        var nullResult = await nullResponse.ToResultFromJsonOrDefaultAsync<Order>(CreateOptions());

        // Assert
        Expect.True(noContentResult.TryGetValue(out var noContentOrder));
        Expect.True(noContentOrder is null);
        Expect.True(nullResult.TryGetValue(out var nullOrder));
        Expect.True(nullOrder is null);
    }

    private static async Task ReadClientOptionsAsync()
    {
        // Arrange
        const string ClientName = "orders";

        var services = new ServiceCollection();
        services
            .AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(HttpStatusCode.NotFound))
            .AddMapleResult(options => options.MapStatus = MapNotFoundToFailure);

        await using var serviceProvider = services.BuildServiceProvider();
        var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
        using var httpClient = httpClientFactory.CreateClient(ClientName);
        using var response = await httpClient.GetAsync(ResponseFactory.RequestUri);

        // Act
        var result = await response.ToResultAsync();

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.Equal(ErrorCategory.Failure, error.Category);
    }

    private static async Task ReadRetryAfterDateAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.ServiceUnavailable);
        response.Headers.TryAddWithoutValidation("Retry-After", "Wed, 21 Oct 2026 07:28:00 GMT");

        // Act
        var result = await response.ToResultAsync();

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.True(error.TryGet<RetryAfter>(out var retryAfter));
        Expect.Equal(RetryAfterKind.Date, retryAfter.Kind);
        Expect.Equal(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero), retryAfter.RetryAt);
    }

    private static async Task ReadRetryAfterDateWithDateAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.ServiceUnavailable);
        response.Headers.TryAddWithoutValidation("Retry-After", "Wed, 21 Oct 2026 08:28:00 GMT");
        response.Headers.TryAddWithoutValidation("Date", "Wed, 21 Oct 2026 08:26:00 GMT");
        var before = DateTimeOffset.UtcNow;

        // Act
        var result = await response.ToResultAsync();

        // Assert
        var after = DateTimeOffset.UtcNow;
        Expect.True(result.TryGetError(out var error));
        Expect.True(error.TryGet<RetryAfter>(out var retryAfter));
        Expect.Equal(RetryAfterKind.Date, retryAfter.Kind);
        Expect.True(retryAfter.RetryAt >= before.AddMinutes(2));
        Expect.True(retryAfter.RetryAt <= after.AddMinutes(2));
    }

    private static async Task ReadRetryAfterDelayAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.TooManyRequests);
        response.Headers.TryAddWithoutValidation("Retry-After", "120");
        var before = DateTimeOffset.UtcNow;

        // Act
        var result = await response.ToResultAsync();

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.True(error.TryGet<RetryAfter>(out var retryAfter));
        Expect.Equal(TimeSpan.FromSeconds(120), retryAfter.Delay);
        Expect.True(retryAfter.RetryAt >= before.AddSeconds(120));
    }

    private static async Task ReadRetryAfterMsAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.TooManyRequests);
        response.Headers.TryAddWithoutValidation("retry-after-ms", "1500.5");
        var before = DateTimeOffset.UtcNow;

        // Act
        var result = await response.ToResultAsync();

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.True(error.TryGet<RetryAfter>(out var retryAfter));
        Expect.Equal(TimeSpan.FromMilliseconds(1500.5), retryAfter.Delay);
        Expect.True(retryAfter.RetryAt >= before.AddMilliseconds(1500.5));
    }

    private static async Task ReadRateLimitResetDateAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.TooManyRequests);
        response.Headers.TryAddWithoutValidation("anthropic-ratelimit-requests-remaining", "0");
        response.Headers.TryAddWithoutValidation("anthropic-ratelimit-requests-reset", "2026-10-21T09:28:00+02:00");
        var options = new MapleResultHttpClientOptions
        {
            RateLimitResets = { { "anthropic-ratelimit-requests-reset", RateLimitResetFormat.Date, "anthropic-ratelimit-requests-remaining" } }
        };

        // Act
        var result = await response.ToResultAsync(options);

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.True(error.TryGet<RetryAfter>(out var retryAfter));
        Expect.Equal(RetryAfterKind.Date, retryAfter.Kind);
        Expect.Equal(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero), retryAfter.RetryAt);
    }

    private static async Task ReadRateLimitResetGoDurationAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.TooManyRequests);
        response.Headers.TryAddWithoutValidation("x-ratelimit-remaining-tokens", "0");
        response.Headers.TryAddWithoutValidation("x-ratelimit-reset-tokens", "1m30.5s");
        var options = new MapleResultHttpClientOptions
        {
            RateLimitResets = { { "x-ratelimit-reset-tokens", RateLimitResetFormat.GoDuration, "x-ratelimit-remaining-tokens" } }
        };

        // Act
        var result = await response.ToResultAsync(options);

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.True(error.TryGet<RetryAfter>(out var retryAfter));
        Expect.Equal(TimeSpan.FromSeconds(90.5), retryAfter.Delay);
    }

    private static async Task ReadRateLimitResetUnixTimeAsync()
    {
        // Arrange
        var resetAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 120;
        using var response = ResponseFactory.Create(HttpStatusCode.Forbidden);
        response.Headers.TryAddWithoutValidation("x-ratelimit-remaining", "0");
        response.Headers.TryAddWithoutValidation("x-ratelimit-reset", resetAt.ToString(CultureInfo.InvariantCulture));
        var options = new MapleResultHttpClientOptions
        {
            RateLimitResetStatusCodes = { HttpStatusCode.Forbidden },
            RateLimitResets = { { "x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining" } }
        };

        // Act
        var result = await response.ToResultAsync(options);

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.True(error.IsRetryable());
        Expect.True(error.TryGet<RetryAfter>(out var retryAfter));
        Expect.Equal(RetryAfterKind.Date, retryAfter.Kind);
        Expect.Equal(DateTimeOffset.FromUnixTimeSeconds(resetAt), retryAfter.RetryAt);
    }

    private static async Task ReadHeaderMetadataAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.InternalServerError);
        response.Headers.TryAddWithoutValidation("Request-Id", " 8f4a2c1e\t ");
        var options = new MapleResultHttpClientOptions { MetadataFromHeaders = { { "requestId", "X-Request-ID", "Request-Id" } } };

        // Act
        var result = await response.ToResultAsync(options);

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.True(error.TryGetMetadata<string>("requestId", out var requestId));
        Expect.Equal("8f4a2c1e", requestId);
    }

    private static async Task ReadInvalidSuccessValueAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.OK, "[1, 2, 3]", JsonMediaType);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(CreateOptions());

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.Equal(HttpClientErrors.InvalidSuccessContent.Uri, error.TypeUri);
        Expect.Equal(ErrorCategory.Critical, error.Category);
        Expect.Equal("The content is not valid JSON for the expected type (line 1, byte 2).", error.Detail);
    }

    private static async Task ReadProblemDetailsAsync()
    {
        // Arrange
        const string Body = """
            {
              "type": "https://api.example.com/problems/order-not-found",
              "title": "The order was not found.",
              "status": 404,
              "detail": "No order has the number 42.",
              "instance": "/orders/42",
              "errors": [
                {
                  "pointer": "/orderId",
                  "detail": "No order has this number.",
                  "detailTemplated": { "templateId": "order.notFound", "params": { "orderId": 42 } }
                }
              ],
              "detailTemplated": { "templateId": "order.notFound.detail", "params": { "orderId": 42, "retryAfter": 1.5 } },
              "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01",
              "retryable": false,
              "accounts": [ "/account/12345", "/account/67890" ],
              "limits": { "daily": 10 },
              "debugToken": "abc"
            }
            """;

        using var response = ResponseFactory.Create(HttpStatusCode.NotFound, Body, ProblemJsonMediaType);

        // A name and a function of the options; debugToken is named by neither, and retryable is read only on the status codes of the
        // retry hint, which 404 is not.
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add("accounts");
        options.MetadataFromBody.Add(name => name == "limits");

        var expected = ErrorBuilder
            .NotFound(ErrorUri.Locator("https://api.example.com/problems/order-not-found"), "The order was not found.")
            .WithDetail("No order has the number 42.")
            .WithInstanceUri(ErrorUri.Relative("/orders/42"))
            .AddErrorDetail(new ErrorDetail("/orderId", "No order has this number.", new TemplatedMessage("order.notFound", ("orderId", 42))))
            .WithDetailTemplated(new TemplatedMessage("order.notFound.detail", ("orderId", 42), ("retryAfter", 1.5m)))
            .SetRawMember("traceId", "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01")
            .Set(new HttpResponseStatus(HttpStatusCode.NotFound, null))
            .Build();

        // Act
        var result = await response.ToResultAsync(options);

        // Assert
        Expect.True(result.TryGetError(out var error));

        // The array and the object are compared on their own: the metadata compares its values by reference.
        Expect.Equal(expected, error.WithoutMetadata("accounts").WithoutMetadata("limits"));
        Expect.True(error.TryGetMetadata<IReadOnlyList<object?>>("accounts", out var accounts));
        Expect.True(accounts is ["/account/12345", "/account/67890"]);
        Expect.True(error.TryGetMetadata<IReadOnlyDictionary<string, object?>>("limits", out var limits));
        Expect.Equal(10L, limits["daily"]);
        Expect.True(error.TryGetHttpStatusCode(out var statusCode));
        Expect.Equal(HttpStatusCode.NotFound, statusCode);
    }

    private static async Task ReadProblemDetailsWithTypesAsync()
    {
        // Arrange
        const string Body = """{ "quota": { "limit": 100, "remaining": 0 }, "order": { "id": 42, "name": "Book", "total": 12.50 } }""";
        using var response = ResponseFactory.Create(HttpStatusCode.NotFound, Body, ProblemJsonMediaType);
        var options = CreateOptions();
        options.ExtensionsFromBody.Add<Quota>();
        options.MetadataFromBody.Add<Order>("order");

        // Act
        var result = await response.ToResultAsync(options);

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.True(error.TryGet<Quota>(out var quota));
        Expect.Equal(new Quota(100, 0), quota);
        Expect.True(error.TryGetMetadata<Order>("order", out var order));
        Expect.Equal(new Order(42, "Book", 12.50m), order);
    }

    private static async Task ReadRequestFailedAsync()
    {
        // Arrange
        const string ClientName = "orders";
        const string Message = "Connection refused (orders.internal:443)";

        var services = new ServiceCollection();
        services
            .AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new FailingHandler(HttpRequestError.ConnectionError, Message))
            .AddMapleResult(options => options.IncludeExceptionMessage = true);

        await using var serviceProvider = services.BuildServiceProvider();
        var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
        using var httpClient = httpClientFactory.CreateClient(ClientName);

        // Act
        var result = await httpClient.GetAsync(ResponseFactory.RequestUri).ToResultAsync();

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.Equal(HttpClientErrors.RequestFailed.Uri, error.TypeUri);
        Expect.Equal(ErrorCategory.Unavailable, error.Category);
        Expect.True(error.TryGet<HttpRequestFailure>(out var requestFailure));
        Expect.Equal(HttpRequestError.ConnectionError, requestFailure.RequestError);
        Expect.True(error.TryGet<ExceptionInfo>(out var exceptionInfo));
        Expect.Equal(Message, exceptionInfo.Message);
    }

    private static async Task ReadRequestTimedOutAsync()
    {
        // Arrange
        using var httpClient = new System.Net.Http.HttpClient(new HangingHandler()) { Timeout = TimeSpan.FromMilliseconds(50) };

        // Act
        var result = await httpClient.GetAsync(ResponseFactory.RequestUri).ToResultFromJsonAsync<Order>(CreateOptions());

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.Equal(HttpClientErrors.RequestTimedOut.Uri, error.TypeUri);
        Expect.Equal(ErrorCategory.Timeout, error.Category);
    }

    private static async Task ReadRequestOptionsAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.NotFound);

        var options = new MapleResultHttpClientOptions
        {
            MapStatus = MapNotFoundToFailure,
            ConfigureError = (_, builder) => builder.WithMetadata("client", "aot")
        };

        response.RequestMessage!.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, options);

        // Act
        var result = await response.ToResultAsync();

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.Equal(ErrorCategory.Failure, error.Category);
        Expect.True(error.TryGetMetadata<string>("client", out var client));
        Expect.Equal("aot", client);
    }

    private static async Task ReadSuccessAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.NoContent);

        // Act
        var result = await response.ToResultAsync(CreateOptions());

        // Assert
        Expect.True(result.IsSuccess);
    }

    private static async Task ReadSuccessProblemDetailsAsync()
    {
        // Arrange
        const string Body = """{"type":"https://api.example.com/problems/out-of-stock","title":"Out of stock.","status":409}""";
        using var response = ResponseFactory.Create(HttpStatusCode.OK, Body, ProblemJsonMediaType);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(CreateOptions());

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.Equal(ErrorCategory.Conflict, error.Category);
        Expect.Equal("Out of stock.", error.Title);
        Expect.True(error.TryGetHttpStatusCode(out var statusCode));
        Expect.Equal(HttpStatusCode.OK, statusCode);
        Expect.True(error.TryGet<HttpResponseStatus>(out var responseStatus));
        Expect.Equal(HttpStatusCode.Conflict, responseStatus.ProblemStatusCode);
    }

    private static async Task ReadSuccessValueAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.OK, """{ "id": 42, "name": "Book", "total": 12.50 }""", JsonMediaType);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(CreateOptions());

        // Assert
        Expect.True(result.TryGetValue(out var order));
        Expect.Equal(new Order(42, "Book", 12.50m), order);
    }

    private static async Task ReadTaskResponseAsync()
    {
        // Arrange
        var responseTask = Task.FromResult(ResponseFactory.Create(HttpStatusCode.OK, """{ "id": 42, "name": "Book", "total": 12.50 }""", JsonMediaType));

        // Act
        var result = await responseTask.ToResultFromJsonAsync<Order>(CreateOptions());

        // Assert
        Expect.True(result.TryGetValue(out var order));
        Expect.Equal(new Order(42, "Book", 12.50m), order);
    }

    private static async Task ReadValueTypeAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.OK, "42", JsonMediaType);

        // Act
        var result = await response.ToResultFromJsonAsync<int>(CreateOptions());

        // Assert
        Expect.True(result.TryGetValue(out var number));
        Expect.Equal(42, number);
    }

    private static async Task ReadJsonStringAsTextAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.OK, "\"Hello, world!\"", "text/plain");

        // Act
        var result = await response.ToResultFromJsonAsync<string>(CreateOptions());

        // Assert
        Expect.True(result.TryGetValue(out var text));
        Expect.Equal("Hello, world!", text);
    }

    private static async Task ReadTruncatedErrorBodyAsync()
    {
        // Arrange
        const string Body = """{"type":"https://api.example.com/problems/out-of-stock","title":"Out of stock.","status":409}""";
        HttpErrorContext? received = null;
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 32, ConfigureError = (context, _) => received = context };
        using var response = ResponseFactory.Create(HttpStatusCode.Conflict, Body, ProblemJsonMediaType);

        // Act
        var result = await response.ToResultAsync(options);

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.Equal(ErrorUri.None, error.TypeUri);
        Expect.Equal("Conflict", error.Title);
        Expect.True(received is { IsContentTruncated: true });
        Expect.Equal(Body[..32], received.Content);
    }

    private static async Task ReadUnreadableContentAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.InternalServerError, new UnreadableContent());

        // Act
        var result = await response.ToResultAsync();

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.Equal(HttpClientErrors.UnreadableContent.Uri, error.TypeUri);
        Expect.Equal(ErrorCategory.Unavailable, error.Category);
        Expect.True(error.TryGet<HttpRequestFailure>(out var requestFailure));
        Expect.Equal(HttpRequestError.ResponseEnded, requestFailure.RequestError);
    }

    private static async Task ReadValidationProblemDetailsAsync()
    {
        // Arrange
        const string Body = """
            {
              "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
              "title": "One or more validation errors occurred.",
              "status": 400,
              "errors": {
                "Email": [ "The Email field is required." ],
                "Items[0].Quantity": [ "The field Quantity must be between 1 and 100." ]
              }
            }
            """;

        using var response = ResponseFactory.Create(HttpStatusCode.BadRequest, Body, ProblemJsonMediaType);

        var options = new MapleResultHttpClientOptions
        {
            ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        // Act
        var result = await response.ToResultAsync(options);

        // Assert
        Expect.True(result.TryGetError(out var error));
        Expect.Equal(ErrorCategory.Validation, error.Category);
        var errorDetails = error.GetErrorDetails();
        Expect.Equal(2, errorDetails.Count);
        Expect.Equal(new ErrorDetail("/email", "The Email field is required."), errorDetails[0]);
        Expect.Equal(new ErrorDetail("/items/0/quantity", "The field Quantity must be between 1 and 100."), errorDetails[1]);
    }

    private static async Task ReadValueWithoutMetadataAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.OK, """{ "id": 7 }""", JsonMediaType);

        // Act
        var exception = await Expect.ThrowsAsync<NotSupportedException>(() => response.ToResultFromJsonAsync<Invoice>(CreateOptions()));

        // Assert
        Expect.True(exception.Message.Contains(nameof(Invoice), StringComparison.Ordinal));
    }

    private static async Task ReadWithoutResolverAsync()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.OK, """{ "id": 42, "name": "Book", "total": 12.50 }""", JsonMediaType);

        var options = new MapleResultHttpClientOptions
        {
            JsonSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        };

        // Act and assert
        await Expect.ThrowsAsync<InvalidOperationException>(() => response.ToResultFromJsonAsync<Order>(options));
    }

    #endregion

    #region helper methods

    private static MapleResultHttpClientOptions CreateOptions()
    {
        return new MapleResultHttpClientOptions
        {
            JsonSerializerOptions = AppJsonContext.Default.Options
        };
    }

    private static ErrorCategory? MapNotFoundToFailure(HttpStatusCode statusCode)
    {
        return statusCode == HttpStatusCode.NotFound
            ? ErrorCategory.Failure
            : null;
    }

    #endregion
}
