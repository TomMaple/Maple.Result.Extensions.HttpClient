// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Options;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.TestData;
using System.Net;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// The recipes of the guides (Mapping Responses, A 422: Failure or Validation) that choose the category of a 422 (#85). Each test
/// runs a recipe as the guide writes it.
/// </summary>
public sealed class HttpResponseMessageExtensionsCategoryRecipesUnitTests
{
    #region consts

    private const string ProblemDetailsWithAnErrorsArray = """{"title":"Invalid order","errors":[{"pointer":"/quantity","detail":"Must be positive."}]}""";
    private const string ProblemDetailsWithAnErrorsObject = """{"title":"Invalid order","errors":{"Quantity":["Must be positive."]}}""";
    private const string ProblemDetailsWithoutErrors = """{"title":"The order is closed","detail":"A closed order cannot be changed."}""";

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region the default

    [Fact]
    public async Task ToResultAsync_UnprocessableContentWithoutARecipe_ReturnsFailure()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.UnprocessableContent, ProblemDetailsWithAnErrorsArray);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
        result.Error.GetErrorDetails().ShouldBe([new ErrorDetail("/quantity", "Must be positive.")]);
    }

    #endregion

    #region recipe 1: MapStatus

    [Theory]
    [InlineData(ProblemDetailsWithAnErrorsArray, "Invalid order", 1)]
    [InlineData(ProblemDetailsWithoutErrors, "The order is closed", 0)]
    [InlineData("", "Unprocessable Content", 0)]
    public async Task ToResultAsync_UnprocessableContentAndMapStatus_ReturnsValidation(string body, string expectedTitle, int expectedErrorDetails)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.UnprocessableContent, body);

        // Act
        var result = await response.ToResultAsync(CreateMapStatusOptions(), CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Validation);
        result.Error.Title.ShouldBe(expectedTitle);
        result.Error.GetErrorDetails().Count.ShouldBe(expectedErrorDetails);
    }

    [Fact]
    public async Task ToResultAsync_ProblemDetailsOfASuccessWithStatus422AndMapStatus_ReturnsValidation()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, """{"title":"Invalid order","status":422}""");

        // Act
        var result = await response.ToResultAsync(CreateMapStatusOptions(), CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Validation);
    }

    [Fact]
    public async Task ToResultAsync_OtherStatusCodeAndMapStatus_ReturnsTheDefaultCategory()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, ProblemDetailsWithAnErrorsArray);

        // Act
        var result = await response.ToResultAsync(CreateMapStatusOptions(), CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
    }

    #endregion

    #region recipe 2: ConfigureError

    [Theory]
    [InlineData(ProblemDetailsWithAnErrorsArray)]
    [InlineData(ProblemDetailsWithAnErrorsObject)]
    public async Task ToResultAsync_UnprocessableContentWithErrorsAndConfigureError_ReturnsValidation(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.UnprocessableContent, body);

        // Act
        var result = await response.ToResultAsync(CreateConfigureErrorOptions(), CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Validation);
        result.Error.Title.ShouldBe("Invalid order");
        result.Error.GetErrorDetails().Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(ProblemDetailsWithoutErrors, "application/problem+json")]
    [InlineData("""{"title":"Invalid order","errors":null}""", "application/problem+json")]
    [InlineData("""["errors"]""", "application/json")]
    [InlineData("<html><body>Unprocessable</body></html>", "text/html")]
    [InlineData("", null)]
    public async Task ToResultAsync_UnprocessableContentWithoutErrorsAndConfigureError_ReturnsFailure(string body, string? contentType)
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.UnprocessableContent, body, contentType);

        // Act
        var result = await response.ToResultAsync(CreateConfigureErrorOptions(), CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
    }

    [Fact]
    public async Task ToResultAsync_OtherStatusCodeWithErrorsAndConfigureError_ReturnsTheDefaultCategory()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, ProblemDetailsWithAnErrorsArray);

        // Act
        var result = await response.ToResultAsync(CreateConfigureErrorOptions(), CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
    }

    // The note under the recipe: StatusCode is the success status code, so the status 422 of the body is not checked.
    [Fact]
    public async Task ToResultAsync_ProblemDetailsOfASuccessWithStatus422AndConfigureError_ReturnsFailure()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK,
            """{"title":"Invalid order","status":422,"errors":[{"detail":"Must be positive."}]}""");

        // Act
        var result = await response.ToResultAsync(CreateConfigureErrorOptions(), CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
    }

    #endregion

    #region recipe 3: a mapError function

    [Fact]
    public async Task ToResultFromJsonAsync_UnprocessableContentWithTheCodeOfTheApi_ReturnsValidation()
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.UnprocessableContent,
            """{"code":"invalid_input","message":"The quantity must be positive."}""");

        // Act
        var result = await response.ToResultFromJsonAsync<Order, ApiError>(MapError, cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Validation);
        result.Error.Title.ShouldBe("Unprocessable Content");
    }

    [Fact]
    public async Task ToResultFromJsonAsync_UnprocessableContentWithAnotherCodeOfTheApi_ReturnsFailure()
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.UnprocessableContent, """{"code":"order_closed","message":"The order is closed."}""");

        // Act
        var result = await response.ToResultFromJsonAsync<Order, ApiError>(MapError, cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
    }

    // What the guide says of the recipe: a mapError function replaces the reader of problem details.
    [Fact]
    public async Task ToResultFromJsonAsync_ProblemDetailsAndAMapErrorFunction_DoesNotReadTheProblemDetails()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.UnprocessableContent, ProblemDetailsWithAnErrorsArray);

        // Act
        var result = await response.ToResultFromJsonAsync<Order, ApiError>(MapError, cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
        result.Error.Title.ShouldBe("Unprocessable Content");
        result.Error.GetErrorDetails().ShouldBeEmpty();
    }

    #endregion

    #region other status codes

    [Theory]
    [InlineData(HttpStatusCode.PaymentRequired, ErrorCategory.PermissionDenied)]
    [InlineData(HttpStatusCode.MethodNotAllowed, ErrorCategory.Critical)]
    [InlineData(HttpStatusCode.UnsupportedMediaType, ErrorCategory.Critical)]
    [InlineData(HttpStatusCode.UnprocessableContent, ErrorCategory.Validation)]
    [InlineData(HttpStatusCode.Gone, ErrorCategory.NotFound)]
    public async Task ToResultAsync_MapStatusWithASwitch_ReturnsTheCategoryOfTheSwitch(HttpStatusCode statusCode, ErrorCategory expectedCategory)
    {
        // Arrange
        var options = new MapleResultHttpClientOptions
        {
            MapStatus = code => code switch
            {
                HttpStatusCode.PaymentRequired => ErrorCategory.PermissionDenied,
                HttpStatusCode.MethodNotAllowed or HttpStatusCode.UnsupportedMediaType => ErrorCategory.Critical,
                HttpStatusCode.UnprocessableContent => ErrorCategory.Validation,
                _ => null
            }
        };

        using var response = ResponseFactory.Create(statusCode);

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(expectedCategory);
    }

    #endregion

    #region the recipes

    private static MapleResultHttpClientOptions CreateMapStatusOptions()
    {
        return new MapleResultHttpClientOptions
        {
            MapStatus = statusCode => statusCode == HttpStatusCode.UnprocessableContent
                ? ErrorCategory.Validation
                : null
        };
    }

    private static MapleResultHttpClientOptions CreateConfigureErrorOptions()
    {
        return new MapleResultHttpClientOptions
        {
            ConfigureError = (context, builder) =>
            {
                if (context.StatusCode == HttpStatusCode.UnprocessableContent
                    && HasErrors(context.Content))
                {
                    builder.WithCategory(ErrorCategory.Validation);
                }
            }
        };
    }

    // The errors of RFC 9457 are an array, and those of ValidationProblemDetails of ASP.NET Core are an object.
    private static bool HasErrors(string content)
    {
        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;

            return root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("errors", out var errors)
                && errors.ValueKind is JsonValueKind.Array or JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static void MapError(ApiError? body, HttpErrorContext context, ErrorBuilder builder)
    {
        // This API answers a 422 with the code "invalid_input" for input that is not valid.
        if (body?.Code == "invalid_input")
            builder.WithCategory(ErrorCategory.Validation);
    }

    #endregion
}
