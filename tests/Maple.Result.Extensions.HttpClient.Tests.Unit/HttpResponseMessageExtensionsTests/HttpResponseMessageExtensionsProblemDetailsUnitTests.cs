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
using System.Net.Mime;
using System.Text;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// An error response with an RFC 9457 problem details body, mapped without a function of the caller: the body is read as
/// <i>Reading problem details</i> of docs/problem-details.md of the core describes.
/// </summary>
public sealed class HttpResponseMessageExtensionsProblemDetailsUnitTests
{
    #region consts

    private const string RequestUri = "https://api.example.com/orders/42";

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region when the body is read

    [Theory]
    [InlineData("application/problem+json")]
    [InlineData("application/problem+json; charset=utf-8")]
    [InlineData("APPLICATION/PROBLEM+JSON")]
    [InlineData("application/json")]
    [InlineData("application/json; charset=utf-8")]
    [InlineData("application/vnd.api+json")]
    [InlineData("application/merge-patch+json")]
    public async Task ToResultAsync_BodyInAJsonMediaType_ReadsTheProblemDetails(string contentType)
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.Forbidden, """{"title":"You do not have enough credit."}""", contentType);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Title.ShouldBe("You do not have enough credit.");
    }

    // An error page of a proxy or a server is not parsed: the error of the status code is returned, and the text is only in Content.
    [Theory]
    [InlineData("text/plain")]
    [InlineData("text/html")]
    [InlineData("text/json")]
    [InlineData("application/xml")]
    [InlineData("application/problem+xml")]
    [InlineData("application/octet-stream")]
    public async Task ToResultAsync_BodyInAnotherMediaType_ReturnsTheErrorOfTheStatusCode(string contentType)
    {
        // Arrange
        const string Body = """{"title":"You do not have enough credit.","traceId":"abc"}""";
        string? content = null;
        var options = new MapleResultHttpClientOptions { ConfigureError = (context, _) => content = context.Content };
        using var response = ResponseFactory.Create(HttpStatusCode.Forbidden, Body, contentType);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Title.ShouldBe("Forbidden");
        error.GetMetadata().Keys.ShouldNotContain("traceId");
        content.ShouldBe(Body);
    }

    [Theory]
    [InlineData("""{"title":"You do not have enough credit."}""")]
    [InlineData(""" {"title":"You do not have enough credit."}""")]
    [InlineData("\r\n\t{\"title\":\"You do not have enough credit.\"}")]
    public async Task ToResultAsync_ObjectWithoutAContentType_ReadsTheProblemDetails(string body)
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.Forbidden, body, null);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Title.ShouldBe("You do not have enough credit.");
    }

    [Theory]
    [InlineData("You do not have enough credit.")]
    [InlineData("""[{"title":"You do not have enough credit."}]""")]
    [InlineData("<html><body>Forbidden</body></html>")]
    public async Task ToResultAsync_OtherBodyWithoutAContentType_ReturnsTheErrorOfTheStatusCode(string body)
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.Forbidden, body, null);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Title.ShouldBe("Forbidden");
        error.Detail.ShouldBeNull();
    }

    // A body that is not a JSON object is not an error by itself, and nothing throws.
    [Theory]
    [InlineData("")]
    [InlineData("""{"title":"You do not have enough credit." """)]
    [InlineData("""{"title":"You do not have enough credit.",}""")]
    [InlineData("""{"title":"You do not have enough credit."} {"detail":"x"}""")]
    [InlineData("{'title':'You do not have enough credit.'}")]
    [InlineData("[]")]
    [InlineData("\"You do not have enough credit.\"")]
    [InlineData("42")]
    [InlineData("null")]
    public async Task ToResultAsync_BodyThatIsNotAJsonObject_ReturnsTheErrorOfTheStatusCode(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Category.ShouldBe(ErrorCategory.PermissionDenied);
        error.TypeUri.ShouldBe(ErrorUri.None);
        error.Title.ShouldBe("Forbidden");
        error.Detail.ShouldBeNull();
        error.GetErrorDetails().ShouldBeEmpty();
        error.GetMetadata().ShouldBeEmpty();
    }

    // A document nested deeper than the reader allows is not read.
    [Fact]
    public async Task ToResultAsync_BodyNestedTooDeeply_ReturnsTheErrorOfTheStatusCode()
    {
        // Arrange
        var nested = new string('[', 100) + new string(']', 100);
        var body = $$"""{"title":"You do not have enough credit.","nested":{{nested}}}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Title.ShouldBe("Forbidden");
        error.GetMetadata().Keys.ShouldNotContain("nested");
    }

    [Fact]
    public async Task ToResultFromJsonAsync_ProblemDetails_ReadsTheProblemDetails()
    {
        // Arrange
        using var response =
            ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"title":"You do not have enough credit.","detail":"It costs 50."}""");

        // Act
        var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Error.ShouldNotBeNull();
        result.Error.Title.ShouldBe("You do not have enough credit.");
        result.Error.Detail.ShouldBe("It costs 50.");
    }

    // A function of the caller reads the body itself: it gets the builder of the status code, not the problem details.
    [Fact]
    public async Task ToResultAsync_FunctionOfTheCaller_DoesNotReadTheProblemDetails()
    {
        // Arrange
        string? title = null;
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"title":"You do not have enough credit.","traceId":"abc"}""");

        // Act
        var result = await response.ToResultAsync<ApiError>((_, _, builder) => title = builder.Build().Title, cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        title.ShouldBe("Forbidden");
        result.Error.Title.ShouldBe("Forbidden");
        result.Error.GetMetadata().Keys.ShouldNotContain("traceId");
    }

    #endregion

    #region status

    // The status member is advisory (RFC 9457, section 3.1.2): the status code of the response decides the category.
    [Fact]
    public async Task ToResultAsync_StatusMember_IsNotRead()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.NotFound, """{"title":"The order is not here.","status":400}""");

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Category.ShouldBe(ErrorCategory.NotFound);
        error.GetMetadata().Keys.ShouldNotContain("status");
        error.ShouldHaveItem<HttpResponseStatus>().StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    #endregion

    #region title

    [Fact]
    public async Task ToResultAsync_Title_IsTheTitleOfTheError()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"title":"You do not have enough credit."}""");

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Title.ShouldBe("You do not have enough credit.");
    }

    [Fact]
    public async Task ToResultAsync_TitleWithWhiteSpaceAtTheEnds_IsKeptAsSent()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"title":" You do not have enough credit. "}""");

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Title.ShouldBe(" You do not have enough credit. ");
    }

    // RFC 9457, section 3.1.3: the title of the status code.
    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"title":""}""")]
    [InlineData("""{"title":"   "}""")]
    [InlineData("""{"title":null}""")]
    [InlineData("""{"title":42}""")]
    [InlineData("""{"title":["You do not have enough credit."]}""")]
    [InlineData("""{"Title":"You do not have enough credit."}""")]
    public async Task ToResultAsync_MissingOrBlankTitle_IsThePhraseOfTheStatusCode(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Title.ShouldBe("Forbidden");
    }

    // JSON does not forbid a repeated member (RFC 8259, section 4); the last one is read, as by most parsers.
    [Theory]
    [InlineData("""{"title":"First.","title":"Second."}""", "Second.")]
    [InlineData("""{"title":"First.","title":""}""", "Forbidden")]
    public async Task ToResultAsync_RepeatedTitle_ReadsTheLastOne(string body, string expected)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Title.ShouldBe(expected);
    }

    #endregion

    #region type

    [Theory]
    [InlineData("https://example.com/probs/out-of-credit")]
    [InlineData("tag:example.com,2026:out-of-credit")]
    [InlineData("urn:example:out-of-credit")]
    [InlineData("/probs/out-of-credit")]
    [InlineData("mailto:support@example.com")]
    public async Task ToResultAsync_Type_IsTheTypeOfTheError(string type)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, $$"""{"type":"{{type}}"}""", RequestUri);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.TypeUri.ShouldBe(ErrorUri.Parse(type));
        error.TypeUri.Value.ShouldBe(type);
    }

    [Theory]
    [InlineData("about:blank")]
    [InlineData("ABOUT:BLANK")]
    [InlineData("About:Blank")]
    public async Task ToResultAsync_AboutBlankInAnyCase_IsTheNoneType(string type)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, $$"""{"type":"{{type}}"}""");

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.TypeUri.ShouldBe(ErrorUri.None);
        error.TypeUri.Value.ShouldBe("about:blank");
    }

    // RFC 9457, section 3.1.1: a missing type is about:blank.
    [Theory]
    [InlineData("""{"title":"You do not have enough credit."}""")]
    [InlineData("""{"type":null}""")]
    [InlineData("""{"type":42}""")]
    [InlineData("""{"type":""}""")]
    [InlineData("""{"type":"   "}""")]
    public async Task ToResultAsync_MissingType_IsTheNoneType(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body, RequestUri);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.TypeUri.ShouldBe(ErrorUri.None);
    }

    // RFC 3986, section 5: a relative reference is resolved against the URI of the request. Regression (2.x read it as about:blank).
    [Theory]
    [InlineData("out-of-credit", "https://api.example.com/orders/out-of-credit")]
    [InlineData("./out-of-credit", "https://api.example.com/orders/out-of-credit")]
    [InlineData("../probs/out-of-credit", "https://api.example.com/probs/out-of-credit")]
    [InlineData("probs/out-of-credit?lang=en", "https://api.example.com/orders/probs/out-of-credit?lang=en")]
    [InlineData("out%20of%20credit", "https://api.example.com/orders/out%20of%20credit")]
    [InlineData("?lang=en", "https://api.example.com/orders/42?lang=en")]
    [InlineData("#out-of-credit", "https://api.example.com/orders/42#out-of-credit")]
    public async Task ToResultAsync_RelativeType_IsResolvedAgainstTheRequestUri(string type, string expected)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, $$"""{"type":"{{type}}"}""", RequestUri);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.TypeUri.ShouldBe(ErrorUri.Locator(expected));
    }

    // The username, the password and the query of a request can be credentials, and an error is logged and sent on.
    [Theory]
    [InlineData("out-of-credit", "https://api.example.com:8443/orders/out-of-credit")]
    [InlineData("?lang=en", "https://api.example.com:8443/orders/42?lang=en")]
    [InlineData("#out-of-credit", "https://api.example.com:8443/orders/42#out-of-credit")]
    public async Task ToResultAsync_RelativeTypeAndARequestUriWithCredentials_IsResolvedWithoutThem(string type, string expected)
    {
        // Arrange
        const string RequestUriWithCredentials = "https://user:password@api.example.com:8443/orders/42?api_key=secret#fragment";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, $$"""{"type":"{{type}}"}""", RequestUriWithCredentials);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.TypeUri.Value.ShouldBe(expected);
    }

    // Uri.GetComponents throws an InvalidOperationException for such a Uri.
    [Fact]
    public async Task ToResultAsync_RelativeTypeAndARequestUriThatIsNotCanonicalized_IsResolvedWithoutTheQuery()
    {
        // Arrange
        var creationOptions = new UriCreationOptions { DangerousDisablePathAndQueryCanonicalization = true };
        var requestUri = new Uri("https://user:password@api.example.com/orders/a%2Fb/42?api_key=secret", in creationOptions);
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"type":"#out-of-credit"}""");
        response.RequestMessage = new HttpRequestMessage(HttpMethod.Get, requestUri);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.TypeUri.Value.ShouldBe("https://api.example.com/orders/a%2Fb/42#out-of-credit");
    }

    // Without an absolute URI of the request, a relative reference cannot be resolved.
    [Fact]
    public async Task ToResultAsync_RelativeTypeWithoutARequest_IsTheNoneType()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"type":"out-of-credit"}""");

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.TypeUri.ShouldBe(ErrorUri.None);
    }

    [Fact]
    public async Task ToResultAsync_RelativeTypeAndARelativeRequestUri_IsTheNoneType()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"type":"out-of-credit"}""");
        response.RequestMessage = new HttpRequestMessage(HttpMethod.Get, new Uri("/orders/42", UriKind.Relative));

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.TypeUri.ShouldBe(ErrorUri.None);
    }

    // A value that is not a URI reference is not resolved, and gives about:blank.
    [Theory]
    [InlineData("out of credit")]
    [InlineData("out-of-credit#a#b")]
    [InlineData("out-of-credit%2")]
    [InlineData("out-of-credit%zz")]
    [InlineData("out-of-crédit")]
    [InlineData("out|of|credit")]
    [InlineData("https://exa mple.com/probs/out-of-credit")]
    [InlineData("tag:example.com:out-of-credit")]
    [InlineData("//example.com/probs/out-of-credit")]
    [InlineData("http://")]
    public async Task ToResultAsync_InvalidType_IsTheNoneType(string type)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, $$"""{"type":"{{type}}"}""", RequestUri);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.TypeUri.ShouldBe(ErrorUri.None);
    }

    #endregion

    #region instance

    [Theory]
    [InlineData("/orders/42/errors/7")]
    [InlineData("https://api.example.com/errors/7")]
    [InlineData("urn:uuid:0af76519-16cd-43dd-8448-eb211c80319c")]
    public async Task ToResultAsync_Instance_IsTheInstanceOfTheError(string instance)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, $$"""{"instance":"{{instance}}"}""", RequestUri);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.InstanceUri.ShouldBe(ErrorUri.Parse(instance));
    }

    [Fact]
    public async Task ToResultAsync_RelativeInstance_IsResolvedAgainstTheRequestUri()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"instance":"errors/7"}""", RequestUri);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.InstanceUri.ShouldBe(ErrorUri.Locator("https://api.example.com/orders/errors/7"));
    }

    [Fact]
    public async Task ToResultAsync_RelativeInstanceAndARequestUriWithCredentials_IsResolvedWithoutThem()
    {
        // Arrange
        const string RequestUriWithCredentials = "https://user:password@api.example.com/orders/42?api_key=secret";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"instance":"#7"}""", RequestUriWithCredentials);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.InstanceUri.ShouldBe(ErrorUri.Locator("https://api.example.com/orders/42#7"));
    }

    [Theory]
    [InlineData("""{"title":"You do not have enough credit."}""")]
    [InlineData("""{"instance":null}""")]
    [InlineData("""{"instance":7}""")]
    [InlineData("""{"instance":""}""")]
    [InlineData("""{"instance":"errors 7"}""")]
    [InlineData("""{"instance":"//example.com/errors/7"}""")]
    public async Task ToResultAsync_MissingOrInvalidInstance_IsNull(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body, RequestUri);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.InstanceUri.ShouldBeNull();
    }

    // The core rejects about:blank as an instance, as it has a meaning only as a type: it counts as missing, and the rest is read.
    [Theory]
    [InlineData("about:blank")]
    [InlineData("ABOUT:BLANK")]
    [InlineData("About:Blank")]
    public async Task ToResultAsync_AboutBlankInstance_IsNull(string instance)
    {
        // Arrange
        var body = $$"""{"type":"/probs/out-of-credit","instance":"{{instance}}","detail":"Your balance is 30."}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body, RequestUri);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.InstanceUri.ShouldBeNull();
        error.TypeUri.ShouldBe(ErrorUri.Relative("/probs/out-of-credit"));
        error.Detail.ShouldBe("Your balance is 30.");
    }

    [Fact]
    public async Task ToResultAsync_RelativeInstanceResolvedToAboutBlank_IsNull()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"instance":"blank"}""", RequestUri);
        var options = new MapleResultHttpClientOptions { MapBaseUri = _ => new Uri("about:invalid") };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.InstanceUri.ShouldBeNull();
    }

    #endregion

    #region MapBaseUri

    [Fact]
    public async Task ToResultAsync_MapBaseUri_ResolvesTheRelativeReferencesAgainstItsResult()
    {
        // Arrange
        const string Body = """{"type":"out-of-credit","instance":"#7"}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, Body, "https://api.example.com/token-secret/orders");
        var options = new MapleResultHttpClientOptions { MapBaseUri = uri => new Uri(uri, "/") };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TypeUri.ShouldBe(ErrorUri.Locator("https://api.example.com/out-of-credit"));
        error.InstanceUri.ShouldBe(ErrorUri.Locator("https://api.example.com/#7"));
    }

    [Fact]
    public async Task ToResultAsync_MapBaseUriReturnsNull_DropsTheRelativeReferences()
    {
        // Arrange
        const string Body = """{"type":"out-of-credit","instance":"#7","detail":"Your balance is 30."}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, Body, RequestUri);
        var options = new MapleResultHttpClientOptions { MapBaseUri = _ => null };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TypeUri.ShouldBe(ErrorUri.None);
        error.InstanceUri.ShouldBeNull();
        error.Detail.ShouldBe("Your balance is 30.");
    }

    [Fact]
    public async Task ToResultAsync_MapBaseUriReturnsAboutBlank_DropsTheRelativeReferences()
    {
        // Arrange
        const string Body = """{"type":"out-of-credit","instance":"#7","detail":"Your balance is 30."}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, Body, RequestUri);
        var options = new MapleResultHttpClientOptions { MapBaseUri = _ => new Uri("about:blank") };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TypeUri.ShouldBe(ErrorUri.None);
        error.InstanceUri.ShouldBeNull();
        error.Detail.ShouldBe("Your balance is 30.");
    }

    // The type would be urn:out-of-credit, which has no namespace and so is no URN; the fragment keeps the whole base.
    [Fact]
    public async Task ToResultAsync_MapBaseUriReturnsAUrn_DropsTheReferenceThatGivesAnInvalidUri()
    {
        // Arrange
        const string Body = """{"type":"out-of-credit","instance":"#7"}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, Body, RequestUri);
        var options = new MapleResultHttpClientOptions { MapBaseUri = _ => new Uri("urn:example:orders") };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TypeUri.ShouldBe(ErrorUri.None);
        error.InstanceUri.ShouldBe(ErrorUri.Urn("urn:example:orders#7"));
    }

    [Theory]
    [InlineData("""{"type":"https://example.com/probs/out-of-credit","instance":"/orders/42/errors/7"}""", RequestUri)]
    [InlineData("""{"type":"tag:example.com,2026:out-of-credit"}""", RequestUri)]
    [InlineData("""{"type":"out of credit"}""", RequestUri)]
    [InlineData("""{"title":"You do not have enough credit."}""", RequestUri)]
    [InlineData("""{"type":"out-of-credit"}""", null)]
    public async Task ToResultAsync_NothingToResolve_DoesNotCallMapBaseUri(string body, string? requestUri)
    {
        // Arrange
        var called = false;
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body, requestUri);
        var options = new MapleResultHttpClientOptions
        {
            MapBaseUri = uri =>
            {
                called = true;
                return uri;
            }
        };

        // Act
        await ReadErrorAsync(response, options);

        // Assert
        called.ShouldBeFalse();
    }

    [Fact]
    public async Task ToResultAsync_MapBaseUriReturnsARelativeUri_ThrowsInvalidOperationException()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"type":"out-of-credit"}""", RequestUri);
        var options = new MapleResultHttpClientOptions { MapBaseUri = _ => new Uri("/orders", UriKind.Relative) };

        // Act
        var exception = await Record.ExceptionAsync(() => response.ToResultAsync(options, CancellationToken));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
    }

    // As any other function of the caller: turned into an error, its bug would look like a failure of the server.
    [Fact]
    public async Task ToResultAsync_MapBaseUriThrows_ThrowsTheSameException()
    {
        // Arrange
        var thrown = new FormatException("A bug of the function.");
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"type":"out-of-credit"}""", RequestUri);
        var options = new MapleResultHttpClientOptions { MapBaseUri = _ => throw thrown };

        // Act
        var exception = await Record.ExceptionAsync(() => response.ToResultAsync(options, CancellationToken));

        // Assert
        exception.ShouldBeSameAs(thrown);
    }

    #endregion

    #region detail

    [Fact]
    public async Task ToResultAsync_Detail_IsKeptAsSent()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"detail":" Your balance is 30, but that costs 50.\n"}""");

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Detail.ShouldBe(" Your balance is 30, but that costs 50.\n");
    }

    // The core rejects a blank detail.
    [Theory]
    [InlineData("""{"title":"You do not have enough credit."}""")]
    [InlineData("""{"detail":""}""")]
    [InlineData("""{"detail":" \t "}""")]
    [InlineData("""{"detail":null}""")]
    [InlineData("""{"detail":{"text":"Your balance is 30."}}""")]
    public async Task ToResultAsync_MissingOrBlankDetail_IsNull(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Detail.ShouldBeNull();
    }

    #endregion

    #region errors (the array of RFC 9457)

    [Fact]
    public async Task ToResultAsync_ErrorsArray_AreTheErrorDetails()
    {
        // Arrange
        const string Body = """
            {
              "errors": [
                { "pointer": "/email", "detail": "The email address is required." },
                {
                  "pointer": "#/age",
                  "detail": "The age must be at least 18.",
                  "detailTemplated": { "templateId": "signup.age.min", "params": { "min": 18 } }
                },
                { "detail": "The start date is after the end date." }
              ]
            }
            """;

        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, Body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.GetErrorDetails()
            .ShouldBe(
            [
                new ErrorDetail("/email", "The email address is required."),
                new ErrorDetail("#/age", "The age must be at least 18.", new TemplatedMessage("signup.age.min", ("min", 18))),
                new ErrorDetail(null, "The start date is after the end date.")
            ]);
    }

    // An item without a usable detail is dropped; the other items are kept.
    [Theory]
    [InlineData("""{ "pointer": "/email" }""")]
    [InlineData("""{ "pointer": "/email", "detail": "" }""")]
    [InlineData("""{ "pointer": "/email", "detail": "  " }""")]
    [InlineData("""{ "pointer": "/email", "detail": null }""")]
    [InlineData("""{ "pointer": "/email", "detail": 42 }""")]
    [InlineData("""{ "pointer": "/email", "Detail": "The email address is required." }""")]
    [InlineData("\"The email address is required.\"")]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task ToResultAsync_ErrorsItemWithoutADetail_IsDropped(string item)
    {
        // Arrange
        var body = $$"""{"errors":[{{item}},{"pointer":"/age","detail":"The age must be at least 18."}]}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.GetErrorDetails().ShouldBe([new ErrorDetail("/age", "The age must be at least 18.")]);
    }

    // RFC 6901, section 7: the core rejects an invalid pointer, so it is dropped and the detail is kept.
    [Theory]
    [InlineData("\"email\"")]
    [InlineData("\"Items[0].Name\"")]
    [InlineData("\"/a~2b\"")]
    [InlineData("42")]
    [InlineData("true")]
    [InlineData("{}")]
    [InlineData("null")]
    public async Task ToResultAsync_ErrorsItemWithAnInvalidPointer_KeepsTheDetailWithoutAPointer(string pointer)
    {
        // Arrange
        var body = $$"""{"errors":[{"pointer":{{pointer}},"detail":"The email address is required."}]}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.GetErrorDetails().ShouldBe([new ErrorDetail(null, "The email address is required.")]);
    }

    // The pointers of the array are pointers already: they are never changed, not even by ErrorKeyNamingPolicy.
    [Fact]
    public async Task ToResultAsync_ErrorsArrayAndANamingPolicy_KeepsThePointers()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase };
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest,
            """{"errors":[{"pointer":"/Email","detail":"The email address is required."}]}""");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetErrorDetails().ShouldBe([new ErrorDetail("/Email", "The email address is required.")]);
    }

    [Fact]
    public async Task ToResultAsync_ErrorsItemWithAnInvalidTemplate_KeepsTheDetailWithoutATemplate()
    {
        // Arrange
        const string Body = """{"errors":[{"pointer":"/age","detail":"The age must be at least 18.","detailTemplated":{"templateId":" "}}]}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, Body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.GetErrorDetails().ShouldBe([new ErrorDetail("/age", "The age must be at least 18.")]);
    }

    [Theory]
    [InlineData("""{"errors":[]}""")]
    [InlineData("""{"errors":{}}""")]
    [InlineData("""{"errors":null}""")]
    [InlineData("""{"errors":"The email address is required."}""")]
    [InlineData("""{"errors":42}""")]
    [InlineData("""{"Errors":[{"pointer":"/email","detail":"The email address is required."}]}""")]
    public async Task ToResultAsync_NoErrors_HasNoErrorDetails(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.GetErrorDetails().ShouldBeEmpty();
    }

    #endregion

    #region errors (the object of ASP.NET Core)

    // ValidationProblemDetails of ASP.NET Core: one error detail per message. Regression (2.x kept the key as the pointer).
    [Fact]
    public async Task ToResultAsync_ErrorsObject_AreTheErrorDetailsWithPointersFromTheKeys()
    {
        // Arrange
        const string Body = """
            {
              "errors": {
                "Email": [ "The Email field is required.", "The Email field is not a valid e-mail address." ],
                "Items[0].Name": [ "The Name field is required." ],
                "$.items[1].quantity": [ "The JSON value could not be converted to System.Int32." ],
                "": [ "A non-empty request Body is required." ]
              }
            }
            """;

        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, Body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.GetErrorDetails()
            .ShouldBe(
            [
                new ErrorDetail("/Email", "The Email field is required."),
                new ErrorDetail("/Email", "The Email field is not a valid e-mail address."),
                new ErrorDetail("/Items/0/Name", "The Name field is required."),
                new ErrorDetail("/items/1/quantity", "The JSON value could not be converted to System.Int32."),
                new ErrorDetail("", "A non-empty request Body is required.")
            ]);
    }

    [Fact]
    public async Task ToResultAsync_ErrorsObjectAndANamingPolicy_ConvertsTheNamesOfThePointers()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase };
        const string Body = """{"errors":{"Email":["The Email field is required."],"Items[0].UnitPrice":["The UnitPrice field is required."]}}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, Body);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetErrorDetails()
            .ShouldBe(
            [
                new ErrorDetail("/email", "The Email field is required."),
                new ErrorDetail("/items/0/unitPrice", "The UnitPrice field is required.")
            ]);
    }

    // A single message instead of an array, as some services write it.
    [Fact]
    public async Task ToResultAsync_ErrorsObjectWithAMessage_IsOneErrorDetail()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, """{"errors":{"Email":"The Email field is required."}}""");

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.GetErrorDetails().ShouldBe([new ErrorDetail("/Email", "The Email field is required.")]);
    }

    // A value that is not a message is dropped; the other messages are kept.
    [Theory]
    [InlineData("""{"errors":{"Email":["", "  ", null, 42, ["x"], "The Email field is required."],"Age":42,"Name":null,"City":{}}}""")]
    [InlineData("""{"errors":{"Age":"  ","Email":["The Email field is required."]}}""")]
    public async Task ToResultAsync_ErrorsObjectWithValuesThatAreNotMessages_DropsThem(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.GetErrorDetails().ShouldBe([new ErrorDetail("/Email", "The Email field is required.")]);
    }

    #endregion

    #region detailTemplated

    [Fact]
    public async Task ToResultAsync_DetailTemplated_IsTheTemplatedMessageOfTheError()
    {
        // Arrange
        const string Body = """{"detailTemplated":{"templateId":"credit.insufficient","params":{"balance":30,"price":50.5,"currency":"EUR","final":true}}}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, Body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.DetailTemplated.ShouldNotBeNull();
        error.DetailTemplated.ShouldBe(new TemplatedMessage("credit.insufficient", ("balance", 30), ("price", 50.5m), ("currency", "EUR"), ("final", true)));
        error.DetailTemplated.Parameters.ShouldNotBeNull();
        error.DetailTemplated.Parameters.Keys.ShouldContain("price");
        error.DetailTemplated.Parameters["price"].ShouldBeOfType<decimal>();
    }

    [Theory]
    [InlineData("""{"detailTemplated":{"templateId":"credit.insufficient"}}""")]
    [InlineData("""{"detailTemplated":{"templateId":"credit.insufficient","params":null}}""")]
    [InlineData("""{"detailTemplated":{"templateId":"credit.insufficient","params":{}}}""")]
    public async Task ToResultAsync_DetailTemplatedWithoutParameters_HasNoParameters(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.DetailTemplated.ShouldNotBeNull();
        error.DetailTemplated.TemplateId.ShouldBe("credit.insufficient");
        error.DetailTemplated.Parameters.ShouldBeNull();
    }

    // A template that the core rejects is dropped as a whole. Regression (2.x read messageId).
    [Theory]
    [InlineData("""{"detailTemplated":{"params":{"balance":30}}}""")]
    [InlineData("""{"detailTemplated":{"templateId":"","params":{"balance":30}}}""")]
    [InlineData("""{"detailTemplated":{"templateId":"  "}}""")]
    [InlineData("""{"detailTemplated":{"templateId":" credit.insufficient"}}""")]
    [InlineData("""{"detailTemplated":{"templateId":42}}""")]
    [InlineData("""{"detailTemplated":{"templateId":null}}""")]
    [InlineData("""{"detailTemplated":{"templateId":"credit.insufficient","params":{"min":1,"Min":2}}}""")]
    [InlineData("""{"detailTemplated":{"templateId":"credit.insufficient","params":{"min":1,"min":2}}}""")]
    [InlineData("""{"detailTemplated":{"templateId":"credit.insufficient","params":{" min":1}}}""")]
    [InlineData("""{"detailTemplated":{"templateId":"credit.insufficient","params":[30]}}""")]
    [InlineData("""{"detailTemplated":{"templateId":"credit.insufficient","params":"balance"}}""")]
    [InlineData("""{"detailTemplated":{"messageId":"credit.insufficient","params":{"balance":30}}}""")]
    [InlineData("""{"detailTemplated":"credit.insufficient"}""")]
    [InlineData("""{"detailTemplated":null}""")]
    public async Task ToResultAsync_InvalidDetailTemplated_IsDropped(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.DetailTemplated.ShouldBeNull();
        error.GetMetadata().ShouldBeEmpty();
    }

    // Template parameters are read as the values of the metadata.
    [Fact]
    public async Task ToResultAsync_DetailTemplatedWithNestedParameters_ReadsThemAsPlainValues()
    {
        // Arrange
        const string Body = """{"detailTemplated":{"templateId":"items.invalid","params":{"ids":[1,2],"range":{"min":1,"max":3000000000},"note":null}}}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, Body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.DetailTemplated.ShouldNotBeNull();
        var parameters = error.DetailTemplated.Parameters;
        parameters.ShouldNotBeNull();
        parameters.Keys.ShouldContain("ids");
        var ids = parameters["ids"].ShouldBeOfType<object?[]>();
        ids.ShouldBe(new object?[] { 1, 2 });
        parameters.Keys.ShouldContain("range");
        var range = parameters["range"].ShouldBeOfType<Dictionary<string, object?>>();
        range.Keys.ShouldContain("min");
        range["min"].ShouldBe(1);
        range.Keys.ShouldContain("max");
        range["max"].ShouldBe(3000000000L);
        parameters.Keys.ShouldContain("note");
        parameters["note"].ShouldBeNull();
    }

    #endregion

    #region metadata

    // A member that is not a standard one is stored only when the options name it (#55); traceId is read by default.
    [Fact]
    public async Task ToResultAsync_ExtensionMembersThatNoEntryAccepts_AreDropped()
    {
        // Arrange
        const string Body = """
            {
              "title": "You do not have enough credit.",
              "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00",
              "balance": 30,
              "debugToken": "abc"
            }
            """;

        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, Body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.GetMetadata().Keys.ShouldBe(["traceId"]);
        error.TryGetMetadata<string>("traceId", out var traceId).ShouldBeTrue();
        traceId.ShouldBe("00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00");
    }

    // Every other member is an extension member (RFC 9457, section 3.2). Regression (2.x dropped them).
    [Fact]
    public async Task ToResultAsync_ExtensionMembersThatTheOptionsName_AreTheMetadata()
    {
        // Arrange
        const string Body = """
            {
              "title": "You do not have enough credit.",
              "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00",
              "balance": 30,
              "price": 50.5,
              "reason": null,
              "debugToken": "abc"
            }
            """;

        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, Body);
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add("balance", "price", "reason");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetMetadata().Keys.ShouldBe(["traceId", "balance", "price", "reason"], ignoreOrder: true);
        error.TryGetMetadata<int>("balance", out var balance).ShouldBeTrue();
        balance.ShouldBe(30);
        error.TryGetMetadata<decimal>("price", out var price).ShouldBeTrue();
        price.ShouldBe(50.5m);
        error.GetMetadata()["reason"].ShouldBeNull();
    }

    // The names ignore the case, as the keys of the core do; the entry keeps the spelling of the body.
    [Fact]
    public async Task ToResultAsync_NameInAnotherCase_KeepsTheSpellingOfTheBody()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, """{"orderId":42}""");
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add("ORDERID");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetMetadata().Keys.ShouldBe(["orderId"]);
        error.GetMetadata()["orderId"].ShouldBe(42L);
    }

    [Fact]
    public async Task ToResultAsync_FunctionOfTheOptions_StoresTheMembersThatItAccepts()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, """{"x-order":"A-1","x-line":3,"debugToken":"abc"}""");
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add(name => name.StartsWith("x-", StringComparison.Ordinal));

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetMetadata().Keys.ShouldBe(["x-order", "x-line"], ignoreOrder: true);
    }

    // The function decides only about the members that no other rule decides. The names that this package once kept for itself are
    // ordinary members now: what it stores is in items (#138).
    [Fact]
    public async Task ToResultAsync_Function_IsAskedOnlyAboutTheOtherMembers()
    {
        // Arrange
        const string Body = """
            {
              "type": "https://example.com/probs/out-of-credit",
              "title": "You do not have enough credit.",
              "status": 503,
              "detail": "Your balance is 30.",
              "instance": "/account/12345/msgs/abc",
              "errors": [],
              "detailTemplated": { "templateId": "credit" },
              "Title": "A reserved member in another case.",
              " orderId": "A key with white space.",
              "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00",
              "retryable": true,
              "retryAfter": { "seconds": 5 },
              "exceptionType": "System.IO.IOException",
              "httpStatusCode": 500,
              "orderId": "A-1"
            }
            """;

        var names = new List<string>();
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.ServiceUnavailable, Body);
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add(name =>
        {
            names.Add(name);
            return true;
        });

        // Act
        await ReadErrorAsync(response, options);

        // Assert
        names.ShouldBe(["exceptionType", "httpStatusCode", "orderId"]);
    }

    // A member cannot pass for what this client stores about the call, as that is in items of their own types (#138).
    [Fact]
    public async Task ToResultAsync_FunctionThatAcceptsEverything_KeepsTheMembersApartFromTheItemsOfThisPackage()
    {
        // Arrange
        const string Body = """
            {
              "debugToken": "abc",
              "innererror": { "code": "Db" },
              "exceptionType": "System.IO.IOException",
              "httpStatusCode": 500,
              "problemStatusCode": 503
            }
            """;

        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, Body);
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add(_ => true);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetMetadata().Keys.ShouldBe(["debugToken", "innererror", "exceptionType", "httpStatusCode", "problemStatusCode"], ignoreOrder: true);
        error.ShouldHaveItem<HttpResponseStatus>().ShouldBe(new HttpResponseStatus(HttpStatusCode.BadRequest, null));
        error.Has<ExceptionInfo>().ShouldBeFalse();
    }

    // The problem details of the developer exception page of ASP.NET Core in Development (measured with .NET 10 on 2026-12-05): the
    // exception member has the stack trace and every header of the request, the credentials of the caller included.
    [Fact]
    public async Task ToResultAsync_DeveloperExceptionPageOfAspNetCore_StoresNoneOfItsInternals()
    {
        // Arrange
        const string Body = """
            {
              "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
              "title": "System.InvalidOperationException",
              "status": 500,
              "detail": "The order cannot be saved.",
              "exception": {
                "details": "System.InvalidOperationException: The order cannot be saved.\n   at Orders.Save() in /src/Orders.cs:line 42",
                "headers": { "Authorization": [ "Bearer secret-token" ], "Cookie": [ "session=abc" ] },
                "path": "/orders/7",
                "endpoint": "HTTP: GET /orders/{id}",
                "routeValues": { "id": "7" }
              },
              "traceId": "00-a9c8a77ec4873b65652ab04389e1ccbe-350446313c728896-02"
            }
            """;

        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.InternalServerError, Body);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.GetMetadata().Keys.ShouldBe(["traceId"]);
        error.Title.ShouldBe("System.InvalidOperationException");
        error.Detail.ShouldBe("The order cannot be saved.");
    }

    // A name that is not valid is dropped, also when every member is accepted: a reserved member in another case, white space at the
    // ends, or a blank key.
    [Theory]
    [InlineData("""{"Type":"x"}""")]
    [InlineData("""{"TITLE":"x"}""")]
    [InlineData("""{"Status":400}""")]
    [InlineData("""{"Detail":"x"}""")]
    [InlineData("""{"Instance":"x"}""")]
    [InlineData("""{"ERRORS":[]}""")]
    [InlineData("""{"DetailTemplated":{}}""")]
    [InlineData("""{" traceId":"x"}""")]
    [InlineData("""{"traceId ":"x"}""")]
    [InlineData("""{"":"x"}""")]
    [InlineData("""{"   ":"x"}""")]
    public async Task ToResultAsync_ExtensionMemberWithANameThatIsNotValid_IsDropped(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body);
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add(_ => true);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetMetadata().ShouldBeEmpty();
        error.Has<HttpResponseStatus>().ShouldBeTrue();
    }

    // The keys of the metadata are compared ignoring case (so are the lookups of Keys): the last member is kept, with its spelling.
    [Fact]
    public async Task ToResultAsync_ExtensionMembersThatDifferOnlyInCase_KeepTheLastOne()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"traceId":"first","TraceId":"second"}""");

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.GetMetadata().Keys.ShouldBe(["TraceId"]);
        error.GetMetadata()["TraceId"].ShouldBe("second");
    }

    // ConfigureError runs after the body was read.
    [Fact]
    public async Task ToResultAsync_ConfigureError_ReceivesTheProblemDetails()
    {
        // Arrange
        string? traceId = null;
        var options = new MapleResultHttpClientOptions { ConfigureError = (_, builder) => traceId = builder.Build().GetMetadata()["traceId"] as string };
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"traceId":"abc"}""");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        traceId.ShouldBe("abc");
        error.GetMetadata()["traceId"].ShouldBe("abc");
    }

    #endregion

    #region the length of a text

    [Fact]
    public async Task ToResultAsync_TitleLongerThanTheDefaultLimit_IsCutTo2048Characters()
    {
        // Arrange
        var title = new string('a', 3000);
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, $$"""{"title":"{{title}}"}""");

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Title.ShouldBe(new string('a', 2048));
    }

    // Every text of the body that becomes a part of the error is cut; the identifiers are not.
    [Fact]
    public async Task ToResultAsync_TextsLongerThanTheLimit_AreCut()
    {
        // Arrange
        const string Body = """
            {
              "title": "abcdefgh",
              "detail": "abcdefgh",
              "errors": [
                {
                  "pointer": "/emailAddress",
                  "detail": "abcdefgh",
                  "detailTemplated": { "templateId": "email.required", "params": { "field": "abcdefgh" } }
                }
              ],
              "detailTemplated": { "templateId": "signup.invalid", "params": { "name": "abcdefgh", "count": 123456789 } },
              "traceId": "abcdefgh",
              "account": { "id": "abcdefgh", "tags": [ "abcdefgh", 12345678 ] }
            }
            """;

        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, Body);
        var options = new MapleResultHttpClientOptions { MaxErrorTextLength = 5 };
        options.MetadataFromBody.Add("account");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Title.ShouldBe("abcde");
        error.Detail.ShouldBe("abcde");

        var errorDetail = error.GetErrorDetails().ShouldHaveSingleItem();
        errorDetail.Detail.ShouldBe("abcde");
        errorDetail.PropertyPointer.ShouldBe("/emailAddress");
        errorDetail.DetailTemplated.ShouldNotBeNull();
        errorDetail.DetailTemplated.TemplateId.ShouldBe("email.required");
        errorDetail.DetailTemplated.Parameters.ShouldNotBeNull();
        errorDetail.DetailTemplated.Parameters["field"].ShouldBe("abcde");

        error.DetailTemplated.ShouldNotBeNull();
        error.DetailTemplated.TemplateId.ShouldBe("signup.invalid");
        error.DetailTemplated.Parameters.ShouldNotBeNull();
        error.DetailTemplated.Parameters["name"].ShouldBe("abcde");
        error.DetailTemplated.Parameters["count"].ShouldBe(123456789);

        error.GetMetadata()["traceId"].ShouldBe("abcde");
        var account = error.GetMetadata()["account"].ShouldBeAssignableTo<IReadOnlyDictionary<string, object?>>();
        account.ShouldNotBeNull();
        account["id"].ShouldBe("abcde");
        account["tags"].ShouldBe(new object?[] { "abcde", 12345678L });
    }

    // The object of ASP.NET Core (ValidationProblemDetails): each message is cut, the key is not.
    [Fact]
    public async Task ToResultAsync_MessagesOfTheErrorsObjectLongerThanTheLimit_AreCut()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, """{"errors":{"EmailAddress":["abcdefgh","ab"]}}""");
        var options = new MapleResultHttpClientOptions { MaxErrorTextLength = 5 };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetErrorDetails().ShouldBe([new ErrorDetail("/EmailAddress", "abcde"), new ErrorDetail("/EmailAddress", "ab")]);
    }

    [Fact]
    public async Task ToResultAsync_MaxErrorTextLengthNull_KeepsTheWholeTexts()
    {
        // Arrange
        var text = new string('a', 100_000);
        var body = $$"""{"title":"{{text}}","detail":"{{text}}","traceId":"{{text}}"}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body);
        var options = new MapleResultHttpClientOptions { MaxErrorTextLength = null };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Title.ShouldBe(text);
        error.Detail.ShouldBe(text);
        error.GetMetadata()["traceId"].ShouldBe(text);
    }

    [Theory]
    [InlineData(7, "abcdefg")]
    [InlineData(8, "abcdefgh")]
    [InlineData(9, "abcdefgh")]
    public async Task ToResultAsync_TextAroundTheLimit_IsCutOnlyWhenLonger(int maxLength, string expected)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"detail":"abcdefgh"}""");
        var options = new MapleResultHttpClientOptions { MaxErrorTextLength = maxLength };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Detail.ShouldBe(expected);
    }

    // A cut inside a surrogate pair would leave half a character, which is not valid text.
    [Fact]
    public async Task ToResultAsync_CutInsideASurrogatePair_DropsTheWholePair()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"detail":"ab😀c","traceId":"ab😀c"}""");
        var options = new MapleResultHttpClientOptions { MaxErrorTextLength = 3 };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Detail.ShouldBe("ab");
        error.GetMetadata()["traceId"].ShouldBe("ab");
    }

    [Fact]
    public async Task ToResultAsync_CutLeavesWhiteSpaceAtTheEnd_TrimsIt()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"detail":"abc   def","traceId":"abc   def"}""");
        var options = new MapleResultHttpClientOptions { MaxErrorTextLength = 5 };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Detail.ShouldBe("abc");
        error.GetMetadata()["traceId"].ShouldBe("abc");
    }

    // A text that is not cut is taken as sent, also with white space at its end.
    [Fact]
    public async Task ToResultAsync_TextShorterThanTheLimit_IsNotTrimmed()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"detail":"abc  "}""");
        var options = new MapleResultHttpClientOptions { MaxErrorTextLength = 10 };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Detail.ShouldBe("abc  ");
    }

    [Fact]
    public async Task ToResultAsync_TitleAndDetailBlankAfterTheCut_CountAsMissing()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"title":"   abc","detail":"   abc"}""");
        var options = new MapleResultHttpClientOptions { MaxErrorTextLength = 3 };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Title.ShouldBe("Forbidden");
        error.Detail.ShouldBeNull();
    }

    // JSON allows control characters in a text (escaped); they are kept, e.g., the line break of a detail.
    [Fact]
    public async Task ToResultAsync_ControlCharacters_AreKept()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"detail":"Line 1\nLine 2\u0007","traceId":"a\tb"}""");

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.Detail.ShouldBe("Line 1\nLine 2\u0007");
        error.GetMetadata()["traceId"].ShouldBe("a\tb");
    }

    // The text of the body in the context is the whole body (its size is #54).
    [Fact]
    public async Task ToResultAsync_ContentOfTheContext_IsNotCut()
    {
        // Arrange
        const string Body = """{"title":"abcdefgh"}""";
        string? content = null;
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, Body);
        var options = new MapleResultHttpClientOptions { MaxErrorTextLength = 5, ConfigureError = (context, _) => content = context.Content };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Title.ShouldBe("abcde");
        content.ShouldBe(Body);
    }

    #endregion

    #region the length of the pointers

    // The key is in the body once, and its pointer in the error once per message: 100 pointers of 20,001 characters from a body of about 20 KB.
    [Fact]
    public async Task ToResultAsync_LongKeyWithManyMessages_KeepsThePointersUpToTheDefaultLimit()
    {
        // Arrange
        var key = new string('k', 20_000);
        var messages = string.Join(",", Enumerable.Repeat("\"a\"", 100));
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, $$$"""{"errors":{"{{{key}}}":[{{{messages}}}]}}""");

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        var errorDetails = error.GetErrorDetails();
        errorDetails.Count.ShouldBe(100);
        errorDetails.Count(errorDetail => errorDetail.Detail == "a").ShouldBe(100);
        errorDetails.Count(errorDetail => errorDetail.PropertyPointer == $"/{key}").ShouldBe(52);
        errorDetails.Count(errorDetail => errorDetail.PropertyPointer is null).ShouldBe(48);
    }

    [Theory]
    [InlineData("""{"errors":{"Name":["a","b","c"]}}""")]
    [InlineData("""{"errors":[{"pointer":"/Name","detail":"a"},{"pointer":"/Name","detail":"b"},{"pointer":"/Name","detail":"c"}]}""")]
    public async Task ToResultAsync_PointersLongerThanTheLimit_KeepsTheDetailWithoutAPointer(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, body);
        var options = new MapleResultHttpClientOptions { MaxErrorPointersLength = 14 };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetErrorDetails().ShouldBe([new ErrorDetail("/Name", "a"), new ErrorDetail("/Name", "b"), new ErrorDetail(null, "c")]);
    }

    [Theory]
    [InlineData("""{"errors":{"Name":["a","b","c"]}}""")]
    [InlineData("""{"errors":[{"pointer":"/Name","detail":"a"},{"pointer":"/Name","detail":"b"},{"pointer":"/Name","detail":"c"}]}""")]
    public async Task ToResultAsync_PointersAsLongAsTheLimit_KeepsThemAll(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, body);
        var options = new MapleResultHttpClientOptions { MaxErrorPointersLength = 15 };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetErrorDetails().ShouldBe([new ErrorDetail("/Name", "a"), new ErrorDetail("/Name", "b"), new ErrorDetail("/Name", "c")]);
    }

    [Fact]
    public async Task ToResultAsync_ShorterPointerAfterOneOverTheLimit_IsKeptWhenItFits()
    {
        // Arrange
        const string Body = """{"errors":{"LongName":["a","b"],"Id":["c","d"],"":["e"]}}""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, Body);
        var options = new MapleResultHttpClientOptions { MaxErrorPointersLength = 12 };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetErrorDetails()
            .ShouldBe(
            [
                new ErrorDetail("/LongName", "a"),
                new ErrorDetail(null, "b"),
                new ErrorDetail("/Id", "c"),
                new ErrorDetail(null, "d"),
                new ErrorDetail("", "e")
            ]);
    }

    // Only the pointers that are in the error count.
    [Theory]
    [InlineData("""{"errors":{"LongName":[" ",42],"Name":["a"]}}""")]
    [InlineData("""{"errors":[{"pointer":"LongName","detail":"a"},{"pointer":"/LongName"},{"pointer":"/Name","detail":"a"}]}""")]
    public async Task ToResultAsync_PointersThatAreDropped_AreNotCounted(string body)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, body);
        var options = new MapleResultHttpClientOptions { MaxErrorPointersLength = 5 };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetErrorDetails()[^1].ShouldBe(new ErrorDetail("/Name", "a"));
    }

    [Fact]
    public async Task ToResultAsync_MaxErrorPointersLengthNull_KeepsAllThePointers()
    {
        // Arrange
        var key = new string('k', 20_000);
        var messages = string.Join(",", Enumerable.Repeat("\"a\"", 100));
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, $$$"""{"errors":{"{{{key}}}":[{{{messages}}}]}}""");
        var options = new MapleResultHttpClientOptions { MaxErrorPointersLength = null };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetErrorDetails().Count(errorDetail => errorDetail.PropertyPointer == $"/{key}").ShouldBe(100);
    }

    #endregion

    #region round trip

    // An error written in the format of the core by another service reads back equal, apart from the entries about the response, with
    // the members that the options name; retryable is read on every status code (#147).
    [Fact]
    public async Task ToResultAsync_ErrorWrittenInTheFormatOfTheCore_ReadsBackEqual()
    {
        // Arrange
        var expected = ErrorBuilder
            .Validation(ErrorUri.Tag("tag:example.com,2026:signup.invalid"), "The sign-up data is not valid.")
            .WithDetail("Two fields are not valid.")
            .WithDetailTemplated("signup.invalid", ("count", 2))
            .WithInstanceUri(ErrorUri.Relative("/signup/requests/4815162342"))
            .AddErrorDetail(new ErrorDetail("/email", "The email address is required.", new TemplatedMessage("signup.email.required")))
            .AddErrorDetail(new ErrorDetail("/age", "The age must be at least 18.", new TemplatedMessage("signup.age.min", ("min", 18), ("ratio", 0.5m))))
            .AddErrorDetail(new ErrorDetail(null, "The start date is after the end date."))
            .SetRawMember("traceId", "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00")
            .Set(new Retryable(false))
            .SetRawMember("attempt", 3)
            .SetRawMember("quota", 3000000000L)
            .SetRawMember("reason", null)
            .Build();

        var json = ProblemDetailsWriter.Write(expected);
        using var httpClient = CreateHttpClient(HttpStatusCode.BadRequest, json);
        using var response = await httpClient.GetAsync("https://api.example.com/signup", CancellationToken);
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add("attempt", "quota", "reason");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        var errorWithoutTheStatusCode = error.Without<HttpResponseStatus>();
        errorWithoutTheStatusCode.ShouldBe(expected);
    }

    // The example of docs/problem-details.md of the core.
    [Fact]
    public async Task ToResultAsync_ExampleOfTheCore_ReadsTheError()
    {
        // Arrange
        const string Body = """
            {
              "type": "https://exampleapp.com/docs/errors/signup/validation",
              "title": "The sign-up data is not valid.",
              "status": 400,
              "detail": "Two fields are not valid.",
              "instance": "/signup/requests/4815162342",
              "errors": [
                {
                  "pointer": "/email",
                  "detail": "The email address is required.",
                  "detailTemplated": { "templateId": "signup.email.required" }
                },
                {
                  "pointer": "/age",
                  "detail": "The age must be at least 18.",
                  "detailTemplated": { "templateId": "signup.age.min", "params": { "min": 18 } }
                }
              ],
              "retryable": false
            }
            """;

        var expected = ErrorBuilder
            .Validation(ErrorUri.Locator("https://exampleapp.com/docs/errors/signup/validation"), "The sign-up data is not valid.")
            .WithDetail("Two fields are not valid.")
            .WithInstanceUri(ErrorUri.Relative("/signup/requests/4815162342"))
            .AddErrorDetail(new ErrorDetail("/email", "The email address is required.", new TemplatedMessage("signup.email.required")))
            .AddErrorDetail(new ErrorDetail("/age", "The age must be at least 18.", new TemplatedMessage("signup.age.min", ("min", 18))))
            .Set(new HttpResponseStatus(HttpStatusCode.BadRequest, null))
            .Set(new Retryable(false))
            .Build();

        using var httpClient = CreateHttpClient(HttpStatusCode.BadRequest, Body);
        using var response = await httpClient.GetAsync("https://exampleapp.com/signup", CancellationToken);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.ShouldBe(expected);
    }

    // The example of the errors member of RFC 9457 (section 3), word for word: the pointers in the URI fragment form are kept as written.
    [Fact]
    public async Task ToResultAsync_ExampleOfRfc9457_ReadsTheError()
    {
        // Arrange
        const string RequestBody = """
            {
              "age": 42.3,
              "profile": {
                "color": "yellow"
              }
            }
            """;

        const string Body = """
            {
             "type": "https://example.net/validation-error",
             "title": "Your request is not valid.",
             "errors": [
                         {
                           "detail": "must be a positive integer",
                           "pointer": "#/age"
                         },
                         {
                           "detail": "must be 'green', 'red' or 'blue'",
                           "pointer": "#/profile/color"
                         }
                      ]
              }
            """;

        var expected = ErrorBuilder
            .Failure(ErrorUri.Locator("https://example.net/validation-error"), "Your request is not valid.")
            .AddErrorDetail(new ErrorDetail("#/age", "must be a positive integer"))
            .AddErrorDetail(new ErrorDetail("#/profile/color", "must be 'green', 'red' or 'blue'"))
            .Set(new HttpResponseStatus(HttpStatusCode.UnprocessableContent, null))
            .Build();

        using var httpClient = CreateHttpClient(HttpStatusCode.UnprocessableContent, Body, "application/problem+json");
        using var requestContent = new StringContent(RequestBody, Encoding.UTF8, MediaTypeNames.Application.Json);
        using var response = await httpClient.PostAsync("https://account.example.com/details", requestContent, CancellationToken);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.ShouldBe(expected);
    }

    // The Body of ValidationProblem() of ASP.NET Core (ValidationProblemDetails).
    [Fact]
    public async Task ToResultAsync_ValidationProblemDetailsOfAspNetCore_ReadsTheError()
    {
        // Arrange
        const string Body = """
            {
              "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
              "title": "One or more validation errors occurred.",
              "status": 400,
              "errors": {
                "Email": [ "The Email field is required." ],
                "Items[0].Quantity": [ "The field Quantity must be between 1 and 100." ]
              },
              "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"
            }
            """;

        var expected = ErrorBuilder
            .Validation(ErrorUri.Locator("https://tools.ietf.org/html/rfc9110#section-15.5.1"), "One or more validation errors occurred.")
            .AddErrorDetail(new ErrorDetail("/Email", "The Email field is required."))
            .AddErrorDetail(new ErrorDetail("/Items/0/Quantity", "The field Quantity must be between 1 and 100."))
            .SetRawMember("traceId", "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00")
            .Set(new HttpResponseStatus(HttpStatusCode.BadRequest, null))
            .Build();

        using var httpClient = CreateHttpClient(HttpStatusCode.BadRequest, Body, "application/problem+json");
        using var response = await httpClient.GetAsync("https://api.example.com/orders", CancellationToken);

        // Act
        var error = await ReadErrorAsync(response);

        // Assert
        error.ShouldBe(expected);
    }

    #endregion

    #region helper methods

    private static System.Net.Http.HttpClient CreateHttpClient(HttpStatusCode statusCode, string body,
        string contentType = "application/problem+json; charset=utf-8")
    {
        var handler = new StaticResponseHandler(() => ResponseFactory.Create(statusCode, body, contentType));
        return new System.Net.Http.HttpClient(handler);
    }

    private static async Task<Error> ReadErrorAsync(HttpResponseMessage response, MapleResultHttpClientOptions? options = null)
    {
        var result = await response.ToResultAsync(options, CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Error.ShouldNotBeNull();

        return result.Error;
    }

    #endregion
}
