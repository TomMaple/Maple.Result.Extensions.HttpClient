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
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.TestData;
using Maple.Results.Extensions.Resilience.Abstractions;
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageTaskExtensionsTests;

/// <summary>
/// The task of a request fails with an HttpRequestException (e.g., no connection): the result is the error RequestFailed, or the error
/// of a status code when the exception has one of a response.
/// </summary>
public sealed class HttpResponseMessageTaskExtensionsRequestFailedUnitTests
{
    #region consts

    private const string Message = "Connection refused (orders.internal:443)";
    private const string StatusMessage = "Response status code does not indicate success: 404 (Not Found).";

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region the error

    public static TheoryData<HttpRequestError, string> Details
        => new()
        {
            { HttpRequestError.NameResolutionError, "The name of the host could not be resolved." },
            { HttpRequestError.ConnectionError, "A connection to the server could not be established." },
            { HttpRequestError.SecureConnectionError, "A secure connection to the server could not be established." },
            { HttpRequestError.ProxyTunnelError, "A tunnel through the proxy could not be established." },
            { HttpRequestError.ResponseEnded, "The response ended before it was complete." },
            { HttpRequestError.InvalidResponse, "The response is not valid HTTP." },
            { HttpRequestError.HttpProtocolError, "An HTTP/2 or HTTP/3 protocol error occurred." },
            { HttpRequestError.UserAuthenticationError, "The authentication failed." },
            { HttpRequestError.ConfigurationLimitExceeded, "The response exceeded a limit that is configured for the client." },
            { HttpRequestError.VersionNegotiationError, "The requested version of HTTP could not be negotiated." },
            { HttpRequestError.ExtendedConnectNotSupported, "The server does not support the extended CONNECT method." },
        };

    [Theory]
    [MemberData(nameof(Details))]
    public async Task ToResultAsync_HttpRequestException_ReturnsRequestFailed(HttpRequestError requestError, string detail)
    {
        // Arrange
        var responseTask = FailWith(new HttpRequestException(requestError, Message));

        // Act
        var result = await responseTask.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        result.Error.TypeUri.ShouldBe(HttpClientErrors.RequestFailed.Uri);
        result.Error.Title.ShouldBe(HttpClientErrors.RequestFailed.Title);
        result.Error.Detail.ShouldBe(detail);
        result.Error.InstanceUri.ShouldBeNull();
        result.Error.GetErrorDetails().ShouldBeEmpty();
        result.Error.ShouldHaveItem<ExceptionInfo>().TypeName.ShouldBe("System.Net.Http.HttpRequestException");
        result.Error.ShouldHaveItem<HttpRequestFailure>().RequestError.ShouldBe(requestError);
        result.Error.Has<HttpResponseStatus>().ShouldBeFalse();
    }

