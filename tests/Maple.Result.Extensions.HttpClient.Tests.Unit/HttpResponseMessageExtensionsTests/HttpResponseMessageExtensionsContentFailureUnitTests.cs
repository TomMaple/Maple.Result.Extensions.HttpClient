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
using Maple.Results.Http;
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// The status code and the headers have arrived, but reading the content fails (e.g., the connection drops): the result is an
/// Unavailable error, for a success and for an error status code alike.
/// </summary>
public class HttpResponseMessageExtensionsContentFailureUnitTests
{
    #region consts

    private const string ResponseEndedMessage = "The response ended prematurely.";

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region the error

    [Fact]
    public async Task ToResultAsyncOfT_SuccessResponseWhoseContentCannotBeRead_ReturnsUnreadableContent()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new HttpIOException(HttpRequestError.ResponseEnded, ResponseEndedMessage));
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Error.Title.ShouldBe(HttpClientErrors.UnreadableContent.Title);
        result.Error.Detail.ShouldBe("The response ended before it was complete.");
        result.Error.InstanceUri.ShouldBeNull();
        result.Error.DetailTemplated.ShouldBeNull();
        result.Error.ErrorDetails.ShouldBeEmpty();
    }

    // Read as a stream, the content throws the exception of the connection as it is.
    [Fact]
    public async Task ToResultAsyncOfT_SuccessResponseWhoseContentCannotBeRead_StoresTheExceptionAndTheStatusCode()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new HttpIOException(HttpRequestError.ResponseEnded, ResponseEndedMessage));
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata.Count.ShouldBe(3);
        result.Error.Metadata.Keys.ShouldContain(HttpErrorMetadataKeys.ExceptionType);
        result.Error.Metadata[HttpErrorMetadataKeys.ExceptionType].ShouldBe("System.Net.Http.HttpIOException");
        result.Error.Metadata.Keys.ShouldContain(HttpMetadataKeys.HttpRequestError);
        result.Error.Metadata[HttpMetadataKeys.HttpRequestError].ShouldBe("ResponseEnded");
        result.Error.Metadata.Keys.ShouldContain(HttpMetadataKeys.HttpStatusCode);
        result.Error.Metadata[HttpMetadataKeys.HttpStatusCode].ShouldBe(200);
    }

    [Fact]
    public async Task ToResultAsync_ErrorResponseWhoseContentCannotBeRead_ReturnsUnreadableContent()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new HttpIOException(HttpRequestError.ResponseEnded, ResponseEndedMessage));
        using var response = ResponseFactory.Create(HttpStatusCode.BadGateway, content);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Error.Title.ShouldBe(HttpClientErrors.UnreadableContent.Title);
        result.Error.Detail.ShouldBe("The response ended before it was complete.");
    }

    // The body of an error is read from the stream of the content, up to MaxErrorContentSize (#54): the exception of the connection
    // is the one that is mapped, not an HttpRequestException that HttpContent would wrap around it to buffer the body.
    [Fact]
    public async Task ToResultAsync_ErrorResponseWhoseContentCannotBeRead_StoresTheExceptionAndTheStatusCode()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new HttpIOException(HttpRequestError.ResponseEnded, ResponseEndedMessage));
        using var response = ResponseFactory.Create(HttpStatusCode.BadGateway, content);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata.Count.ShouldBe(3);
        result.Error.Metadata.Keys.ShouldContain(HttpErrorMetadataKeys.ExceptionType);
        result.Error.Metadata[HttpErrorMetadataKeys.ExceptionType].ShouldBe("System.Net.Http.HttpIOException");
        result.Error.Metadata.Keys.ShouldContain(HttpMetadataKeys.HttpRequestError);
        result.Error.Metadata[HttpMetadataKeys.HttpRequestError].ShouldBe("ResponseEnded");
        result.Error.Metadata.Keys.ShouldContain(HttpMetadataKeys.HttpStatusCode);
        result.Error.Metadata[HttpMetadataKeys.HttpStatusCode].ShouldBe(502);
    }

    [Fact]
    public async Task ToResultAsyncOfT_ErrorResponseWhoseContentCannotBeRead_ReturnsUnreadableContent()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new IOException("The connection was reset."));
        using var response = ResponseFactory.Create(HttpStatusCode.InternalServerError, content);

        // Act
        var result = await response.ToResultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Error.Metadata[HttpMetadataKeys.HttpStatusCode].ShouldBe(500);
    }

    [Fact]
    public async Task ToResultAsyncOfString_TextContentThatCannotBeRead_ReturnsUnreadableContent()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new IOException("The connection was reset."), "text/plain");
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultAsync<string>(cancellationToken: CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
    }

    #endregion

    #region the exceptions

    // An exception without an HttpRequestError (or with HttpRequestError.Unknown) stores only its type.
    public static TheoryData<Exception, string> ExceptionsWithoutAnHttpRequestError
        => new()
        {
            { new IOException("The connection was reset."), "System.IO.IOException" },
            { new EndOfStreamException("The stream ended."), "System.IO.EndOfStreamException" },
            { new HttpRequestException("The request failed."), "System.Net.Http.HttpRequestException" },
            { new HttpIOException(HttpRequestError.Unknown, "Unknown."), "System.Net.Http.HttpIOException" },
        };

    [Theory]
    [MemberData(nameof(ExceptionsWithoutAnHttpRequestError))]
    public async Task ToResultAsyncOfT_ExceptionWithoutAnHttpRequestError_StoresOnlyItsType(Exception thrown, string expectedType)
    {
        // Arrange
        using var content = new ThrowingHttpContent(thrown);
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Error.Metadata.Count.ShouldBe(2);
        result.Error.Metadata.Keys.ShouldContain(HttpErrorMetadataKeys.ExceptionType);
        result.Error.Metadata[HttpErrorMetadataKeys.ExceptionType].ShouldBe(expectedType);
        result.Error.Metadata.Keys.ShouldNotContain(HttpMetadataKeys.HttpRequestError);
    }

    [Fact]
    public async Task ToResultAsyncOfT_HttpRequestExceptionWithAnHttpRequestError_StoresItsName()
    {
        // Arrange
        var thrown = new HttpRequestException(HttpRequestError.InvalidResponse, "The response is not valid.");
        using var content = new ThrowingHttpContent(thrown);
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata.Keys.ShouldContain(HttpMetadataKeys.HttpRequestError);
        result.Error.Metadata[HttpMetadataKeys.HttpRequestError].ShouldBe("InvalidResponse");
    }

    // The message can name the host and the port, and the detail travels: it is not the detail, and it is stored only on request.
    [Fact]
    public async Task ToResultAsyncOfT_ExceptionWithAMessage_DoesNotUseTheMessage()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new IOException("The connection was reset (orders.internal:443)."));
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Detail.ShouldBeNull();
        result.Error.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ExceptionMessage);
    }

    [Fact]
    public async Task ToResultAsyncOfT_IncludeExceptionMessage_StoresTheMessage()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { IncludeExceptionMessage = true };
        using var content = new ThrowingHttpContent(new IOException("The connection was reset (orders.internal:443)."));
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultAsync<Order>(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata.Keys.ShouldContain(HttpErrorMetadataKeys.ExceptionMessage);
        result.Error.Metadata[HttpErrorMetadataKeys.ExceptionMessage].ShouldBe("The connection was reset (orders.internal:443).");
        result.Error.Detail.ShouldBeNull();
    }

    // Only the message of the mapped exception is stored, not the one of an inner exception: the HttpRequestException of a stream
    // that fails is the one stored, not its inner IOException.
    [Fact]
    public async Task ToResultAsync_ErrorResponseAndIncludeExceptionMessage_StoresTheMessageOfTheMappedException()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { IncludeExceptionMessage = true };
        var exception = new HttpRequestException(HttpRequestError.ResponseEnded, "Error while copying content to a stream.", new IOException(ResponseEndedMessage));
        using var content = new ThrowingHttpContent(exception);
        using var response = ResponseFactory.Create(HttpStatusCode.BadGateway, content);

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Metadata.Keys.ShouldContain(HttpErrorMetadataKeys.ExceptionMessage);
        result.Error.Metadata[HttpErrorMetadataKeys.ExceptionMessage].ShouldBe("Error while copying content to a stream.");
    }

    // An empty message says nothing, so it is not stored.
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ToResultAsyncOfT_IncludeExceptionMessageAndABlankMessage_StoresNoMessage(string message)
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { IncludeExceptionMessage = true };
        using var content = new ThrowingHttpContent(new IOException(message));
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultAsync<Order>(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Error.Detail.ShouldBeNull();
        result.Error.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ExceptionMessage);
    }

    // Only a failure of the read is an error; any other exception is a bug or a cancellation. It is thrown as it is:
    // regression (in 2.x, a fault surfaced as an AggregateException).
    [Fact]
    public async Task ToResultAsyncOfT_ContentThrowsAnotherException_ThrowsTheSameException()
    {
        // Arrange
        var thrown = new InvalidOperationException("Not a failure of the read.");
        using var content = new ThrowingHttpContent(thrown);
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var exception = await Record.ExceptionAsync(() => response.ToResultAsync<Order>(cancellationToken: CancellationToken));

        // Assert
        exception.ShouldBeSameAs(thrown);
    }

    [Fact]
    public async Task ToResultAsync_ErrorContentThrowsAnotherException_ThrowsTheSameException()
    {
        // Arrange
        var thrown = new InvalidOperationException("Not a failure of the read.");
        using var content = new ThrowingHttpContent(thrown);
        using var response = ResponseFactory.Create(HttpStatusCode.NotFound, content);

        // Act
        var exception = await Record.ExceptionAsync(() => response.ToResultAsync(cancellationToken: CancellationToken));

        // Assert
        exception.ShouldBeSameAs(thrown);
    }

    [Fact]
    public async Task ToResultAsyncOfT_ContentThrowsOperationCanceledException_ThrowsTheSameException()
    {
        // Arrange
        var thrown = new OperationCanceledException("The read was canceled.");
        using var content = new ThrowingHttpContent(thrown);
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var exception = await Record.ExceptionAsync(() => response.ToResultAsync<Order>(cancellationToken: CancellationToken));

        // Assert
        exception.ShouldBeSameAs(thrown);
    }

    [Fact]
    public async Task ToResultAsync_ErrorContentThrowsOperationCanceledException_ThrowsTheSameException()
    {
        // Arrange
        var thrown = new TaskCanceledException("The read was canceled.");
        using var content = new ThrowingHttpContent(thrown);
        using var response = ResponseFactory.Create(HttpStatusCode.NotFound, content);

        // Act
        var exception = await Record.ExceptionAsync(() => response.ToResultAsync(cancellationToken: CancellationToken));

        // Assert
        exception.ShouldBeSameAs(thrown);
    }

    #endregion

    #region the functions of the caller

    // There is no body to map, so a function that maps the body is not called.
    [Fact]
    public async Task ToResultAsync_BuilderFunctionAndContentThatCannotBeRead_DoesNotCallTheFunction()
    {
        // Arrange
        var called = false;
        using var content = new ThrowingHttpContent(new IOException("The connection was reset."));
        using var response = ResponseFactory.Create(HttpStatusCode.NotFound, content);

        // Act
        var result = await response.ToResultAsync<ApiError>((_, _, _) => called = true, cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        called.ShouldBeFalse();
    }

    [Fact]
    public async Task ToResultAsync_ErrorFunctionAndContentThatCannotBeRead_DoesNotCallTheFunction()
    {
        // Arrange
        var called = false;
        using var content = new ThrowingHttpContent(new IOException("The connection was reset."));
        using var response = ResponseFactory.Create(HttpStatusCode.NotFound, content);

        // Act
        var result = await response.ToResultAsync<ApiError>(
            (_, context) =>
            {
                called = true;
                return Error.NotFound(ErrorUri.None, context.DefaultTitle);
            },
            cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        called.ShouldBeFalse();
    }

    [Fact]
    public async Task ToResultAsync_ConfigureErrorAndContentThatCannotBeRead_RunsWithEmptyContent()
    {
        // Arrange
        HttpErrorContext? received = null;
        var options = new MapleResultHttpClientOptions
        {
            ConfigureError = (context, builder) =>
            {
                received = context;
                builder.WithMetadata("traceId", "abc");
            }
        };
        using var content = new ThrowingHttpContent(new IOException("The connection was reset."));
        using var response = ResponseFactory.Create(HttpStatusCode.TooManyRequests, content);

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        received.ShouldNotBeNull();
        received.Response.ShouldBeSameAs(response);
        received.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        received.Content.ShouldBeEmpty();
        received.DefaultCategory.ShouldBe(ErrorCategory.LimitExceeded);
        received.DefaultTitle.ShouldBe("Too Many Requests");
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        result.Error.Metadata.Keys.ShouldContain("traceId");
        result.Error.Metadata["traceId"].ShouldBe("abc");
    }

    [Fact]
    public async Task ToResultAsyncOfT_ConfigureErrorAndSuccessContentThatCannotBeRead_RunsWithTheContextOfTheResponse()
    {
        // Arrange
        HttpErrorContext? received = null;
        var mapStatusCalls = 0;
        var options = new MapleResultHttpClientOptions
        {
            MapStatus = _ =>
            {
                mapStatusCalls++;
                return ErrorCategory.Critical;
            },
            ConfigureError = (context, _) => received = context
        };
        using var content = new ThrowingHttpContent(new IOException("The connection was reset."));
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultAsync<Order>(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        received.ShouldNotBeNull();
        received.StatusCode.ShouldBe(HttpStatusCode.OK);
        received.Content.ShouldBeEmpty();
        received.DefaultCategory.ShouldBe(ErrorCategory.Failure);
        received.DefaultTitle.ShouldBe("OK");
        mapStatusCalls.ShouldBe(0);
    }

    #endregion
}
