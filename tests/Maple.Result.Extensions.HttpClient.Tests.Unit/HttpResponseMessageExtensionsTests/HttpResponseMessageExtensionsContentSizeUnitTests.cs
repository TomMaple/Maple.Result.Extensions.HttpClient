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
using Maple.Results.Extensions.Resilience.Abstractions;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// The size of the body of an error that is read: <see cref="MapleResultHttpClientOptions.MaxErrorContentSize" /> (#54).
/// </summary>
public sealed class HttpResponseMessageExtensionsContentSizeUnitTests
{
    #region consts

    private const int DefaultMaxErrorContentSize = 1024 * 1024;
    private const string ProblemDetails = """{"type":"https://example.com/problems/out-of-stock","title":"Out of stock","status":409}""";

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region the limit

    [Fact]
    public async Task ToResultAsync_ErrorBodyOfTheLimit_IsRead()
    {
        // Arrange
        var body = PadTo(ProblemDetails, 256);
        HttpErrorContext? received = null;
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 256, ConfigureError = (context, _) => received = context };
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, body);

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Title.ShouldBe("Out of stock");
        result.Error.TypeUri.ToString().ShouldBe("https://example.com/problems/out-of-stock");
        received.ShouldNotBeNull();
        received.Content.ShouldBe(body);
        received.IsContentTruncated.ShouldBeFalse();
    }

    [Fact]
    public async Task ToResultAsync_ErrorBodyOverTheLimit_ReturnsTheErrorOfTheStatusCode()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 256 };
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, PadTo(ProblemDetails, 257));

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
        result.Error.Title.ShouldBe("Conflict");
        result.Error.TypeUri.ShouldBe(ErrorUri.None);
        result.Error.Detail.ShouldBeNull();
        result.Error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    // The start of the body stays for a log, e.g., of the error page of a proxy; it is not parsed.
    [Fact]
    public async Task ToResultAsync_ErrorBodyOverTheLimit_ContextHasThePartThatWasRead()
    {
        // Arrange
        var body = PadTo(ProblemDetails, 257);
        HttpErrorContext? received = null;
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 256, ConfigureError = (context, _) => received = context };
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, body);

        // Act
        _ = await response.ToResultAsync(options, CancellationToken);

        // Assert
        received.ShouldNotBeNull();
        received.Content.ShouldBe(body[..256]);
        received.IsContentTruncated.ShouldBeTrue();
    }

    [Theory]
    [InlineData(DefaultMaxErrorContentSize, "Out of stock")]
    [InlineData(DefaultMaxErrorContentSize + 1, "Conflict")]
    public async Task ToResultAsync_DefaultOptions_LimitTheErrorBodyToOneMebibyte(int size, string title)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, PadTo(ProblemDetails, size));

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Title.ShouldBe(title);
    }

    [Fact]
    public async Task ToResultAsync_MaxErrorContentSizeNull_ReadsTheWholeBody()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = null };
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, PadTo(ProblemDetails, 2 * DefaultMaxErrorContentSize));

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Title.ShouldBe("Out of stock");
    }

    // Bytes, not characters: "é" is two bytes in UTF-8.
    [Fact]
    public async Task ToResultAsync_ErrorBodyOverTheLimitInBytesButNotInCharacters_IsTruncated()
    {
        // Arrange
        var body = new string('é', 200);
        bool? isContentTruncated = null;
        var options = new MapleResultHttpClientOptions
        {
            MaxErrorContentSize = 300,
            ConfigureError = (context, _) => isContentTruncated = context.IsContentTruncated
        };

        using var response = ResponseFactory.Create(HttpStatusCode.BadGateway, body, "text/plain; charset=utf-8");

        // Act
        _ = await response.ToResultAsync(options, CancellationToken);

        // Assert
        isContentTruncated.ShouldBe(true);
    }

    // A streamed body (ResponseHeadersRead) is not read further than the limit: one byte more says that the body is longer.
    [Fact]
    public async Task ToResultAsync_StreamedErrorBodyOverTheLimit_ReadsOneByteMoreThanTheLimit()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 1000 };
        var content = new CountingHttpContent(new byte[10 * DefaultMaxErrorContentSize], "text/html");
        using var response = ResponseFactory.Create(HttpStatusCode.BadGateway, content);

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Title.ShouldBe("Bad Gateway");
        content.BytesRead.ShouldBe(1001);
    }

    [Fact]
    public async Task ToResultAsync_StreamedErrorBodyOfTheLimit_IsRead()
    {
        // Arrange
        var body = PadTo(ProblemDetails, 1000);
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 1000 };
        var content = new CountingHttpContent(Encoding.UTF8.GetBytes(body), "application/problem+json");
        using var response = ResponseFactory.Create(HttpStatusCode.Conflict, content);

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Title.ShouldBe("Out of stock");
        content.BytesRead.ShouldBe(1000);
    }

    // The limit is about the body of an error; the body of a success is limited by #102.
    [Fact]
    public async Task ToResultFromJsonAsync_SuccessBodyOverMaxErrorContentSize_IsReadWhole()
    {
        // Arrange
        var text = new string('a', 1000);
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 100 };
        using var response = ResponseFactory.CreateJson(HttpStatusCode.OK, $"\"{text}\"");

        // Act
        var result = await response.ToResultFromJsonAsync<string>(options, CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(text);
    }

    #endregion

    #region the error of a body over the limit

    [Fact]
    public async Task ToResultAsync_ErrorBodyOverTheLimit_ReadsTheHeaders()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 16, MetadataFromHeaders = { { "requestId", "X-Request-ID" } } };
        using var response = ResponseFactory.Create(HttpStatusCode.ServiceUnavailable, new string('x', 17), "text/html");
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(120));
        response.Headers.Add("X-Request-ID", "req-1");

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.ShouldHaveItem<RetryAfter>().Delay.ShouldBe(TimeSpan.FromSeconds(120));
        result.Error.TryGetMetadata<string>("requestId", out var requestId).ShouldBeTrue();
        requestId.ShouldBe("req-1");
    }

    [Fact]
    public async Task ToResultAsync_ErrorBodyOverTheLimit_ConfigureErrorChangesTheError()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions
        {
            MaxErrorContentSize = 16,
            ConfigureError = (context, builder) => builder.WithDetail(
                context.IsContentTruncated
                    ? "The body was cut."
                    : "The body was read.")
        };

        using var response = ResponseFactory.Create(HttpStatusCode.BadGateway, new string('x', 17), "text/html");

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Detail.ShouldBe("The body was cut.");
    }

    // A cut body is not valid JSON, and a part of it must not be read as a part of the error.
    [Fact]
    public async Task ToResultAsyncWithBuilderMapper_ErrorBodyOverTheLimit_GetsNoBody()
    {
        // Arrange
        ApiError? received = new(null, null);
        HttpErrorContext? receivedContext = null;
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 64 };
        var body = PadTo("""{"code":"OUT_OF_STOCK","message":"Out of stock"}""", 65);
        using var response = ResponseFactory.CreateJson(HttpStatusCode.Conflict, body);

        // Act
        var result = await response.ToResultAsync<ApiError>(
            (error, context, _) =>
            {
                received = error;
                receivedContext = context;
            },
            options,
            CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        received.ShouldBeNull();
        receivedContext.ShouldNotBeNull();
        receivedContext.IsContentTruncated.ShouldBeTrue();
    }

    [Fact]
    public async Task ToResultFromJsonAsyncWithFunctionMapper_ErrorBodyOverTheLimit_GetsNoBody()
    {
        // Arrange
        ApiError? received = new(null, null);
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 64 };
        var body = PadTo("""{"code":"OUT_OF_STOCK","message":"Out of stock"}""", 65);
        using var response = ResponseFactory.CreateJson(HttpStatusCode.Conflict, body);

        // Act
        var result = await response.ToResultFromJsonAsync<Order, ApiError>(
            (error, context) =>
            {
                received = error;
                return new ErrorBuilder(context.DefaultCategory, ErrorUri.None, context.DefaultTitle).Build();
            },
            options,
            CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Title.ShouldBe("Conflict");
        received.ShouldBeNull();
    }

    [Fact]
    public async Task ToResultAsyncOnTheTask_ErrorBodyOverTheLimit_ReturnsTheErrorOfTheStatusCode()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 256 };
        var body = PadTo(ProblemDetails, 257);
        using var handler = new StaticResponseHandler(() => ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, body));
        using var httpClient = new System.Net.Http.HttpClient(handler);

        // Act
        var result = await httpClient.GetAsync(new Uri("https://example.com/orders/1"), CancellationToken).ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Title.ShouldBe("Conflict");
    }

    #endregion

    #region the text

    // The cut does not split a character: a part of one would become U+FFFD.
    [Theory]
    [InlineData("utf-8", "é")]
    [InlineData("utf-8", "€")]
    [InlineData("utf-8", "😀")]
    [InlineData("utf-16", "é")]
    [InlineData("utf-16", "😀")]
    [InlineData("utf-32", "😀")]
    public async Task ToResultAsync_LimitInsideACharacter_CutsBeforeIt(string charSet, string character)
    {
        // Arrange
        var encoding = Encoding.GetEncoding(charSet);
        var bytes = encoding.GetBytes("abc" + character);
        string? content = null;
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = bytes.Length - 1, ConfigureError = (context, _) => content = context.Content };
        using var response = ResponseFactory.Create(HttpStatusCode.BadGateway, bytes, $"text/plain; charset={charSet}");

        // Act
        _ = await response.ToResultAsync(options, CancellationToken);

        // Assert
        content.ShouldBe("abc");
    }

    // The text is decoded as HttpContent.ReadAsStringAsync decodes it: the character set of Content-Type, else a byte order mark,
    // else UTF-8; a byte order mark is never a part of the text.
    [Theory]
    [InlineData("utf-8", false, "text/plain")]
    [InlineData("utf-8", true, "text/plain")]
    [InlineData("utf-16", true, "text/plain")]
    [InlineData("utf-16BE", true, "text/plain")]
    [InlineData("utf-32", true, "text/plain")]
    [InlineData("utf-8", true, "text/plain; charset=utf-8")]
    [InlineData("utf-8", false, "text/plain; charset=\"utf-8\"")]
    [InlineData("utf-16", true, "text/plain; charset=utf-16")]
    [InlineData("utf-16", false, "text/plain; charset=utf-16")]
    [InlineData("utf-16BE", false, "text/plain; charset=utf-16BE")]
    [InlineData("iso-8859-1", false, "text/plain; charset=iso-8859-1")]
    [InlineData("utf-8", false, null)]
    public async Task ToResultAsync_ErrorBodyInACharacterSet_IsTheTextOfReadAsStringAsync(string charSet, bool hasByteOrderMark, string? contentType)
    {
        // Arrange
        var encoding = Encoding.GetEncoding(charSet);
        var text = charSet == "iso-8859-1"
            ? "Grüße, Zoë"
            : "Grüße, 世界 😀";

        var bytes = hasByteOrderMark
            ? [.. encoding.Preamble, .. encoding.GetBytes(text)]
            : encoding.GetBytes(text);

        string? content = null;
        var options = new MapleResultHttpClientOptions { ConfigureError = (context, _) => content = context.Content };
        using var response = ResponseFactory.Create(HttpStatusCode.BadGateway, bytes, contentType);
        using var expected = ResponseFactory.Create(HttpStatusCode.BadGateway, bytes, contentType);

        // Act
        _ = await response.ToResultAsync(options, CancellationToken);

        // Assert
        content.ShouldBe(await expected.Content.ReadAsStringAsync(CancellationToken));
        content.ShouldBe(text);
    }

    // The caller keeps the response of ToResultAsync on a response: reading the body for the error leaves a buffered body readable
    // from the start, also as a stream, which HttpContent returns as the same instance each time.
    [Fact]
    public async Task ToResultAsync_BufferedErrorBody_CanBeReadAgainAsAStream()
    {
        // Arrange
        var body = new string('x', 100);
        var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 16 };
        using var response = ResponseFactory.Create(HttpStatusCode.BadGateway, body, "text/plain");

        // Act
        _ = await response.ToResultAsync(options, CancellationToken);

        // Assert
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(CancellationToken));
        var text = await reader.ReadToEndAsync(CancellationToken);
        text.ShouldBe(body);
    }

    #endregion

    #region helper methods

    /// <summary>
    /// Returns the JSON with white space before its last brace, so that it is <paramref name="size" /> bytes long in UTF-8.
    /// </summary>
    private static string PadTo(string json, int size)
    {
        var padding = size - Encoding.UTF8.GetByteCount(json);

        return string.Concat(json.AsSpan(0, json.Length - 1), new string(' ', padding), "}");
    }

    #endregion
}