    [Theory]
    [InlineData(HttpRequestError.Unknown)]
    [InlineData((HttpRequestError)999)]
    public async Task ToResultFromJsonAsync_HttpRequestExceptionWithoutAKnownError_ReturnsRequestFailedWithoutADetail(HttpRequestError requestError)
    {
        // Arrange
        var responseTask = FailWith(new HttpRequestException(requestError, Message));

        // Act
        var result = await responseTask.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.RequestFailed.Uri);
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        result.Error.Detail.ShouldBeNull();
    }

    [Fact]
    public async Task ToResultAsync_HttpRequestExceptionWithUnknown_StoresOnlyTheExceptionType()
    {
        // Arrange
        var responseTask = FailWith(new HttpRequestException(HttpRequestError.Unknown, Message));

        // Act
        var result = await responseTask.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.GetMetadata().ShouldBeEmpty();
    }

    // The message of the exception names the host and the port; the detail does not.
    [Fact]
    public async Task ToResultAsync_MessageWithTheHost_IsNotInTheError()
    {
        // Arrange
        var responseTask = FailWith(new HttpRequestException(HttpRequestError.NameResolutionError, "No such host is known. (orders.internal:443)"));

        // Act
        var result = await responseTask.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Detail.ShouldBe("The name of the host could not be resolved.");
        result.Error.Extensions.ShouldNotBeEmpty();
        result.Error.Extensions.ShouldNotContain(item => (item.Write() ?? "").Contains("orders.internal"));
    }

    // Every overload maps the failure; a mapError function gets no call, as there is no response and no body.
    [Fact]
    public async Task ToResultAsync_EveryOverload_ReturnsRequestFailed()
    {
        // Arrange
        var calls = 0;
        Action<ApiError?, HttpErrorContext, ErrorBuilder> changeError = (_, _, _) => calls++;
        Func<ApiError?, HttpErrorContext, Error> createError = (_, context) =>
        {
            calls++;
            return Error.Failure(ErrorUri.None, context.DefaultTitle);
        };

        Func<Task<HttpResponseMessage>, Task<Error?>>[] overloads =
        [
            async task => (await task.ToResultAsync(cancellationToken: CancellationToken)).Error,
            async task => (await task.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken)).Error,
            async task => (await task.ToResultAsync(changeError, cancellationToken: CancellationToken)).Error,
            async task => (await task.ToResultFromJsonAsync<Order, ApiError>(changeError, cancellationToken: CancellationToken)).Error,
            async task => (await task.ToResultAsync(createError, cancellationToken: CancellationToken)).Error,
            async task => (await task.ToResultFromJsonAsync<Order, ApiError>(createError, cancellationToken: CancellationToken)).Error,
            async task => (await task.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken)).Error,
            async task => (await task.ToResultFromJsonOrDefaultAsync<Order, ApiError>(changeError, cancellationToken: CancellationToken)).Error,
            async task => (await task.ToResultFromJsonOrDefaultAsync<Order, ApiError>(createError, cancellationToken: CancellationToken)).Error,
        ];

        foreach (var toResultAsync in overloads)
        {
            // Act
            var error = await toResultAsync(FailWith(new HttpRequestException(HttpRequestError.ConnectionError, Message)));

            // Assert
            error.ShouldNotBeNull();
            error.TypeUri.ShouldBe(HttpClientErrors.RequestFailed.Uri);
        }

        calls.ShouldBe(0);
    }

    // ConfigureError gets the response in its context; without one it does not run.
    [Fact]
    public async Task ToResultAsync_OptionsWithConfigureError_DoesNotRunIt()
    {
        // Arrange
        var calls = 0;
        var options = new MapleResultHttpClientOptions { ConfigureError = (_, _) => calls++ };
        var responseTask = FailWith(new HttpRequestException(HttpRequestError.ConnectionError, Message));

        // Act
        var result = await responseTask.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        calls.ShouldBe(0);
    }

    #endregion

    #region retryable

    // .NET throws these only for a cause that the same request meets again.
    [Theory]
    [InlineData(HttpRequestError.ConfigurationLimitExceeded)]
    [InlineData(HttpRequestError.VersionNegotiationError)]
    [InlineData(HttpRequestError.ExtendedConnectNotSupported)]
    public async Task ToResultAsync_FailureThatARetryMeetsAgain_IsNotRetryable(HttpRequestError requestError)
    {
        // Arrange
        var responseTask = FailWith(new HttpRequestException(requestError, Message));

        // Act
        var result = await responseTask.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.ShouldHaveItem<Retryable>().IsRetryable.ShouldBeFalse();
        result.Error.IsRetryable().ShouldBeFalse();
    }

    [Theory]
    [InlineData(HttpRequestError.Unknown)]
    [InlineData(HttpRequestError.NameResolutionError)]
    [InlineData(HttpRequestError.ConnectionError)]
    [InlineData(HttpRequestError.SecureConnectionError)]
    [InlineData(HttpRequestError.ProxyTunnelError)]
    [InlineData(HttpRequestError.ResponseEnded)]
    [InlineData(HttpRequestError.InvalidResponse)]
    [InlineData(HttpRequestError.HttpProtocolError)]
    [InlineData(HttpRequestError.UserAuthenticationError)]
    public async Task ToResultAsync_OtherFailure_IsRetryableByItsCategory(HttpRequestError requestError)
    {
        // Arrange
        var responseTask = FailWith(new HttpRequestException(requestError, Message));

        // Act
        var result = await responseTask.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Has<Retryable>().ShouldBeFalse();
        result.Error.IsRetryable().ShouldBeTrue();
    }

    #endregion

    #region a status code

    // EnsureSuccessStatusCode throws this, in a handler or in a wrapper of the client: the server did answer.
    [Theory]
    [InlineData(HttpStatusCode.NotFound, ErrorCategory.NotFound, "Not Found", 404)]
    [InlineData(HttpStatusCode.ServiceUnavailable, ErrorCategory.Unavailable, "Service Unavailable", 503)]
    public async Task ToResultFromJsonAsync_HttpRequestExceptionWithAStatusCode_ReturnsTheErrorOfTheStatusCode(HttpStatusCode statusCode,
        ErrorCategory category, string title, int code)
    {
        // Arrange
        var responseTask = FailWith(new HttpRequestException(HttpRequestError.Unknown, StatusMessage, null, statusCode));

        // Act
        var result = await responseTask.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(category);
        result.Error.TypeUri.ShouldBe(ErrorUri.None);
        result.Error.Title.ShouldBe(title);
        result.Error.Detail.ShouldBeNull();
        result.Error.GetMetadata().ShouldBeEmpty();
        result.Error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe((HttpStatusCode)code);
        result.Error.ShouldHaveItem<ExceptionInfo>().TypeName.ShouldBe("System.Net.Http.HttpRequestException");
    }

    [Fact]
    public async Task ToResultAsync_HttpRequestExceptionWithAStatusCodeAndMapStatus_HasTheCategoryOfMapStatus()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { MapStatus = _ => ErrorCategory.Failure };
        var responseTask = FailWith(new HttpRequestException(HttpRequestError.Unknown, StatusMessage, null, HttpStatusCode.NotFound));

        // Act
        var result = await responseTask.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
    }

    [Fact]
    public async Task ToResultAsync_HttpRequestExceptionWithAStatusCodeAndMapError_DoesNotCallTheFunction()
    {
        // Arrange
        var calls = 0;
        var responseTask = FailWith(new HttpRequestException(HttpRequestError.Unknown, StatusMessage, null, HttpStatusCode.NotFound));

        // Act
        var result = await responseTask.ToResultAsync<ApiError>((_, _, _) => calls++, cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.NotFound);
        calls.ShouldBe(0);
    }

    // A status code next to another error is the one of a proxy or of an authentication, not of a response.
    [Theory]
    [InlineData(HttpRequestError.ProxyTunnelError, HttpStatusCode.ProxyAuthenticationRequired)]
    [InlineData(HttpRequestError.UserAuthenticationError, HttpStatusCode.Unauthorized)]
    public async Task ToResultAsync_StatusCodeNextToAnotherError_ReturnsRequestFailed(HttpRequestError requestError, HttpStatusCode statusCode)
    {
        // Arrange
        var responseTask = FailWith(new HttpRequestException(requestError, Message, null, statusCode));

        // Act
        var result = await responseTask.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.RequestFailed.Uri);
        result.Error.Has<HttpResponseStatus>().ShouldBeFalse();
    }

    #endregion

    #region helper methods

    private static Task<HttpResponseMessage> FailWith(Exception exception)
    {
        return Task.FromException<HttpResponseMessage>(exception);
    }

    #endregion
}
