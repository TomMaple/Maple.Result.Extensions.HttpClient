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
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// ToResultFromJsonOrDefaultAsync: a response without a value is a success with the default value of T (#53).
/// </summary>
public sealed class HttpResponseMessageExtensionsOrDefaultUnitTests
{
    #region consts

    private const string OrderJson = """{"id":42,"customer":"Ada"}""";

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region a value

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_JsonValue_ReturnsTheValue()
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.OK, OrderJson);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(new Order(42, "Ada"));
    }

    // JSON is read under any media type, also as text (#118).
    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_JsonStringAsText_ReturnsTheString()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.OK, "\"Shipped\"", "text/plain");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<string>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe("Shipped");
    }

    // A string is a JSON string (#118): text that is not JSON, white space too, is not a value; only content without bytes is none.
    [Theory]
    [InlineData("Shipped")]
    [InlineData(" ")]
    public async Task ToResultFromJsonOrDefaultAsync_TextThatIsNotJsonForAString_ReturnsInvalidSuccessContent(string body)
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.OK, body, "text/plain");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<string>(cancellationToken: CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.InvalidSuccessContent.Uri);
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_ValueOfANullableValueType_ReturnsTheValue()
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.OK, "7");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<int?>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(7);
    }

    #endregion

    #region no value

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.NoContent)]
    [InlineData(HttpStatusCode.ResetContent)]
    public async Task ToResultFromJsonOrDefaultAsync_NoContent_ReturnsSuccessWithNull(HttpStatusCode statusCode)
    {
        // Arrange
        using var response = ResponseFactory.Create(statusCode);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    // Neither status has content (RFC 9110, sections 15.3.5 and 15.3.6), so a body that a server sends all the same is not read.
    [Theory]
    [InlineData(HttpStatusCode.NoContent)]
    [InlineData(HttpStatusCode.ResetContent)]
    public async Task ToResultFromJsonOrDefaultAsync_NoContentStatusWithABody_DoesNotReadTheBody(HttpStatusCode statusCode)
    {
        // Arrange
        using var content = new ThrowingHttpContent(new IOException("The connection was reset."));
        using var response = ResponseFactory.Create(statusCode, content);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    // The body of a chunked response: that it is empty is known only after it is read.
    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_EmptyBodyOfUnknownLength_ReturnsSuccessWithNull()
    {
        // Arrange
        using var content = new UnknownLengthHttpContent([], "application/json");
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    [Theory]
    [InlineData("null")]
    [InlineData(" null ")]
    public async Task ToResultFromJsonOrDefaultAsync_JsonNull_ReturnsSuccessWithNull(string json)
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.OK, json);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_EmptyTextOfAString_ReturnsSuccessWithNull()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.OK, "", "text/plain");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<string>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_EmptyTextOfUnknownLengthOfAString_ReturnsSuccessWithNull()
    {
        // Arrange
        using var content = new UnknownLengthHttpContent([], "text/plain");
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<string>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    #endregion

    #region value types

    // As with FirstOrDefault of LINQ, an absent int is 0, the same as a body of 0. A caller who needs to tell them apart reads an int?.
    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_NoContentForAValueType_ReturnsSuccessWithTheDefaultValue()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.NoContent);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<int>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(0);
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_NoContentForANullableValueType_ReturnsSuccessWithNull()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.NoContent);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<int?>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_JsonNullForANullableValueType_ReturnsSuccessWithNull()
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.OK, "null");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<int?>(cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    // The serializer rejects null for an int before there is a value: the body is not an int.
    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_JsonNullForAValueType_ReturnsInvalidSuccessContent()
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.OK, "null");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<int>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.InvalidSuccessContent.Uri);
    }

    #endregion

    #region content that is not a value

    // Something was sent, and it is not JSON.
    [Theory]
    [InlineData(" ")]
    [InlineData("\r\n")]
    [InlineData("""{"id":""")]
    [InlineData("<html></html>")]
    public async Task ToResultFromJsonOrDefaultAsync_BodyThatIsNotJson_ReturnsInvalidSuccessContent(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.OK, body);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Critical);
        result.Error.TypeUri.ShouldBe(HttpClientErrors.InvalidSuccessContent.Uri);
        result.Error.ShouldHaveItem<ExceptionInfo>().TypeName.ShouldNotBeEmpty();
        result.Error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_ContentThatCannotBeRead_ReturnsUnreadableContent()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new IOException("The connection was reset."));
        using var response = ResponseFactory.Create(HttpStatusCode.OK, content);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
    }

    #endregion

    #region an error response

    // A 404 of a proxy or of a wrong URL is not "none": it stays an error.
    [Theory]
    [InlineData(HttpStatusCode.NotFound, ErrorCategory.NotFound)]
    [InlineData(HttpStatusCode.Gone, ErrorCategory.NotFound)]
    [InlineData(HttpStatusCode.ServiceUnavailable, ErrorCategory.Unavailable)]
    public async Task ToResultFromJsonOrDefaultAsync_ErrorStatusWithoutContent_ReturnsTheErrorOfTheStatusCode(HttpStatusCode statusCode, ErrorCategory category)
    {
        // Arrange
        using var response = ResponseFactory.Create(statusCode);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(category);
        result.Error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe(statusCode);
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_ProblemDetails_ReturnsTheErrorOfTheBody()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, """{"title":"Out of stock","detail":"Only 2 left."}""");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
        result.Error.Title.ShouldBe("Out of stock");
        result.Error.Detail.ShouldBe("Only 2 left.");
    }

    // As for ToResultFromJsonAsync<T> (#56): the media type says that the body is a problem.
    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_ProblemDetailsOfASuccess_ReturnsTheErrorOfTheBody()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, """{"title":"Out of stock","status":409}""");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
        result.Error.ShouldHaveItem<HttpResponseStatus>().ProblemStatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_ProblemDetailsOfASuccessWithTheOptionOff_ReturnsTheValueOfTheBody()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { MapSuccessProblemDetailsAsError = false };
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, "null");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(options, CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    // The recipe of the guides (Mapping Responses, An absent value): the 404 of one endpoint, told by its problem type, is none.
    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_NotFoundOfTheEndpointAndElse_ReturnsSuccessWithNull()
    {
        // Arrange
        var orderNotFound = ErrorUri.Locator("https://api.example.com/problems/order-not-found");
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.NotFound,
            """{"type":"https://api.example.com/problems/order-not-found","title":"No order"}""");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);
        var order = result.Else(error => error.TypeUri == orderNotFound
            ? Result<Order?>.FromValue(null)
            : result);

        // Assert
        order.IsSuccess.ShouldBeTrue();
        order.Value.ShouldBeNull();
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_NotFoundOfAProxyAndElse_StaysAnError()
    {
        // Arrange
        var orderNotFound = ErrorUri.Locator("https://api.example.com/problems/order-not-found");
        using var response = ResponseFactory.Create(HttpStatusCode.NotFound, "<html><body>Not Found</body></html>", "text/html");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken);
        var order = result.Else(error => error.TypeUri == orderNotFound
            ? Result<Order?>.FromValue(null)
            : result);

        // Assert
        order.Error.ShouldNotBeNull();
        order.Error.Category.ShouldBe(ErrorCategory.NotFound);
    }

    #endregion

    #region a function that maps the error

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_ErrorResponseAndAFunctionThatChangesTheBuilder_ReturnsTheChangedError()
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.NotFound, """{"code":"E42","message":"Not here."}""");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order, ApiError>(ChangeError, cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.NotFound);
        result.Error.Detail.ShouldBe("Not here.");
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_ErrorResponseAndAFunctionThatReturnsTheError_ReturnsTheErrorWithTheStatusCode()
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.Conflict, """{"code":"E42","message":"Taken."}""");

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order, ApiError>(CreateError, cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
        result.Error.Title.ShouldBe("Taken.");
        result.Error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_NoContentAndAFunctionThatChangesTheBuilder_ReturnsSuccessWithNullWithoutCallingTheFunction()
    {
        // Arrange
        var isCalled = false;
        using var response = ResponseFactory.Create(HttpStatusCode.NoContent);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order, ApiError>((_, _, _) => isCalled = true, cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
        isCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task ToResultFromJsonOrDefaultAsync_NoContentAndAFunctionThatReturnsTheError_ReturnsSuccessWithNull()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.NoContent);

        // Act
        var result = await response.ToResultFromJsonOrDefaultAsync<Order, ApiError>(CreateError, cancellationToken: CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    #endregion

    #region arguments

    public static TheoryData<string, Func<HttpResponseMessage, Task>> Overloads
        => new()
        {
            { "ToResultFromJsonOrDefaultAsync<T>()", response => response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: CancellationToken) },
            {
                "ToResultFromJsonOrDefaultAsync<T, TError>(Action)",
                response => response.ToResultFromJsonOrDefaultAsync<Order, ApiError>(ChangeError, cancellationToken: CancellationToken)
            },
            {
                "ToResultFromJsonOrDefaultAsync<T, TError>(Func)",
                response => response.ToResultFromJsonOrDefaultAsync<Order, ApiError>(CreateError, cancellationToken: CancellationToken)
            },
        };

    [Theory]
    [MemberData(nameof(Overloads))]
    public void ToResultFromJsonOrDefaultAsync_NullResponse_ThrowsArgumentNullException(string overload, Func<HttpResponseMessage, Task> toResultOrDefaultAsync)
    {
        // Act
        var exception = Record.Exception(() => { _ = toResultOrDefaultAsync(null!); });

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentNullException>(overload);
        argumentException.ParamName.ShouldBe("response");
    }

    public static TheoryData<string, Func<HttpResponseMessage, Task>> OverloadsWithoutAFunction
        => new()
        {
            {
                "ToResultFromJsonOrDefaultAsync<T, TError>(Action)",
                response => response.ToResultFromJsonOrDefaultAsync<Order, ApiError>((Action<ApiError?, HttpErrorContext, ErrorBuilder>)null!,
                    cancellationToken: CancellationToken)
            },
            {
                "ToResultFromJsonOrDefaultAsync<T, TError>(Func)",
                response => response.ToResultFromJsonOrDefaultAsync<Order, ApiError>((Func<ApiError?, HttpErrorContext, Error>)null!,
                    cancellationToken: CancellationToken)
            },
        };

    [Theory]
    [MemberData(nameof(OverloadsWithoutAFunction))]
    public void ToResultFromJsonOrDefaultAsync_NullMapError_ThrowsArgumentNullException(string overload, Func<HttpResponseMessage, Task> toResultOrDefaultAsync)
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.NotFound);

        // Act
        var exception = Record.Exception(() => { _ = toResultOrDefaultAsync(response); });

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentNullException>(overload);
        argumentException.ParamName.ShouldBe("mapError");
    }

    #endregion

    #region helper methods

    private static void ChangeError(ApiError? body, HttpErrorContext context, ErrorBuilder builder)
    {
        builder.WithDetail(body?.Message);
    }

    private static Error CreateError(ApiError? body, HttpErrorContext context)
    {
        return Error.Conflict(ErrorUri.None, body?.Message ?? context.DefaultTitle);
    }

    #endregion
}
