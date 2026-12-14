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
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageTaskExtensionsTests;

/// <summary>
/// The options of an error without a response: the argument, else the options of the request that the handler of AddMapleResult
/// remembered for the exception, else Default; and the message of the exception, which only IncludeExceptionMessage stores.
/// </summary>
public class HttpResponseMessageTaskExtensionsOptionsUnitTests
{
    #region consts

    private const string ClientName = "orders";
    private const string ConnectionMessage = "Connection refused (orders.internal:443)";
    private const string RequestUri = "https://orders.example.com/orders/42";
    private const string StatusMessage = "Response status code does not indicate success: 404 (Not Found).";

    private static readonly TimeSpan ShortTimeout = TimeSpan.FromMilliseconds(50);

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region exceptionMessage

    public static TheoryData<string, Exception> Failures
        => new()
        {
            { "RequestFailed", new HttpRequestException(HttpRequestError.ConnectionError, ConnectionMessage) },
            { "RequestTimedOut", new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout.", new TimeoutException()) },
            { "a status code", new HttpRequestException(HttpRequestError.Unknown, StatusMessage, null, HttpStatusCode.NotFound) },
        };

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task ToResultAsync_ByDefault_DoesNotStoreTheMessage(string error, Exception exception)
    {
        // Arrange
        var responseTask = Task.FromException<HttpResponseMessage>(exception);

        // Act
        var result = await responseTask.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull(error);
        result.Error.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ExceptionMessage, error);
    }

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task ToResultAsync_IncludeExceptionMessage_StoresTheMessage(string error, Exception exception)
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { IncludeExceptionMessage = true };
        var responseTask = Task.FromException<HttpResponseMessage>(exception);

