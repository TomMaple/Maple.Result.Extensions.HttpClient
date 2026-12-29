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
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageTaskExtensionsTests;

/// <summary>
/// What every overload of ToResultAsync on the task of a request does: a response is mapped as by the overload for the response and
/// then disposed; the arguments, the exceptions that propagate and the synchronization context.
/// </summary>
public sealed class HttpResponseMessageTaskExtensionsUnitTests
{
    #region consts

    private const string ErrorJson = """{"code":"E42","message":"Not here."}""";
    private const string OrderJson = """{"id":42,"customer":"Ada"}""";
    private const string ProblemJson = """{"type":"https://example.com/probs/out-of-stock","title":"Out of stock.","detail":"Only 2 left."}""";

    private static readonly (string Overload, Func<Task<HttpResponseMessage>, Task> ToResultAsync)[] AllOverloads =
    [
        ("ToResultAsync()", task => task.ToResultAsync(cancellationToken: CancellationToken)),
        ("ToResultFromJsonAsync<T>()", task => task.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken)),
        ("ToResultAsync<TError>(Action)", task => task.ToResultAsync<ApiError>(ChangeError, cancellationToken: CancellationToken)),
        ("ToResultFromJsonAsync<T, TError>(Action)", task => task.ToResultFromJsonAsync<Order, ApiError>(ChangeError, cancellationToken: CancellationToken)),
        ("ToResultAsync<TError>(Func)", task => task.ToResultAsync<ApiError>(CreateError, cancellationToken: CancellationToken)),
        ("ToResultFromJsonAsync<T, TError>(Func)", task => task.ToResultFromJsonAsync<Order, ApiError>(CreateError, cancellationToken: CancellationToken)),
        ("ToResultFromJsonOrDefaultAsync<T>()", task => task.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken)),
        ("ToResultFromJsonOrDefaultAsync<T, TError>(Action)",
            task => task.ToResultFromJsonOrDefaultAsync<Order, ApiError>(ChangeError, cancellationToken: CancellationToken)),
        ("ToResultFromJsonOrDefaultAsync<T, TError>(Func)",
            task => task.ToResultFromJsonOrDefaultAsync<Order, ApiError>(CreateError, cancellationToken: CancellationToken)),
    ];

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region a response

    [Fact]
    public async Task ToResultAsync_TaskWithSuccessResponse_ReturnsSuccess()
    {
        // Arrange
        var responseTask = Task.FromResult(ResponseFactory.Create(HttpStatusCode.NoContent));

        // Act
        var result = await responseTask.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task ToResultFromJsonAsync_TaskWithJsonValue_ReturnsTheValue()
    {
        // Arrange
        var responseTask = Task.FromResult(ResponseFactory.CreateJson(HttpStatusCode.OK, OrderJson));

        // Act
        var result = await responseTask.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(new Order(42, "Ada"));
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_TaskWithNoContent_ReturnsSuccessWithNull()
    {
        // Arrange
        var responseTask = Task.FromResult(ResponseFactory.Create(HttpStatusCode.NoContent));

        // Act
        var result = await responseTask.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_TaskWithJsonValue_ReturnsTheValue()
    {
        // Arrange
        var responseTask = Task.FromResult(ResponseFactory.CreateJson(HttpStatusCode.OK, OrderJson));

        // Act
        var result = await responseTask.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(new Order(42, "Ada"));
    }

    public static TheoryData<string, Func<Task<HttpResponseMessage>, Task<Error?>>> OverloadsWithoutAMapper
        => new()
        {
            { "ToResultAsync()", task => task.ToResultAsync(cancellationToken: CancellationToken).GetErrorAsync() },
            { "ToResultFromJsonAsync<T>()", task => task.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken).GetErrorAsync() },
            {
                "ToResultFromJsonOrDefaultAsync<T>()",
                task => task.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken).GetErrorAsync()
            },
        };

    [Theory]
    [MemberData(nameof(OverloadsWithoutAMapper))]
    public async Task ToResultAsync_TaskWithProblemDetails_ReturnsTheErrorOfTheBody(string overload,
        Func<Task<HttpResponseMessage>, Task<Error?>> toResultAsync)
    {
        // Arrange
        var responseTask = Task.FromResult(ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, ProblemJson));

        // Act
        var error = await toResultAsync(responseTask);

        // Assert
        error.ShouldNotBeNull(overload);
        error.Category.ShouldBe(ErrorCategory.Conflict);
        error.TypeUri.Value.ShouldBe("https://example.com/probs/out-of-stock");
        error.Title.ShouldBe("Out of stock.");
        error.Detail.ShouldBe("Only 2 left.");
        error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    public static TheoryData<string, Func<Task<HttpResponseMessage>, Task<Error?>>> OverloadsWithAMapper
        => new()
        {
            {
                "ToResultAsync<TError>(Action)",
                task => task.ToResultAsync<ApiError>(ChangeError, cancellationToken: CancellationToken).GetErrorAsync()
            },
            {
                "ToResultFromJsonAsync<T, TError>(Action)",
                task => task.ToResultFromJsonAsync<Order, ApiError>(ChangeError, cancellationToken: CancellationToken).GetErrorAsync()
            },
            {
                "ToResultAsync<TError>(Func)",
                task => task.ToResultAsync<ApiError>(CreateError, cancellationToken: CancellationToken).GetErrorAsync()
            },
            {
                "ToResultFromJsonAsync<T, TError>(Func)",
                task => task.ToResultFromJsonAsync<Order, ApiError>(CreateError, cancellationToken: CancellationToken).GetErrorAsync()
            },
            {
                "ToResultFromJsonOrDefaultAsync<T, TError>(Action)",
                task => task.ToResultFromJsonOrDefaultAsync<Order, ApiError>(ChangeError, cancellationToken: CancellationToken).GetErrorAsync()
            },
            {
                "ToResultFromJsonOrDefaultAsync<T, TError>(Func)",
                task => task.ToResultFromJsonOrDefaultAsync<Order, ApiError>(CreateError, cancellationToken: CancellationToken).GetErrorAsync()
            },
        };

    [Theory]
    [MemberData(nameof(OverloadsWithAMapper))]
    public async Task ToResultAsync_TaskWithErrorResponseAndMapError_ReturnsTheErrorOfTheFunction(string overload,
        Func<Task<HttpResponseMessage>, Task<Error?>> toResultAsync)
    {
        // Arrange
        var responseTask = Task.FromResult(ResponseFactory.CreateJson(HttpStatusCode.NotFound, ErrorJson));

        // Act
        var error = await toResultAsync(responseTask);

        // Assert
        error.ShouldNotBeNull(overload);
        error.Category.ShouldBe(ErrorCategory.NotFound);
        error.Detail.ShouldBe("E42: Not here.");
        error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    #endregion

    #region the response is disposed

    public static TheoryData<string, HttpStatusCode, Func<Task<HttpResponseMessage>, Task>> DisposedResponses
        => new()
        {
            { "a success", HttpStatusCode.NoContent, task => task.ToResultAsync(cancellationToken: CancellationToken) },
            { "a value", HttpStatusCode.OK, task => task.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken) },
            { "an error", HttpStatusCode.NotFound, task => task.ToResultAsync(cancellationToken: CancellationToken) },
            { "an error of a value", HttpStatusCode.NotFound, task => task.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken) },
            { "an error and mapError", HttpStatusCode.NotFound, task => task.ToResultAsync<ApiError>(ChangeError, cancellationToken: CancellationToken) },
            { "no value", HttpStatusCode.NoContent, task => task.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken) },
            { "a value or none", HttpStatusCode.OK, task => task.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken) },
            {
                "an error of a value or none", HttpStatusCode.NotFound,
                task => task.ToResultFromJsonOrDefaultAsync<Order, ApiError>(CreateError, cancellationToken: CancellationToken)
            },
        };

    // The caller has no response to dispose: the method that received it does.
    [Theory]
    [MemberData(nameof(DisposedResponses))]
    public async Task ToResultAsync_TaskWithResponse_DisposesTheResponse(string description, HttpStatusCode statusCode,
        Func<Task<HttpResponseMessage>, Task> toResultAsync)
    {
        // Arrange
        var response = CreateTrackedResponse(
            statusCode,
            statusCode == HttpStatusCode.OK
                ? OrderJson
                : ErrorJson);

        // Act
        await toResultAsync(Task.FromResult<HttpResponseMessage>(response));

        // Assert
        response.IsDisposed.ShouldBeTrue(description);
    }

    [Fact]
    public async Task ToResultFromJsonAsync_TaskWithContentThatCannotBeRead_DisposesTheResponse()
    {
        // Arrange
        var response = new DisposalTrackingResponse(HttpStatusCode.OK)
        {
            Content = new ThrowingHttpContent(new HttpIOException(HttpRequestError.ResponseEnded, "The response ended prematurely."))
        };

        // Act
        var result = await Task.FromResult<HttpResponseMessage>(response).ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        response.IsDisposed.ShouldBeTrue();
    }

    [Fact]
    public async Task ToResultAsync_MapErrorThrows_DisposesTheResponseAndThrows()
    {
        // Arrange
        var response = CreateTrackedResponse(HttpStatusCode.NotFound, ErrorJson);
        var thrown = new InvalidOperationException("The function failed.");

        // Act
        var exception = await Record.ExceptionAsync(() => Task.FromResult<HttpResponseMessage>(response)
            .ToResultAsync<ApiError>((_, _, _) => throw thrown, cancellationToken: CancellationToken));

        // Assert
        exception.ShouldBeSameAs(thrown);
        response.IsDisposed.ShouldBeTrue();
    }

    [Fact]
    public async Task ToResultFromJsonAsync_CanceledReading_DisposesTheResponseAndThrows()
    {
        // Arrange
        var response = CreateTrackedResponse(HttpStatusCode.OK, OrderJson);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        // Act
        var exception = await Record.ExceptionAsync(() => Task.FromResult<HttpResponseMessage>(response)
            .ToResultFromJsonAsync<Order>(cancellationToken: cancellation.Token));

        // Assert
        exception.ShouldBeAssignableTo<OperationCanceledException>();
        response.IsDisposed.ShouldBeTrue();
    }

    #endregion

    #region arguments

    public static TheoryData<string, Func<Task<HttpResponseMessage>, Task>> Overloads
    {
        get
        {
            var data = new TheoryData<string, Func<Task<HttpResponseMessage>, Task>>();
            foreach (var (overload, toResultAsync) in AllOverloads)
                data.Add(overload, toResultAsync);

            return data;
        }
    }

    // The arguments are checked when the method is called, not when its task is awaited.
    [Theory]
    [MemberData(nameof(Overloads))]
    public void ToResultAsync_NullTask_ThrowsArgumentNullException(string overload, Func<Task<HttpResponseMessage>, Task> toResultAsync)
    {
        // Act
        var exception = Record.Exception(() => { _ = toResultAsync(null!); });

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentNullException>(overload);
        argumentException.ParamName.ShouldBe("responseTask");
    }

    public static TheoryData<string, Func<Task<HttpResponseMessage>, Task>> OverloadsWithoutAFunction
        => new()
        {
            {
                "ToResultAsync<TError>(Action)",
                task => task.ToResultAsync((Action<ApiError?, HttpErrorContext, ErrorBuilder>)null!, cancellationToken: CancellationToken)
            },
            {
                "ToResultFromJsonAsync<T, TError>(Action)",
                task => task.ToResultFromJsonAsync<Order, ApiError>((Action<ApiError?, HttpErrorContext, ErrorBuilder>)null!,
                    cancellationToken: CancellationToken)
            },
            {
                "ToResultAsync<TError>(Func)",
                task => task.ToResultAsync((Func<ApiError?, HttpErrorContext, Error>)null!, cancellationToken: CancellationToken)
            },
            {
                "ToResultFromJsonAsync<T, TError>(Func)",
                task => task.ToResultFromJsonAsync<Order, ApiError>((Func<ApiError?, HttpErrorContext, Error>)null!, cancellationToken: CancellationToken)
            },
            {
                "ToResultFromJsonOrDefaultAsync<T, TError>(Action)",
                task => task.ToResultFromJsonOrDefaultAsync<Order, ApiError>((Action<ApiError?, HttpErrorContext, ErrorBuilder>)null!,
                    cancellationToken: CancellationToken)
            },
            {
                "ToResultFromJsonOrDefaultAsync<T, TError>(Func)",
                task => task.ToResultFromJsonOrDefaultAsync<Order, ApiError>((Func<ApiError?, HttpErrorContext, Error>)null!,
                    cancellationToken: CancellationToken)
            },
        };

    [Theory]
    [MemberData(nameof(OverloadsWithoutAFunction))]
    public void ToResultAsync_NullMapError_ThrowsArgumentNullException(string overload, Func<Task<HttpResponseMessage>, Task> toResultAsync)
    {
        // Arrange
        var responseTask = Task.FromResult(ResponseFactory.Create(HttpStatusCode.NotFound));

        // Act
        var exception = Record.Exception(() => { _ = toResultAsync(responseTask); });

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentNullException>(overload);
        argumentException.ParamName.ShouldBe("mapError");
    }

    // A task that gives null is a bug of the caller, as for an awaited argument of the core.
    [Theory]
    [MemberData(nameof(Overloads))]
    public async Task ToResultAsync_TaskThatGivesNull_ThrowsInvalidOperationException(string overload, Func<Task<HttpResponseMessage>, Task> toResultAsync)
    {
        // Arrange
        var responseTask = Task.FromResult<HttpResponseMessage>(null!);

        // Act
        var exception = await Record.ExceptionAsync(() => toResultAsync(responseTask));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>(overload);
        exception.Message.ShouldBe("The asynchronous operation represented by ‘responseTask’ returned null.");
    }

    #endregion

    #region what propagates

    public static TheoryData<string, Exception> PropagatedExceptions
        => new()
        {
            { "the cancellation of the caller", new TaskCanceledException("A task was canceled.") },
            { "a cancellation with another inner exception", new OperationCanceledException("Canceled.", new InvalidOperationException()) },
            { "InvalidOperationException", new InvalidOperationException("The request message was already sent.") },
            { "ObjectDisposedException", new ObjectDisposedException("System.Net.Http.HttpClient") },
            { "NotSupportedException", new NotSupportedException("The scheme is not supported.") },
            { "InvalidDataException", new InvalidDataException("The content of the request could not be compressed.") },
            { "the rejection of a pipeline", new PipelineRejectedException() },
        };

    // Only the failures of the request become an error; the instance propagates as it is, for every overload.
    [Theory]
    [MemberData(nameof(PropagatedExceptions))]
    public async Task ToResultAsync_TaskWithAnotherException_ThrowsTheSameInstance(string description, Exception thrown)
    {
        foreach (var (overload, toResultAsync) in AllOverloads)
        {
            // Arrange
            var responseTask = Task.FromException<HttpResponseMessage>(thrown);

            // Act
            var exception = await Record.ExceptionAsync(() => toResultAsync(responseTask));

            // Assert
            exception.ShouldBeSameAs(thrown, $"{description}, {overload}");
        }
    }

    [Fact]
    public async Task ToResultAsync_CanceledTask_ThrowsTaskCanceledException()
    {
        // Arrange
        var responseTask = Task.FromCanceled<HttpResponseMessage>(new CancellationToken(canceled: true));

        // Act
        var exception = await Record.ExceptionAsync(() => responseTask.ToResultAsync(cancellationToken: CancellationToken));

        // Assert
        exception.ShouldBeOfType<TaskCanceledException>();
    }

    #endregion

    #region synchronization context

    // As for a response: the library does not continue on the context of its caller, also not after the task of the request.
    [Fact]
    public async Task ToResultFromJsonAsync_ResponseThatArrivesLaterAndASynchronizationContext_DoesNotContinueOnTheContext()
    {
        // Arrange
        using var content = new AsynchronousHttpContent(OrderJson);
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);
        var context = new CountingSynchronizationContext();

        // Act
        var result = await StartOnContext(context, () => ReceiveLaterAsync(response).ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        context.Posts.ShouldBe(0);
    }

    [Fact]
    public async Task ToResultAsync_FailureThatArrivesLaterAndASynchronizationContext_DoesNotContinueOnTheContext()
    {
        // Arrange
        var context = new CountingSynchronizationContext();

        // Act
        var result = await StartOnContext(context, () => FailLaterAsync().ToResultAsync(cancellationToken: CancellationToken));

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.RequestFailed.Uri);
        context.Posts.ShouldBe(0);
    }

    #endregion

    #region helper methods

    private static void ChangeError(ApiError? body, HttpErrorContext context, ErrorBuilder builder)
    {
        builder.WithDetail($"{body?.Code}: {body?.Message}");
    }

    private static Error CreateError(ApiError? body, HttpErrorContext context)
    {
        return new ErrorBuilder(context.DefaultCategory, ErrorUri.None, context.DefaultTitle)
            .WithDetail($"{body?.Code}: {body?.Message}")
            .Build();
    }

    private static DisposalTrackingResponse CreateTrackedResponse(HttpStatusCode statusCode, string json)
    {
        return new DisposalTrackingResponse(statusCode) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
    }

    private static async Task<HttpResponseMessage> FailLaterAsync()
    {
        await Task.Delay(10).ConfigureAwait(false);

        throw new HttpRequestException(HttpRequestError.ConnectionError, "Connection refused (orders.internal:443)");
    }

    private static async Task<HttpResponseMessage> ReceiveLaterAsync(HttpResponseMessage response)
    {
        await Task.Delay(10).ConfigureAwait(false);

        return response;
    }

    /// <summary>
    /// Starts the call with the given synchronization context as the current one, as code of a user interface thread does;
    /// the context is restored before the task is awaited.
    /// </summary>
    private static Task<TResult> StartOnContext<TResult>(SynchronizationContext context, Func<Task<TResult>> start)
    {
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);

        try
        {
            return start();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    #endregion

    #region nested types

    /// <summary>
    /// Stands for the rejection of a resilience pipeline (e.g., an open circuit), which propagates.
    /// </summary>
    private sealed class PipelineRejectedException() : Exception("The circuit is open.");

    #endregion
}
