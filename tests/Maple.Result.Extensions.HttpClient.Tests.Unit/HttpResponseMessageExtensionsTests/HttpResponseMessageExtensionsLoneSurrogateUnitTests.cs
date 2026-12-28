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
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// An error body with the escape of a lone surrogate (e.g., <c>\ud800</c>), which is valid <i>JSON</i> but not valid Unicode: it is read
/// as <c>U+FFFD</c>, and the rest of the body as usual (#143).
/// </summary>
public sealed class HttpResponseMessageExtensionsLoneSurrogateUnitTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region problem details

    [Theory]
    [InlineData(@"a\ud800b", "a\uFFFDb")] // a high one
    [InlineData(@"a\udc00b", "a\uFFFDb")] // a low one
    [InlineData(@"a\udc00\ud800b", "a\uFFFD\uFFFDb")] // a pair in the wrong order
    [InlineData(@"a\ud83d\ude00b", "a😀b")] // a valid pair
    public async Task ToResultAsync_SurrogatesInATitleAndADetail_ReplacesOnlyLoneOnes(string text, string expected)
    {
        // Arrange
        var body = $$"""{"title":"{{text}}","detail":"{{text}}"}""";

        // Act
        var error = await ReadErrorAsync(body);

        // Assert
        error.Title.ShouldBe(expected);
        error.Detail.ShouldBe(expected);
    }

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInErrors_ReplacesIt()
    {
        // Arrange
        const string Body = """{"errors":[{"pointer":"/\ud800","detail":"D\udc00"},{"pointer":"/name","detail":"Required."}]}""";

        // Act
        var error = await ReadErrorAsync(Body);

        // Assert
        error.GetErrorDetails().ShouldBe([new ErrorDetail("/\uFFFD", "D\uFFFD"), new ErrorDetail("/name", "Required.")]);
    }

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInTheErrorsOfAspNetCore_ReplacesIt()
    {
        // Act
        var error = await ReadErrorAsync("""{"errors":{"Name\ud800":["Required\udc00"]}}""");

        // Assert
        error.GetErrorDetails().ShouldBe([new ErrorDetail("/Name\uFFFD", "Required\uFFFD")]);
    }

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInATemplate_ReplacesIt()
    {
        // Arrange
        const string Body = """{"detailTemplated":{"templateId":"id\ud800","params":{"name\ud800":"value\udc00"}}}""";

        // Act
        var error = await ReadErrorAsync(Body);

        // Assert
        error.DetailTemplated.ShouldNotBeNull();
        error.DetailTemplated.TemplateId.ShouldBe("id\uFFFD");
        error.DetailTemplated.Parameters.ShouldNotBeNull();
        error.DetailTemplated.Parameters["name\uFFFD"].ShouldBe("value\uFFFD");
    }

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInAnyOtherMember_ReplacesItInTheNameAndTheValue()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add(_ => true);

        // Act
        var error = await ReadErrorAsync("""{"traceId":"t\ud800","plan\udc00":"p\ud800"}""", options);

        // Assert
        var metadata = error.GetMetadata();
        metadata["traceId"].ShouldBe("t\uFFFD");
        metadata["plan\uFFFD"].ShouldBe("p\uFFFD");
    }

    // An object stays a JsonElement, which the core reads later: a damaged one could not be read or written.
    [Fact]
    public async Task ToResultAsync_LoneSurrogateInsideAnObject_KeepsAnElementThatCanBeRead()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add("plan");

        // Act
        var error = await ReadErrorAsync("""{"plan":{"name\ud800":"basic\udc00"}}""", options);

        // Assert
        var element = error.Extensions.RawMembers["plan"].ShouldBeOfType<JsonElement>();
        element.GetProperty("name\uFFFD").GetString().ShouldBe("basic\uFFFD");
    }

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInAnItemAndInATypedValue_ReadsBoth()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<BillingPlan>("plan");
        options.MetadataFromBody.Add<string>("region");

        // Act
        var error = await ReadErrorAsync("""{"plan":{"name":"basic\ud800"},"region":"eu\udc00"}""", options);

        // Assert
        error.TryGet<BillingPlan>(out var plan).ShouldBeTrue();
        plan.ShouldBe(new BillingPlan("basic\uFFFD"));
        error.GetMetadata()["region"].ShouldBe("eu\uFFFD");
    }

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInAUri_KeepsTheRestOfTheError()
    {
        // Act
        var error = await ReadErrorAsync("""{"type":"\ud800","instance":"\udc00","title":"No credit."}""");

        // Assert
        error.TypeUri.ShouldBe(ErrorUri.None);
        error.InstanceUri.ShouldBeNull();
        error.Title.ShouldBe("No credit.");
    }

    // The name starts as the one that the package looks for, so the parser compares the damaged part too.
    [Fact]
    public async Task ToResultAsync_LoneSurrogateInANameOfAProblemOfASuccess_ReadsTheStatus()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.OK, """{"stat\ud800":1,"status":409}""");

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
    }

    #endregion

    #region other content

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInABodyOfTheCaller_ReplacesItAndKeepsTheContentAsSent()
    {
        // Arrange
        const string Body = """{"code":"c","message":"m\ud800"}""";
        ApiError? apiError = null;
        string? content = null;
        using var response = ResponseFactory.CreateJson(HttpStatusCode.BadRequest, Body);

        // Act
        _ = await response.ToResultAsync<ApiError>(
            (body, context, _) =>
            {
                apiError = body;
                content = context.Content;
            },
            cancellationToken: CancellationToken);

        // Assert
        apiError.ShouldBe(new ApiError("c", "m\uFFFD"));
        content.ShouldBe(Body);
    }

    // The value of a success is not repaired: a changed value would look like the one that was sent.
    [Fact]
    public async Task ToResultFromJsonAsync_LoneSurrogateInAValue_ReturnsInvalidSuccessContent()
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.OK, """{"code":"c","message":"m\ud800"}""");

        // Act
        var result = await response.ToResultFromJsonAsync<ApiError>(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.InvalidSuccessContent.Uri);
        result.Error.TryGet<ExceptionInfo>(out var exceptionInfo).ShouldBeTrue();
        exceptionInfo.TypeName.ShouldBe("System.Text.Json.JsonException");
    }

    #endregion

    #region helper methods

    private static async Task<Error> ReadErrorAsync(string body, MapleResultHttpClientOptions? options = null)
    {
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body);
        var result = await response.ToResultAsync(options, CancellationToken);

        result.Error.ShouldNotBeNull();

        return result.Error;
    }

    #endregion
}
