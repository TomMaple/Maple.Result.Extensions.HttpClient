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
using Maple.Results.Http;
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// The headers of a response that the options name become metadata of the error, each under the key of its entry (the rules of #58).
/// </summary>
public class HttpResponseMessageExtensionsHeaderMetadataUnitTests
{
    #region consts

    private const string HeaderName = "X-Request-ID";
    private const string Key = "requestId";
    private const string Value = "8f4a2c1e-0b7d-4e59-9c3a-5d6f7a8b9c0d";

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region which headers

    [Fact]
    public async Task ToResultAsync_HeaderOfAnEntry_StoresItsValueUnderTheKey()
    {
        // Arrange
        using var response = CreateResponse(HeaderName, Value);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(Value);
    }

    // Rule 1 of #58: a header is stored because somebody wrote its name; without an entry, nothing is read.
    [Fact]
    public async Task ToResultAsync_NoEntry_StoresNoHeader()
    {
        // Arrange
        using var response = CreateResponse(HeaderName, Value);
        response.Headers.TryAddWithoutValidation("X-Correlation-ID", "c-1");
        var options = new MapleResultHttpClientOptions();

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Metadata.Keys.ShouldBe([HttpMetadataKeys.HttpStatusCode]);
    }

    [Fact]
    public async Task ToResultAsync_HeaderThatNoEntryNames_IsNotStored()
    {
        // Arrange
        using var response = CreateResponse(HeaderName, Value);
        response.Headers.TryAddWithoutValidation("X-Correlation-ID", "c-1");
        var options = CreateOptions(Key, HeaderName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Metadata.Keys.ShouldBe([HttpMetadataKeys.HttpStatusCode, Key], ignoreOrder: true);
    }

    [Fact]
    public async Task ToResultAsync_HeaderIsMissing_AddsNoEntry()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.InternalServerError);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Metadata.Keys.ShouldNotContain(Key);
    }

    [Theory]
    [InlineData("x-request-id")]
    [InlineData("X-REQUEST-ID")]
    public async Task ToResultAsync_HeaderNameInAnotherCase_StoresItsValue(string headerName)
    {
        // Arrange
        using var response = CreateResponse(HeaderName, Value);
        var options = CreateOptions(Key, headerName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(Value);
    }

    // .NET keeps the headers that describe the content (e.g., Content-Language, Allow) with the content, not with the response.
    [Fact]
    public async Task ToResultAsync_HeaderOfTheContent_StoresItsValue()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, "{}");
        response.Content.Headers.TryAddWithoutValidation("Content-Language", "pl");
        var options = CreateOptions("language", "Content-Language");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>("language", out var value).ShouldBeTrue();
        value.ShouldBe("pl");
    }

    [Fact]
    public async Task ToResultAsync_SameNameInTheResponseAndInItsContent_StoresTheOneOfTheResponse()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, "{}");
        response.Headers.TryAddWithoutValidation("X-Source", "response");
        response.Content.Headers.TryAddWithoutValidation("X-Source", "content");
        var options = CreateOptions("source", "X-Source");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>("source", out var value).ShouldBeTrue();
        value.ShouldBe("response");
    }

    [Fact]
    public async Task ToResultAsync_SeveralEntries_StoresEachUnderItsKey()
    {
        // Arrange
        using var response = CreateResponse(HeaderName, Value);
        response.Headers.TryAddWithoutValidation("X-Correlation-ID", "c-1");
        response.Headers.TryAddWithoutValidation("x-ms-error-code", "ResourceNotFound");
        var options = new MapleResultHttpClientOptions
        {
            MetadataFromHeaders =
            {
                { "requestId", "X-Request-ID", "Request-Id" },
                { "correlationId", "X-Correlation-ID", "Correlation-ID" },
                { "errorCode", "x-ms-error-code" }
            }
        };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>("requestId", out var requestId).ShouldBeTrue();
        requestId.ShouldBe(Value);
        error.TryGetMetadata<string>("correlationId", out var correlationId).ShouldBeTrue();
        correlationId.ShouldBe("c-1");
        error.TryGetMetadata<string>("errorCode", out var errorCode).ShouldBeTrue();
        errorCode.ShouldBe("ResourceNotFound");
    }

    // Trailers arrive after the content and are not part of the headers of a response.
    [Fact]
    public async Task ToResultAsync_NameOnlyInTheTrailers_AddsNoEntry()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.InternalServerError);
        response.TrailingHeaders.TryAddWithoutValidation(HeaderName, Value);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Metadata.Keys.ShouldNotContain(Key);
    }

    // Rule 9 of #58: nothing about the request is stored.
    [Fact]
    public async Task ToResultAsync_NameOnlyInTheRequest_AddsNoEntry()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.example.com/orders");
        request.Headers.TryAddWithoutValidation(HeaderName, Value);
        using var response = ResponseFactory.Create(HttpStatusCode.InternalServerError);
        response.RequestMessage = request;
        var options = CreateOptions(Key, HeaderName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Metadata.Keys.ShouldBe([HttpMetadataKeys.HttpStatusCode]);
    }

    #endregion

    #region several names

    [Fact]
    public async Task ToResultAsync_ResponseHasTwoNamesOfAnEntry_StoresTheFirstInTheOrderOfTheEntry()
    {
        // Arrange
        using var response = CreateResponse("Request-Id", "second");
        response.Headers.TryAddWithoutValidation("X-Request-ID", "first");
        var options = CreateOptions(Key, "X-Request-ID", "Request-Id");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe("first");
    }

    [Fact]
    public async Task ToResultAsync_ResponseHasOnlyALaterNameOfAnEntry_StoresIt()
    {
        // Arrange
        using var response = CreateResponse("x-ms-request-id", "third");
        var options = CreateOptions(Key, "X-Request-ID", "Request-Id", "x-ms-request-id");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe("third");
    }

    // A header without a value has nothing to store, so the next name of the entry is tried.
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\u0001\u007f")]
    public async Task ToResultAsync_FirstNameHasNoValue_StoresTheNextName(string emptyValue)
    {
        // Arrange
        using var response = CreateResponse("X-Request-ID", emptyValue);
        response.Headers.TryAddWithoutValidation("Request-Id", "second");
        var options = CreateOptions(Key, "X-Request-ID", "Request-Id");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe("second");
    }

    // A later name is in the content headers and an earlier one in the headers of the response, and the other way around.
    [Fact]
    public async Task ToResultAsync_FirstNameInTheContentAndSecondInTheResponse_StoresTheFirstName()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, "{}");
        response.Headers.TryAddWithoutValidation("X-Second", "second");
        response.Content.Headers.TryAddWithoutValidation("X-First", "first");
        var options = CreateOptions("value", "X-First", "X-Second");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>("value", out var value).ShouldBeTrue();
        value.ShouldBe("first");
    }

    #endregion

    #region the value is a string

    // Rule 4 of #58: several field lines with one name have the value of all of them, joined with a comma (RFC 9110, section 5.3).
    [Fact]
    public async Task ToResultAsync_SeveralLinesOfAHeader_JoinsThemWithACommaAndASpace()
    {
        // Arrange
        using var response = CreateResponse("X-Served-By", "cache-1");
        response.Headers.TryAddWithoutValidation("X-Served-By", "cache-2");
        response.Headers.TryAddWithoutValidation("X-Served-By", "cache-3");
        var options = CreateOptions("servedBy", "X-Served-By");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>("servedBy", out var value).ShouldBeTrue();
        value.ShouldBe("cache-1, cache-2, cache-3");
    }

    [Fact]
    public async Task ToResultAsync_SeveralLinesAndSomeWithoutAValue_JoinsOnlyTheLinesWithAValue()
    {
        // Arrange
        using var response = CreateResponse("X-Served-By", "cache-1");
        response.Headers.TryAddWithoutValidation("X-Served-By", "  ");
        response.Headers.TryAddWithoutValidation("X-Served-By", " cache-3 ");
        var options = CreateOptions("servedBy", "X-Served-By");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>("servedBy", out var value).ShouldBeTrue();
        value.ShouldBe("cache-1, cache-3");
    }

    // The value is never parsed: a header that looks like a number or a bool is stored as its text.
    [Theory]
    [InlineData("42")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("1.5")]
    [InlineData("\"quoted\"")]
    [InlineData("{\"a\":1}")]
    public async Task ToResultAsync_ValueThatLooksLikeAnotherType_StoresTheText(string headerValue)
    {
        // Arrange
        using var response = CreateResponse("X-Value", headerValue);
        var options = CreateOptions("value", "X-Value");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Metadata.Keys.ShouldContain("value");
        var value = error.Metadata["value"].ShouldBeOfType<string>();
        value.ShouldBe(headerValue);
    }

    // A header with a known format is stored as the server sent it, also when .NET cannot parse it.
    [Fact]
    public async Task ToResultAsync_KnownHeaderWithAValueThatDotNetCannotParse_StoresTheText()
    {
        // Arrange
        using var response = CreateResponse("Age", "not a number");
        var options = CreateOptions("age", "Age");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>("age", out var value).ShouldBeTrue();
        value.ShouldBe("not a number");
    }

    [Fact]
    public async Task ToResultAsync_HeaderThatWasSetThroughItsTypedProperty_StoresItsText()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.MethodNotAllowed);
        response.Content.Headers.Allow.Add("GET");
        response.Content.Headers.Allow.Add("HEAD");
        var options = CreateOptions("allow", "Allow");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>("allow", out var value).ShouldBeTrue();
        value.ShouldBe("GET, HEAD");
    }

    #endregion

    #region the value is not trusted

    // Rule 5 of #58: the metadata is logged, so a value cannot bring a line break or an escape sequence into a log.
    [Theory]
    [InlineData("abc\r\ndef", "abcdef")]
    [InlineData("abc\0def", "abcdef")]
    [InlineData("abc\u001b[31mdef", "abc[31mdef")]
    [InlineData("abc\u007fdef", "abcdef")]
    [InlineData("abc\u0085def", "abcdef")]
    [InlineData("abc\tdef", "abcdef")]
    public async Task ToResultAsync_ValueWithControlCharacters_RemovesThem(string headerValue, string expected)
    {
        // Arrange
        using var response = CreateResponse(HeaderName, headerValue);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(expected);
    }

    [Theory]
    [InlineData("  abc  ", "abc")]
    [InlineData(" abc ", "abc")]
    [InlineData("\t abc \t", "abc")]
    [InlineData("a b  c", "a b  c")]
    public async Task ToResultAsync_ValueWithWhiteSpaceAtTheEnds_TrimsIt(string headerValue, string expected)
    {
        // Arrange
        using var response = CreateResponse(HeaderName, headerValue);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("    ")]
    [InlineData("\r\n\t\0")]
    public async Task ToResultAsync_ValueThatIsEmptyAfterCleaning_AddsNoEntry(string headerValue)
    {
        // Arrange
        using var response = CreateResponse(HeaderName, headerValue);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Metadata.Keys.ShouldNotContain(Key);
    }

    [Fact]
    public async Task ToResultAsync_ValueOfTheDefaultMaximumLength_StoresAllOfIt()
    {
        // Arrange
        var headerValue = new string('a', 1024);
        using var response = CreateResponse(HeaderName, headerValue);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(headerValue);
    }

    [Fact]
    public async Task ToResultAsync_ValueLongerThanTheDefaultMaximumLength_CutsItTo1024Characters()
    {
        // Arrange
        var headerValue = new string('a', 1024) + "bcd";
        using var response = CreateResponse(HeaderName, headerValue);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(new string('a', 1024));
    }

    [Theory]
    [InlineData(1, "a")]
    [InlineData(4, "abcd")]
    [InlineData(10, "abcdefghij")]
    [InlineData(11, "abcdefghij")]
    public async Task ToResultAsync_MaxHeaderMetadataLength_CutsTheValueToIt(int maxLength, string expected)
    {
        // Arrange
        using var response = CreateResponse(HeaderName, "abcdefghij");
        var options = CreateOptions(Key, HeaderName);
        options.MaxHeaderMetadataLength = maxLength;

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(expected);
    }

    [Fact]
    public async Task ToResultAsync_MaxHeaderMetadataLengthNull_StoresTheWholeValue()
    {
        // Arrange
        var value = new string('a', 5000);
        using var response = CreateResponse(HeaderName, value);
        var options = CreateOptions(Key, HeaderName);
        options.MaxHeaderMetadataLength = null;

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var stored).ShouldBeTrue();
        stored.ShouldBe(value);
    }

    // The limit counts what is stored: characters that are removed do not use it up.
    [Fact]
    public async Task ToResultAsync_ControlCharactersAndWhiteSpaceBeforeTheLimit_AreNotCounted()
    {
        // Arrange
        using var response = CreateResponse(HeaderName, "  \0a\0b\0c\0d\0e  ");
        var options = CreateOptions(Key, HeaderName);
        options.MaxHeaderMetadataLength = 4;

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe("abcd");
    }

    [Fact]
    public async Task ToResultAsync_CutLeavesWhiteSpaceAtTheEnd_TrimsIt()
    {
        // Arrange
        using var response = CreateResponse(HeaderName, "abc   def");
        var options = CreateOptions(Key, HeaderName);
        options.MaxHeaderMetadataLength = 5;

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe("abc");
    }

    // The separator of joined lines counts too; white space that a cut leaves at the end is trimmed.
    [Theory]
    [InlineData(3, "abc")]
    [InlineData(4, "abc,")]
    [InlineData(5, "abc,")]
    [InlineData(6, "abc, d")]
    public async Task ToResultAsync_SeveralLinesLongerThanTheLimit_CutsTheJoinedValue(int maxLength, string expected)
    {
        // Arrange
        using var response = CreateResponse(HeaderName, "abc");
        response.Headers.TryAddWithoutValidation(HeaderName, "def");
        var options = CreateOptions(Key, HeaderName);
        options.MaxHeaderMetadataLength = maxLength;

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(expected);
    }

    // A cut in the middle of a surrogate pair would leave text that is not valid Unicode, which a JSON writer rejects or replaces.
    [Fact]
    public async Task ToResultAsync_CutInsideASurrogatePair_DropsThePair()
    {
        // Arrange
        using var response = CreateResponse(HeaderName, "ab\U0001F600cd");
        var options = CreateOptions(Key, HeaderName);
        options.MaxHeaderMetadataLength = 3;

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe("ab");
    }

    [Fact]
    public async Task ToResultAsync_CutAfterASurrogatePair_KeepsThePair()
    {
        // Arrange
        using var response = CreateResponse(HeaderName, "ab\U0001F600cd");
        var options = CreateOptions(Key, HeaderName);
        options.MaxHeaderMetadataLength = 4;

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe("ab\U0001F600");
    }

    // The largest headers that HttpClient accepts by default (MaxResponseHeadersLength, 64 KB).
    [Fact]
    public async Task ToResultAsync_VeryLongValue_StoresOnlyTheLimit()
    {
        // Arrange
        var headerValue = new string('a', 64 * 1024);
        using var response = CreateResponse(HeaderName, headerValue);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldNotBeNull();
        value.Length.ShouldBe(1024);
    }

    #endregion

    #region the header and the body

    // Rule 7 of #58, as Rule 10 of #24 for the retry hint: what the response says in a header wins over a member of its body.
    [Theory]
    [InlineData("requestId")]
    [InlineData("RequestID")]
    [InlineData("REQUESTID")]
    public async Task ToResultAsync_BodyHasAMemberWithTheKeyInAnyCase_KeepsOnlyTheValueOfTheHeader(string member)
    {
        // Arrange
        var body = $$"""{ "title": "Out of stock", "{{member}}": "from the body" }""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, body);
        response.Headers.TryAddWithoutValidation(HeaderName, Value);
        var options = CreateOptions(Key, HeaderName);
        options.MetadataFromBody.Add(Key);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        var keys = error.Metadata.Keys
            .Where(key => key.Equals(Key, StringComparison.OrdinalIgnoreCase))
            .ToList();

        keys.ShouldBe([Key]);
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(Value);
        error.Title.ShouldBe("Out of stock");
    }

    [Fact]
    public async Task ToResultAsync_BodyHasAMemberWithTheKeyAndNoHeader_KeepsTheMemberOfTheBody()
    {
        // Arrange
        const string Body = """{ "requestId": "from the body" }""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, Body);
        var options = CreateOptions(Key, HeaderName);
        options.MetadataFromBody.Add(Key);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe("from the body");
    }

    [Fact]
    public async Task ToResultAsync_BodyHasAMemberWithTheKeyAndAHeaderWithoutAValue_KeepsTheMemberOfTheBody()
    {
        // Arrange
        const string Body = """{ "requestId": "from the body" }""";
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Conflict, Body);
        response.Headers.TryAddWithoutValidation(HeaderName, "  ");
        var options = CreateOptions(Key, HeaderName);
        options.MetadataFromBody.Add(Key);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe("from the body");
    }

    [Fact]
    public async Task ToResultAsync_MapErrorSetsTheKey_KeepsTheValueOfTheHeader()
    {
        // Arrange
        using var response = ResponseFactory.CreateJson(HttpStatusCode.Conflict, """{ "code": "out_of_stock" }""");
        response.Headers.TryAddWithoutValidation(HeaderName, Value);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var result = await response.ToResultAsync<ApiError>((_, _, builder) => builder.WithMetadata(Key, "from the mapper"), options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(Value);
    }

    #endregion

    #region the order of the steps

    // ConfigureError runs last, so it sees the entries of the headers and what it sets is kept.
    [Fact]
    public async Task ToResultAsync_ConfigureErrorSetsTheKey_KeepsTheValueOfConfigureError()
    {
        // Arrange
        using var response = CreateResponse(HeaderName, Value);
        var options = CreateOptions(Key, HeaderName);
        options.ConfigureError = (_, builder) => builder.WithMetadata(Key, "from ConfigureError");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe("from ConfigureError");
    }

    [Fact]
    public async Task ToResultAsync_ConfigureError_SeesTheEntriesOfTheHeaders()
    {
        // Arrange
        using var response = CreateResponse(HeaderName, Value);
        var options = CreateOptions(Key, HeaderName);
        Error? seen = null;
        options.ConfigureError = (_, builder) => seen = builder.Build();

        // Act
        await ReadErrorAsync(response, options);

        // Assert
        seen.ShouldNotBeNull();
        seen.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(Value);
    }

    #endregion

    #region on which errors

    // Rule 8 of #58: every error that is mapped from a response, as httpStatusCode is.
    [Fact]
    public async Task ToResultAsync_BodyThatCannotBeRead_StoresTheHeaderOnUnreadableContent()
    {
        // Arrange
        using var content = new ThrowingHttpContent(new HttpIOException(HttpRequestError.ResponseEnded, "The response ended prematurely."));
        using var response = ResponseFactory.Create(HttpStatusCode.ServiceUnavailable, content);
        response.Headers.TryAddWithoutValidation(HeaderName, Value);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(Value);
    }

    [Fact]
    public async Task ToResultFromJsonAsync_SuccessWithoutContent_StoresTheHeaderOnInvalidSuccessContent()
    {
        // Arrange
        using var response = ResponseFactory.Create(HttpStatusCode.OK);
        response.Headers.TryAddWithoutValidation(HeaderName, Value);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var result = await response.ToResultFromJsonAsync<ApiError>(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TypeUri.ShouldBe(HttpClientErrors.InvalidSuccessContent.Uri);
        result.Error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(Value);
    }

    [Fact]
    public async Task ToResultFromJsonAsync_ErrorResponse_StoresTheHeader()
    {
        // Arrange
        using var response = CreateResponse(HeaderName, Value);
        var options = CreateOptions(Key, HeaderName);

        // Act
        var result = await response.ToResultFromJsonAsync<ApiError>(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(Value);
    }

    [Fact]
    public async Task ToResultAsync_OptionsOfTheRequest_StoresTheHeader()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/orders/1");
        var options = CreateOptions(Key, HeaderName);
        request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, options);
        using var response = CreateResponse(HeaderName, Value);
        response.RequestMessage = request;

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<string>(Key, out var value).ShouldBeTrue();
        value.ShouldBe(Value);
    }

    #endregion

    #region helper methods

    private static MapleResultHttpClientOptions CreateOptions(string key, params string[] headerNames)
    {
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromHeaders.Add(key, headerNames);

        return options;
    }

    /// <summary>
    /// An error response with one header, as given (not validated, as a server may send anything).
    /// </summary>
    private static HttpResponseMessage CreateResponse(string headerName, string headerValue)
    {
        var response = ResponseFactory.Create(HttpStatusCode.InternalServerError);
        response.Headers.TryAddWithoutValidation(headerName, headerValue);

        return response;
    }

    private static async Task<Error> ReadErrorAsync(HttpResponseMessage response, MapleResultHttpClientOptions options)
    {
        var result = await response.ToResultAsync(options, CancellationToken);
        result.Error.ShouldNotBeNull();

        return result.Error;
    }

    #endregion

    #region nested types

    private sealed record ApiError(string? Code);

    #endregion
}