        // Act
        var result = await responseTask.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull(error);
        result.Error.Metadata[HttpErrorMetadataKeys.ExceptionMessage].ShouldBe(exception.Message, error);
    }

    // Only the message of the mapped exception: the message of an inner exception (e.g., of a TLS failure) is not stored.
    [Fact]
    public async Task ToResultAsync_IncludeExceptionMessageAndAnInnerException_StoresTheMessageOfTheMappedException()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { IncludeExceptionMessage = true };
        var exception = new HttpRequestException(HttpRequestError.SecureConnectionError, "The SSL connection could not be established, see inner exception.",
            new IOException("The remote certificate is invalid."));

        // Act
        var result = await Task.FromException<HttpResponseMessage>(exception).ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata[HttpErrorMetadataKeys.ExceptionMessage].ShouldBe("The SSL connection could not be established, see inner exception.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ToResultAsync_IncludeExceptionMessageAndABlankMessage_DoesNotStoreIt(string message)
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { IncludeExceptionMessage = true };
        var responseTask = Task.FromException<HttpResponseMessage>(new HttpRequestException(HttpRequestError.ConnectionError, message));

        // Act
        var result = await responseTask.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ExceptionMessage);
    }

    #endregion

    #region the options of a client

    [Fact]
    public async Task ToResultAsync_ClientThatFailsAsynchronously_UsesTheOptionsOfTheClient()
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider(() => new HttpRequestException(HttpRequestError.ConnectionError, ConnectionMessage));
        var client = CreateClient(serviceProvider);

        // Act
        var result = await client.GetAsync(RequestUri, CancellationToken).ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.RequestFailed.Uri);
        result.Error.Metadata[HttpErrorMetadataKeys.ExceptionMessage].ShouldBe(ConnectionMessage);
    }

    [Fact]
    public async Task ToResultAsync_ClientThatFailsSynchronously_UsesTheOptionsOfTheClient()
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider(() => new HttpRequestException(HttpRequestError.ConnectionError, ConnectionMessage));
        var client = CreateClient(serviceProvider);
        using var request = new HttpRequestMessage(HttpMethod.Get, RequestUri);

        // Act
        var result = await Task.Run(() => client.Send(request, CancellationToken), CancellationToken).ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata[HttpErrorMetadataKeys.ExceptionMessage].ShouldBe(ConnectionMessage);
    }

    // HttpClient wraps the exception that passed the handler: the options are found through the inner exceptions.
    [Fact]
    public async Task ToResultAsync_TimeoutOfAClient_UsesTheOptionsOfTheClient()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddHttpClient(ClientName, client => client.Timeout = ShortTimeout)
            .ConfigurePrimaryHttpMessageHandler(() => new HangingHandler())
            .AddMapleResult(options => options.IncludeExceptionMessage = true);

        using var serviceProvider = services.BuildServiceProvider();
        var client = CreateClient(serviceProvider);

        // Act
        var result = await client.GetAsync(RequestUri, CancellationToken).ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.RequestTimedOut.Uri);
        result.Error.Metadata[HttpErrorMetadataKeys.ExceptionMessage].ShouldBe(
            "The request was canceled due to the configured HttpClient.Timeout of 0.05 seconds elapsing.");
    }

    // EnsureSuccessStatusCode in a handler after AddMapleResult: MapStatus of the client gives the category.
    [Fact]
    public async Task ToResultAsync_StatusCodeOfAClientWithMapStatus_HasTheCategoryOfTheClient()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(() => ResponseFactory.Create(HttpStatusCode.NotFound)))
            .AddMapleResult(options => options.MapStatus = _ => ErrorCategory.Failure)
            .AddHttpMessageHandler(() => new EnsureSuccessHandler());

        using var serviceProvider = services.BuildServiceProvider();
        var client = CreateClient(serviceProvider);

        // Act
        var result = await client.GetAsync(RequestUri, CancellationToken).ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
        result.Error.Metadata[Maple.Results.Http.HttpMetadataKeys.HttpStatusCode].ShouldBe(404);
    }

    [Fact]
    public async Task ToResultAsync_OptionsArgument_IsUsedInsteadOfTheOptionsOfTheClient()
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider(() => new HttpRequestException(HttpRequestError.ConnectionError, ConnectionMessage));
        var client = CreateClient(serviceProvider);
        var options = new MapleResultHttpClientOptions();

        // Act
        var result = await client.GetAsync(RequestUri, CancellationToken).ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ExceptionMessage);
    }

    // As with a response: options that the caller set on the request win over those of the client.
    [Fact]
    public async Task ToResultAsync_OptionsOfTheRequest_AreUsedInsteadOfTheOptionsOfTheClient()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new ThrowingHandler(() => new HttpRequestException(HttpRequestError.ConnectionError, ConnectionMessage)))
            .AddMapleResult();

        using var serviceProvider = services.BuildServiceProvider();
        var client = CreateClient(serviceProvider);
        using var request = new HttpRequestMessage(HttpMethod.Get, RequestUri);
        request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, new MapleResultHttpClientOptions { IncludeExceptionMessage = true });

        // Act
        var result = await client.SendAsync(request, CancellationToken).ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata[HttpErrorMetadataKeys.ExceptionMessage].ShouldBe(ConnectionMessage);
    }

    // A handler added before AddMapleResult (an outer one) that wraps the exception: the options are found through the inner exception.
    [Fact]
    public async Task ToResultAsync_ExceptionThatAnOuterHandlerWrapped_UsesTheOptionsOfTheClient()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new ThrowingHandler(() => new HttpRequestException(HttpRequestError.ConnectionError, ConnectionMessage)))
            .AddHttpMessageHandler(() => new WrappingHandler())
            .AddMapleResult(options => options.IncludeExceptionMessage = true);

        using var serviceProvider = services.BuildServiceProvider();
        var client = CreateClient(serviceProvider);

        // Act
        var result = await client.GetAsync(RequestUri, CancellationToken).ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.RequestFailed.Uri);
        result.Error.Metadata[HttpErrorMetadataKeys.ExceptionMessage].ShouldBe(WrappingHandler.Message);
    }

    // The exception of an outer handler does not pass the handler of AddMapleResult: its error has the default options.
    [Fact]
    public async Task ToResultAsync_ExceptionOfAnOuterHandler_UsesTheDefaultOptions()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(() => ResponseFactory.Create(HttpStatusCode.OK)))
            .AddHttpMessageHandler(() => new RejectingHandler())
            .AddMapleResult(options => options.IncludeExceptionMessage = true);

        using var serviceProvider = services.BuildServiceProvider();
        var client = CreateClient(serviceProvider);

        // Act
        var result = await client.GetAsync(RequestUri, CancellationToken).ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.RequestFailed.Uri);
        result.Error.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ExceptionMessage);
    }

    [Fact]
    public async Task ToResultAsync_NoArgumentAndNoClient_UsesTheDefaultOptions()
    {
        // Arrange
        var responseTask = Task.FromException<HttpResponseMessage>(
            new HttpRequestException(HttpRequestError.Unknown, StatusMessage, null, HttpStatusCode.NotFound));

        // Act
        var result = await responseTask.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.NotFound);
        result.Error.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ExceptionMessage);
    }

    [Fact]
    public async Task ToResultAsync_OptionsAndAFailure_AreReadOnlyAfterTheCall()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        var responseTask = Task.FromException<HttpResponseMessage>(new HttpRequestException(HttpRequestError.ConnectionError, ConnectionMessage));

        // Act
        var result = await responseTask.ToResultAsync(options, CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        var exception = Record.Exception(() => options.IncludeExceptionMessage = true);
        exception.ShouldBeOfType<InvalidOperationException>();
    }

    #endregion

    #region the handler leaves the exception as it is

    [Fact]
    public async Task SendAsync_InnerHandlerThrows_ThrowsTheSameInstance()
    {
        // Arrange
        var thrown = new HttpRequestException(HttpRequestError.ConnectionError, ConnectionMessage);
        using var invoker = CreateInvoker(() => thrown);
        using var request = new HttpRequestMessage(HttpMethod.Get, RequestUri);

        // Act
        var exception = await Record.ExceptionAsync(() => invoker.SendAsync(request, CancellationToken));

        // Assert
        exception.ShouldBeSameAs(thrown);
        thrown.StackTrace.ShouldNotBeNull();
        thrown.StackTrace.ShouldContain(nameof(ThrowingHandler));
    }

    // An exception filter remembers the options: the exception is not caught and thrown again, so it is thrown once, as without the handler.
    [Fact]
    public void Send_InnerHandlerThrows_IsThrownAsOftenAsWithoutTheHandler()
    {
        // Arrange
        var thrown = new HttpRequestException(HttpRequestError.ConnectionError, ConnectionMessage);
        using var invoker = CreateInvoker(() => thrown);
        using var invokerWithoutTheHandler = new HttpMessageInvoker(new ThrowingHandler(() => thrown));
        using var request = new HttpRequestMessage(HttpMethod.Get, RequestUri);
        using var requestWithoutTheHandler = new HttpRequestMessage(HttpMethod.Get, RequestUri);

        // Act
        var count = FirstChanceExceptionHelper.CountThrown(() => Record.Exception(() => invoker.Send(request, CancellationToken)));
        var countWithoutTheHandler = FirstChanceExceptionHelper.CountThrown(
            () => Record.Exception(() => invokerWithoutTheHandler.Send(requestWithoutTheHandler, CancellationToken)));

        // Assert
        count.ShouldBe(countWithoutTheHandler);
    }

    #endregion

    #region helper methods

    private static System.Net.Http.HttpClient CreateClient(IServiceProvider serviceProvider)
    {
        return serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient(ClientName);
    }

    private static HttpMessageInvoker CreateInvoker(Func<Exception> createException)
    {
        var handler = new MapleResultHttpHandler(MapleResultHttpClientOptions.Default, TimeProvider.System)
        {
            InnerHandler = new ThrowingHandler(createException)
        };

        return new HttpMessageInvoker(handler);
    }

    /// <summary>
    /// A client whose primary handler throws, with AddMapleResult and IncludeExceptionMessage.
    /// </summary>
    private static ServiceProvider CreateServiceProvider(Func<Exception> createException)
    {
        var services = new ServiceCollection();
        services.AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new ThrowingHandler(createException))
            .AddMapleResult(options => options.IncludeExceptionMessage = true);

        return services.BuildServiceProvider();
    }

    #endregion

    #region nested types

    /// <summary>
    /// Throws the exception of the status code of the response, as code that calls EnsureSuccessStatusCode in a handler does.
    /// </summary>
    private sealed class EnsureSuccessHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = await base.SendAsync(request, cancellationToken);
            using (response)
                response.EnsureSuccessStatusCode();

            return response;
        }
    }

    /// <summary>
    /// Fails every request itself, without the inner handlers, as a rate limiter or a circuit breaker does.
    /// </summary>
    private sealed class RejectingHandler : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var exception = new HttpRequestException(HttpRequestError.ConnectionError, ConnectionMessage);
            return Task.FromException<HttpResponseMessage>(exception);
        }
    }

    /// <summary>
    /// Wraps the exception of the inner handlers in a new HttpRequestException.
    /// </summary>
    private sealed class WrappingHandler : DelegatingHandler
    {
        #region consts

        public const string Message = "The request failed after the retries.";

        #endregion

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            try
            {
                return await base.SendAsync(request, cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                throw new HttpRequestException(HttpRequestError.ConnectionError, Message, exception);
            }
        }
    }

    #endregion
}
