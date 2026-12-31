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
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.TestData;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// The status code and the headers have arrived, but reading the content fails (e.g., the connection drops): the result is an
/// Unavailable error, for a success and for an error status code alike.
/// </summary>
public sealed class HttpResponseMessageExtensionsContentFailureUnitTests
{
    #region consts

    private const string ResponseEndedMessage = "The response ended prematurely.";

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region the error

    [Fact]
    public async Task ToResultFromJsonAsync_SuccessResponseWhoseContentCannotBeRead_ReturnsUnreadableContent()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new HttpIOException(HttpRequestError.ResponseEnded, ResponseEndedMessage));
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Error.Title.ShouldBe(HttpClientErrors.UnreadableContent.Title);
        result.Error.Detail.ShouldBe("The response ended before it was complete.");
        result.Error.InstanceUri.ShouldBeNull();
        result.Error.DetailTemplated.ShouldBeNull();
        result.Error.GetErrorDetails().ShouldBeEmpty();
    }

    // Read as a stream, the content throws the exception of the connection as it is.
    [Fact]
    public async Task ToResultFromJsonAsync_SuccessResponseWhoseContentCannotBeRead_StoresTheExceptionAndTheStatusCode()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new HttpIOException(HttpRequestError.ResponseEnded, ResponseEndedMessage));
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.GetMetadata().ShouldBeEmpty();
        result.Error.ShouldHaveItem<ExceptionInfo>().TypeName.ShouldBe("System.Net.Http.HttpIOException");
        result.Error.ShouldHaveItem<HttpRequestFailure>().RequestError.ShouldBe(HttpRequestError.ResponseEnded);
        result.Error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe(HttpStatusCode.OK);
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
        result.Error.GetMetadata().ShouldBeEmpty();
        result.Error.ShouldHaveItem<ExceptionInfo>().TypeName.ShouldBe("System.Net.Http.HttpIOException");
        result.Error.ShouldHaveItem<HttpRequestFailure>().RequestError.ShouldBe(HttpRequestError.ResponseEnded);
        result.Error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe(HttpStatusCode.BadGateway);
    }

    [Fact]
    public async Task ToResultFromJsonAsync_ErrorResponseWhoseContentCannotBeRead_ReturnsUnreadableContent()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new IOException("The connection was reset."));
        using var response = ResponseFactory.Create(HttpStatusCode.InternalServerError, content);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    }

    // What a handler with AutomaticDecompression gives for a corrupt body, when HttpClient does not buffer it (ResponseHeadersRead).
    [Theory]
    [InlineData("gzip")]
    [InlineData("deflate")]
    [InlineData("br")]
    public async Task ToResultAsync_ErrorResponseWhoseContentCannotBeDecompressed_ReturnsUnreadableContent(string contentEncoding)
    {
        // Arrange
        using var content = CreateDecompressedContent("This is not compressed."u8.ToArray(), contentEncoding);
        using var response = ResponseFactory.Create(HttpStatusCode.BadGateway, content);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Error.Detail.ShouldBeNull();
        result.Error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe(HttpStatusCode.BadGateway);
    }

    [Theory]
    [InlineData("gzip")]
    [InlineData("deflate")]
    [InlineData("br")]
    public async Task ToResultFromJsonAsync_SuccessResponseWhoseContentCannotBeDecompressed_ReturnsUnreadableContent(string contentEncoding)
    {
        // Arrange
        using var content = CreateDecompressedContent("This is not compressed."u8.ToArray(), contentEncoding);
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Unavailable);
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Error.Detail.ShouldBeNull();
        result.Error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // The start of the body is valid, so it is the serializer that meets the corrupt part.
    [Fact]
    public async Task ToResultFromJsonAsync_BrotliContentThatIsCorruptAfterItsStart_ReturnsUnreadableContent()
    {
        // Arrange
        var body = CompressWithBrotli("""{"id":"""u8);
        body.Write("This is not compressed."u8);
        using var content = CreateDecompressedContent(body.ToArray(), "br");
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
    }

    // .NET throws an InvalidOperationException for Brotli, and an InvalidDataException for the other formats: the error has one type.
    [Fact]
    public async Task ToResultAsync_CorruptBrotliContent_StoresTheTypeOfTheOtherFormatsAndTheMessage()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { IncludeExceptionMessage = true };
        using var content = CreateDecompressedContent("This is not compressed."u8.ToArray(), "br");
        using var response = ResponseFactory.Create(HttpStatusCode.BadGateway, content);

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        var exceptionInfo = result.Error.ShouldHaveItem<ExceptionInfo>();
        exceptionInfo.TypeName.ShouldBe("System.IO.InvalidDataException");
        exceptionInfo.Message.ShouldNotBeNullOrWhiteSpace();
    }

    #endregion

    #region the exceptions

    // An exception without an HttpRequestError (or with HttpRequestError.Unknown) stores only its type.
    public static TheoryData<Exception, string> ExceptionsWithoutAnHttpRequestError
        => new()
        {
            { new IOException("The connection was reset."), "System.IO.IOException" },
            { new EndOfStreamException("The stream ended."), "System.IO.EndOfStreamException" },
            { new InvalidDataException("The archive entry was compressed using an unsupported compression method."), "System.IO.InvalidDataException" },
            { new HttpRequestException("The request failed."), "System.Net.Http.HttpRequestException" },
            { new HttpIOException(HttpRequestError.Unknown, "Unknown."), "System.Net.Http.HttpIOException" },
        };

    [Theory]
    [MemberData(nameof(ExceptionsWithoutAnHttpRequestError))]
    public async Task ToResultFromJsonAsync_ExceptionWithoutAnHttpRequestError_StoresOnlyItsType(Exception thrown, string expectedType)
    {
        // Arrange
        using var content = new ThrowingHttpContent(thrown);
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Error.GetMetadata().ShouldBeEmpty();
        result.Error.ShouldHaveItem<ExceptionInfo>().TypeName.ShouldBe(expectedType);
        result.Error.Has<HttpRequestFailure>().ShouldBeFalse();
    }

    [Fact]
    public async Task ToResultFromJsonAsync_HttpRequestExceptionWithAnHttpRequestError_StoresItsName()
    {
        // Arrange
        var thrown = new HttpRequestException(HttpRequestError.InvalidResponse, "The response is not valid.");
        using var content = new ThrowingHttpContent(thrown);
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.ShouldHaveItem<HttpRequestFailure>().RequestError.ShouldBe(HttpRequestError.InvalidResponse);
    }

    // The message can name the host and the port, and the detail travels: it is not the detail, and it is stored only on request.
    [Fact]
    public async Task ToResultFromJsonAsync_ExceptionWithAMessage_DoesNotUseTheMessage()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new IOException("The connection was reset (orders.internal:443)."));
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Detail.ShouldBeNull();
        result.Error.ShouldHaveItem<ExceptionInfo>().Message.ShouldBeNull();
    }

    [Fact]
    public async Task ToResultFromJsonAsync_IncludeExceptionMessage_StoresTheMessage()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { IncludeExceptionMessage = true };
        using var content = new ThrowingHttpContent(new IOException("The connection was reset (orders.internal:443)."));
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.ShouldHaveItem<ExceptionInfo>().Message.ShouldBe("The connection was reset (orders.internal:443).");
        result.Error.Detail.ShouldBeNull();
    }

    // Only the message of the mapped exception is stored, not the one of an inner exception: the HttpRequestException of a stream
    // that fails is the one stored, not its inner IOException.
    [Fact]
    public async Task ToResultAsync_ErrorResponseAndIncludeExceptionMessage_StoresTheMessageOfTheMappedException()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { IncludeExceptionMessage = true };
        var exception = new HttpRequestException(HttpRequestError.ResponseEnded, "Error while copying content to a stream.",
            new IOException(ResponseEndedMessage));

        using var content = new ThrowingHttpContent(exception);
        using var response = ResponseFactory.Create(HttpStatusCode.BadGateway, content);

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.ShouldHaveItem<ExceptionInfo>().Message.ShouldBe("Error while copying content to a stream.");
    }

    // An empty message says nothing, so it is not stored.
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ToResultFromJsonAsync_IncludeExceptionMessageAndABlankMessage_StoresNoMessage(string message)
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { IncludeExceptionMessage = true };
        using var content = new ThrowingHttpContent(new IOException(message));
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Error.Detail.ShouldBeNull();
        result.Error.ShouldHaveItem<ExceptionInfo>().Message.ShouldBeNull();
    }

    // Only a failure of the read is an error; any other exception is a bug or a cancellation. It is thrown as it is:
    // regression (in 2.x, a fault surfaced as an AggregateException).
    [Fact]
    public async Task ToResultFromJsonAsync_ContentThrowsAnotherException_ThrowsTheSameException()
    {
        // Arrange
        var thrown = new NotSupportedException("Not a failure of the read.");
        using var content = new ThrowingHttpContent(thrown);
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var exception = await Record.ExceptionAsync(() => response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken));

        // Assert
        exception.ShouldBeSameAs(thrown);
    }

    [Fact]
    public async Task ToResultAsync_ErrorContentThrowsAnotherException_ThrowsTheSameException()
    {
        // Arrange
        var thrown = new NotSupportedException("Not a failure of the read.");
        using var content = new ThrowingHttpContent(thrown);
        using var response = ResponseFactory.Create(HttpStatusCode.NotFound, content);

        // Act
        var exception = await Record.ExceptionAsync(() => response.ToResultAsync(cancellationToken: CancellationToken));

        // Assert
        exception.ShouldBeSameAs(thrown);
    }

    // An ObjectDisposedException is an InvalidOperationException too, but it is a bug, not a corrupt body.
    [Fact]
    public async Task ToResultFromJsonAsync_DisposedStream_ThrowsObjectDisposedException()
    {
        // Arrange
        using var content = CreateContentWithADisposedStream();
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var exception = await Record.ExceptionAsync(() => response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken));

        // Assert
        exception.ShouldBeOfType<ObjectDisposedException>();
    }

    [Fact]
    public async Task ToResultAsync_ErrorResponseWithADisposedStream_ThrowsObjectDisposedException()
    {
        // Arrange
        using var content = CreateContentWithADisposedStream();
        using var response = ResponseFactory.Create(HttpStatusCode.NotFound, content);

        // Act
        var exception = await Record.ExceptionAsync(() => response.ToResultAsync(cancellationToken: CancellationToken));

        // Assert
        exception.ShouldBeOfType<ObjectDisposedException>();
    }

    // The code of the caller runs while the content is read, but it is not the read.
    [Fact]
    public async Task ToResultFromJsonAsync_ConverterThrowsInvalidOperationException_ThrowsTheSameException()
    {
        // Arrange
        var thrown = new InvalidOperationException("A bug of the converter.");
        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new ThrowingJsonConverter<Order>(thrown) } };
        var options = new MapleResultHttpClientOptions { JsonSerializerOptions = jsonOptions };
        var body = CompressWithBrotli("""{"id":42}"""u8);
        using var content = CreateDecompressedContent(body.ToArray(), "br");
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var exception = await Record.ExceptionAsync(() => response.ToResultFromJsonAsync<Order>(options, CancellationToken));

        // Assert
        exception.ShouldBeSameAs(thrown);
    }

    [Fact]
    public async Task ToResultFromJsonAsync_ContentThrowsOperationCanceledException_ThrowsTheSameException()
    {
        // Arrange
        var thrown = new OperationCanceledException("The read was canceled.");
        using var content = new ThrowingHttpContent(thrown);
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var exception = await Record.ExceptionAsync(() => response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken));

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
        result.Error.GetMetadata().Keys.ShouldContain("traceId");
        result.Error.GetMetadata()["traceId"].ShouldBe("abc");
    }

    [Fact]
    public async Task ToResultFromJsonAsync_ConfigureErrorAndSuccessContentThatCannotBeRead_RunsWithTheContextOfTheResponse()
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
        var result = await response.ToResultFromJsonAsync<Order>(options, CancellationToken);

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

    #region helper methods

    /// <summary>
    /// Compresses the text up to a flush, so that more bytes can follow it.
    /// </summary>
    private static MemoryStream CompressWithBrotli(ReadOnlySpan<byte> text)
    {
        var compressedStream = new MemoryStream();
        var brotliStream = new BrotliStream(compressedStream, CompressionMode.Compress, true);
        brotliStream.Write(text);
        brotliStream.Flush();

        return compressedStream;
    }

    private static StreamContent CreateContentWithADisposedStream()
    {
        var stream = new BrotliStream(new MemoryStream(), CompressionMode.Decompress);
        var content = new StreamContent(stream);
        stream.Dispose();

        return content;
    }

    /// <summary>
    /// A JSON content whose stream decompresses the bytes, as a handler with AutomaticDecompression does for the encoding.
    /// </summary>
    private static StreamContent CreateDecompressedContent(byte[] body, string contentEncoding)
    {
        var compressedStream = new MemoryStream(body);
        Stream stream = contentEncoding switch
        {
            "gzip" => new GZipStream(compressedStream, CompressionMode.Decompress),
            "deflate" => new ZLibStream(compressedStream, CompressionMode.Decompress),
            _ => new BrotliStream(compressedStream, CompressionMode.Decompress)
        };

        var content = new StreamContent(stream);
        content.Headers.ContentType = new MediaTypeHeaderValue(MediaTypeNames.Application.Json);

        return content;
    }

    #endregion
}
