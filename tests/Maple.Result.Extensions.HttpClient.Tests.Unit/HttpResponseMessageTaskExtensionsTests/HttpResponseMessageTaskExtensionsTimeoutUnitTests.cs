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
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.TestData;
using Maple.Results.Extensions.Resilience.Abstractions;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageTaskExtensionsTests;

/// <summary>
/// The task of a request ends with the timeout of the client: an OperationCanceledException whose inner exception is a
/// TimeoutException, as HttpClient documents it. The result is the error RequestTimedOut; any other cancellation propagates.
/// </summary>
public sealed class HttpResponseMessageTaskExtensionsTimeoutUnitTests
{
    #region consts

    private const string TimeoutMessage = "The request was canceled due to the configured HttpClient.Timeout of 100 seconds elapsing.";

    private static readonly TimeSpan ShortTimeout = TimeSpan.FromMilliseconds(50);

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region the error

    [Fact]
    public async Task ToResultAsync_TaskCanceledExceptionWithATimeoutException_ReturnsRequestTimedOut()
    {
        // Arrange
        var responseTask = Task.FromException<HttpResponseMessage>(new TaskCanceledException(TimeoutMessage, new TimeoutException()));

        // Act
        var result = await responseTask.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Timeout);
        result.Error.TypeUri.ShouldBe(HttpClientErrors.RequestTimedOut.Uri);
        result.Error.Title.ShouldBe(HttpClientErrors.RequestTimedOut.Title);
        result.Error.Detail.ShouldBeNull();
        result.Error.InstanceUri.ShouldBeNull();
        result.Error.GetErrorDetails().ShouldBeEmpty();
        result.Error.GetMetadata().ShouldBeEmpty();
        result.Error.ShouldHaveItem<ExceptionInfo>().TypeName.ShouldBe("System.Threading.Tasks.TaskCanceledException");
    }

    // SocketsHttpHandler.ConnectTimeout has the same shape, without the task.
    [Fact]
    public async Task ToResultFromJsonAsync_OperationCanceledExceptionWithATimeoutException_ReturnsRequestTimedOut()
    {
        // Arrange
        var responseTask = Task.FromException<HttpResponseMessage>(new OperationCanceledException("The connect timed out.", new TimeoutException()));

        // Act
        var result = await responseTask.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.RequestTimedOut.Uri);
        result.Error.ShouldHaveItem<ExceptionInfo>().TypeName.ShouldBe("System.OperationCanceledException");
    }

    [Fact]
    public async Task ToResultAsync_RequestTimedOut_IsRetryableByItsCategory()
    {
        // Arrange
        var responseTask = Task.FromException<HttpResponseMessage>(new TaskCanceledException(TimeoutMessage, new TimeoutException()));

        // Act
        var result = await responseTask.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Has<Retryable>().ShouldBeFalse();
        result.Error.IsRetryable().ShouldBeTrue();
    }

    #endregion

    #region a client

    [Fact]
    public async Task ToResultAsync_TimeoutOfAClient_ReturnsRequestTimedOut()
    {
        // Arrange
        using var client = new System.Net.Http.HttpClient(new HangingHandler()) { Timeout = ShortTimeout };

        // Act
        var result = await client.GetAsync("https://orders.example.com/orders/42", CancellationToken).ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.RequestTimedOut.Uri);
    }

    // The token of ToResultAsync cancels the reading of the content; a request that already timed out stays a timeout.
    [Fact]
    public async Task ToResultAsync_TimeoutOfAClientAndACanceledToken_ReturnsRequestTimedOut()
    {
        // Arrange
        using var client = new System.Net.Http.HttpClient(new HangingHandler()) { Timeout = ShortTimeout };
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        // Act
        var result = await client.GetAsync("https://orders.example.com/orders/42", CancellationToken).ToResultAsync(cancellationToken: cancellation.Token);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.RequestTimedOut.Uri);
    }

    [Fact]
    public async Task ToResultAsync_CancellationOfTheCaller_ThrowsTaskCanceledException()
    {
        // Arrange
        using var client = new System.Net.Http.HttpClient(new HangingHandler());
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
        cancellation.CancelAfter(ShortTimeout);

        // Act
        var exception = await Record.ExceptionAsync(() => client.GetAsync("https://orders.example.com/orders/42", cancellation.Token)
            .ToResultAsync(cancellationToken: CancellationToken));

        // Assert
        exception.ShouldBeOfType<TaskCanceledException>();
        exception.InnerException.ShouldNotBeOfType<TimeoutException>();
    }

    #endregion
}
