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

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// An error body with the escape of a lone surrogate (e.g., <c>\ud800</c>), which is valid <i>JSON</i> but not valid Unicode: such a text
/// counts as a value that is not valid, a member with such a name is ignored, and the rest of the body is read as usual (#143).
/// </summary>
public sealed class HttpResponseMessageExtensionsLoneSurrogateUnitTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region problem details

    [Theory]
    [InlineData(@"a\ud800b")] // a high one
    [InlineData(@"a\udc00b")] // a low one
    [InlineData(@"a\udc00\ud800b")] // a pair in the wrong order
    public async Task ToResultAsync_LoneSurrogateInATitle_KeepsTheTitleOfTheStatusCode(string title)
    {
        // Arrange
        var errorWithoutBody = await ReadErrorAsync("{}");

        // Act
        var error = await ReadErrorAsync($$"""{"title":"{{title}}","detail":"D"}""");

        // Assert
        error.Title.ShouldBe(errorWithoutBody.Title);
        error.Detail.ShouldBe("D");
    }

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInADetail_LeavesItOut()
    {
        // Act
        var error = await ReadErrorAsync("""{"title":"T","detail":"a\ud800b"}""");

        // Assert
        error.Title.ShouldBe("T");
        error.Detail.ShouldBeNull();
    }

    [Fact]
    public async Task ToResultAsync_SurrogatePair_ReadsTheCharacter()
    {
        // Act
        var error = await ReadErrorAsync("""{"title":"a\ud83d\ude00b","detail":"\\ud800"}""");

        // Assert
        error.Title.ShouldBe("a😀b");
        error.Detail.ShouldBe(@"\ud800");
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

    // The name starts as the one that the package looks for, so the parser would compare the damaged part too.
    [Fact]
    public async Task ToResultAsync_LoneSurrogateInANameOfAMember_IgnoresTheMember()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add(_ => true);

        // Act
        var error = await ReadErrorAsync("""{"title":"T","title\ud800":"X","\udc00":1,"plan":"basic"}""", options);

        // Assert
        error.Title.ShouldBe("T");
        error.Extensions.RawMembers.Keys.ShouldBe(["plan"]);
    }

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInErrors_KeepsWhatIsValid()
    {
        // Arrange
        const string Body =
            """{"errors":[{"pointer":"/a","detail":"D\udc00"},{"pointer":"/\ud800","detail":"No pointer."},{"x\ud800":1,"detail":"Required."}]}""";

        // Act
        var error = await ReadErrorAsync(Body);

        // Assert
        error.GetErrorDetails().ShouldBe([new ErrorDetail(null, "No pointer."), new ErrorDetail(null, "Required.")]);
    }

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInTheErrorsOfAspNetCore_KeepsWhatIsValid()
    {
        // Arrange
        const string Body = """{"errors":{"Name":["Too short.","\udc00"],"A\ud800":["No pointer."],"B\ud800":"One message."}}""";

        // Act
        var error = await ReadErrorAsync(Body);

        // Assert
        error.GetErrorDetails()
            .ShouldBe(
            [
                new ErrorDetail("/Name", "Too short."),
                new ErrorDetail(null, "No pointer."),
                new ErrorDetail(null, "One message.")
            ]);
    }

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInAParameterOfATemplate_LeavesTheParameterOut()
    {
        // Arrange
        const string Body = """{"detailTemplated":{"templateId":"id","x\ud800":1,"params":{"a":1,"b":"\udc00","c":["\ud800"],"d\ud800":2}}}""";

        // Act
        var error = await ReadErrorAsync(Body);

        // Assert
        error.DetailTemplated.ShouldNotBeNull();
        error.DetailTemplated.TemplateId.ShouldBe("id");
        error.DetailTemplated.Parameters.ShouldNotBeNull();
        error.DetailTemplated.Parameters.Keys.ShouldBe(["a"]);
    }

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInTheIdentifierOfATemplate_LeavesTheTemplateOut()
    {
        // Act
        var error = await ReadErrorAsync("""{"detailTemplated":{"templateId":"id\ud800"},"detail":"D"}""");

        // Assert
        error.DetailTemplated.ShouldBeNull();
        error.Detail.ShouldBe("D");
    }

    [Theory]
    [InlineData("""{"plan":"\ud800","traceId":"\udc00","region":"eu"}""")]
    [InlineData("""{"plan":{"name":"basic\ud800"},"region":"eu"}""")]
    [InlineData("""{"plan":{"name\ud800":"basic"},"region":"eu"}""")]
    [InlineData("""{"plan":["basic",["\ud800"]],"region":"eu"}""")]
    [InlineData("""{"plan":"basic","Plan":"\ud800","region":"eu"}""")] // the last one of a name counts, also when it is not valid
    public async Task ToResultAsync_LoneSurrogateInTheValueOfAnotherMember_LeavesTheMemberOut(string body)
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add(_ => true);

        // Act
        var error = await ReadErrorAsync(body, options);

        // Assert
        error.Extensions.RawMembers.Keys.ShouldBe(["region"]);
    }

    [Fact]
    public async Task ToResultAsync_LoneSurrogateInAnItemAndInATypedValue_LeavesBothOut()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<BillingPlan>("plan");
        options.MetadataFromBody.Add<string>("region");

        // Act
        var error = await ReadErrorAsync("""{"plan":{"name":"basic\ud800"},"region":"eu\udc00","title":"T"}""", options);

        // Assert
        error.TryGet<BillingPlan>(out _).ShouldBeFalse();
        error.GetMetadata().ShouldBeEmpty();
        error.Extensions.RawMembers.ShouldBeEmpty();
        error.Title.ShouldBe("T");
    }

    // The item of Maple.Result.Extensions.Resilience.Abstractions keeps the valid part of its value.
    [Fact]
    public async Task ToResultAsync_LoneSurrogateInAPartOfARetryHint_ReadsTheOtherPart()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.ServiceUnavailable, """{"retryAfter":{"seconds":120,"at":"\ud800"}}""");

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGet<RetryAfter>(out var retryAfter).ShouldBeTrue();
        retryAfter.Delay.ShouldBe(TimeSpan.FromSeconds(120));
    }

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
    public async Task ToResultAsync_LoneSurrogateInABodyOfTheCaller_PassesNoBodyAndTheContentAsSent()
    {
        // Arrange
        const string Body = """{"code":"c","message":"m\ud800"}""";
        var apiError = new ApiError("x", "x");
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
        apiError.ShouldBeNull();
        content.ShouldBe(Body);
    }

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
