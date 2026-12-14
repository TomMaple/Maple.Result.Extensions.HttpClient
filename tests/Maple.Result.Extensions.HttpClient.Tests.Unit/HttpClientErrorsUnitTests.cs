// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Http;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit;

public class HttpClientErrorsUnitTests
{
    #region consts

    private const string ConnectionResetMessage = "Unable to read data from the transport connection: Connection reset by peer (orders.internal:443).";
    private const string JsonExceptionMessage = "JSON deserialization for type 'Acme.Internal.OrderDto' was missing required properties including: 'id'.";

    #endregion

    #region Uri

    // The types are part of the wire format: callers and other services recognise an error by them, so a change is a breaking change.
    public static TheoryData<string, ErrorUri, string> TypeUris
        => new()
        {
            {
                nameof(HttpClientErrors.InvalidSuccessContent),
                HttpClientErrors.InvalidSuccessContent.Uri,
                "tag:mapledev.engineer,2026-03-03:errors:result/http-client/invalid-success-content"
            },
            {
                nameof(HttpClientErrors.RequestFailed),
                HttpClientErrors.RequestFailed.Uri,
                "tag:mapledev.engineer,2026-03-03:errors:result/http-client/request-failed"
            },
            {
                nameof(HttpClientErrors.RequestTimedOut),
                HttpClientErrors.RequestTimedOut.Uri,
                "tag:mapledev.engineer,2026-03-03:errors:result/http-client/request-timed-out"
            },
            {
                nameof(HttpClientErrors.UnreadableContent),
                HttpClientErrors.UnreadableContent.Uri,
                "tag:mapledev.engineer,2026-03-03:errors:result/http-client/unreadable-content"
            },
        };

    [Theory]
    [MemberData(nameof(TypeUris))]
    public void Uri_Error_HasExactText(string error, ErrorUri typeUri, string expected)
    {
        // Act & Assert
        typeUri.Value.ShouldBe(expected, error);
    }

    // A tag URI (RFC 4151): ErrorUri.Tag validates the syntax and throws for any other text.
    [Theory]
    [MemberData(nameof(TypeUris))]
    public void Uri_Error_IsTagUri(string error, ErrorUri typeUri, string expected)
    {
        // Act
        var exception = Record.Exception(() => ErrorUri.Tag(expected));

        // Assert
        exception.ShouldBeNull(error);
        ErrorUri.Tag(expected).ShouldBe(typeUri, error);
    }

    // The value parses as the same tag URI, so a type that is read back from problem details equals the property.
    [Theory]
    [MemberData(nameof(TypeUris))]
    public void Uri_Error_EqualsTheParsedValue(string error, ErrorUri typeUri, string expected)
    {
        // Act
        var result = ErrorUri.Parse(expected);

        // Assert
        result.ShouldBe(typeUri, error);
    }

    [Fact]
    public void Uri_ReadTwice_IsTheSameValue()
    {
        // Act
        var first = HttpClientErrors.UnreadableContent.Uri;
        var second = HttpClientErrors.UnreadableContent.Uri;

        // Assert
        second.ShouldBe(first);
    }

    #endregion

    #region Title

    // The title of a type does not change from one occurrence to the next (RFC 9457).
    public static TheoryData<string, string, string> Titles
        => new()
        {
            {
                nameof(HttpClientErrors.InvalidSuccessContent),
                HttpClientErrors.InvalidSuccessContent.Title,
                "The HTTP response content could not be deserialized."
            },
            {
                nameof(HttpClientErrors.RequestFailed),
                HttpClientErrors.RequestFailed.Title,
                "The HTTP request failed without a response."
            },
            {
                nameof(HttpClientErrors.RequestTimedOut),
                HttpClientErrors.RequestTimedOut.Title,
                "The HTTP request timed out."
            },
            {
                nameof(HttpClientErrors.UnreadableContent),
                HttpClientErrors.UnreadableContent.Title,
                "The HTTP response content could not be read."
            },
        };

    [Theory]
    [MemberData(nameof(Titles))]
    public void Title_Error_HasExactText(string error, string title, string expected)
    {
        // Act & Assert
        title.ShouldBe(expected, error);
    }

    // The core rejects a blank title.
    [Theory]
    [MemberData(nameof(Titles))]
    public void Title_Error_IsAcceptedByTheCore(string error, string title, string expected)
    {
        // Act
        var exception = Record.Exception(() => ErrorBuilder.Failure(ErrorUri.None, title));

        // Assert
        exception.ShouldBeNull(error);
        title.ShouldBe(expected);
    }

    #endregion

    #region InvalidSuccessContent.Create

    // A 2xx whose content is not a T: the other side broke its contract, or the type of the caller is wrong. Neither is an expected error
    // that the client of a service could fix (Failure, written as a 422).
    [Fact]
    public void InvalidSuccessContentCreate_JsonException_HasCategoryCritical()
    {
        // Arrange
        var exception = new JsonException(JsonExceptionMessage, "$.id", 0, 20);

        // Act
        var result = HttpClientErrors.InvalidSuccessContent.Create(exception, false).Build();

        // Assert
        result.Category.ShouldBe(ErrorCategory.Critical);
        result.TypeUri.ShouldBe(HttpClientErrors.InvalidSuccessContent.Uri);
        result.Title.ShouldBe(HttpClientErrors.InvalidSuccessContent.Title);
    }

    [Theory]
    [InlineData(HttpClientErrors.InvalidSuccessContent.NoContentDetail)]
    [InlineData(HttpClientErrors.InvalidSuccessContent.NullContentDetail)]
    public void InvalidSuccessContentCreate_Detail_HasCategoryCritical(string detail)
    {
        // Act
        var result = HttpClientErrors.InvalidSuccessContent.Create(detail).Build();

        // Assert
        result.Category.ShouldBe(ErrorCategory.Critical);
        result.Detail.ShouldBe(detail);
    }

    // The message of the exception names the type of the caller and can echo the payload, so the detail is a fixed text with the
    // position, counted from 1 (System.Text.Json counts from 0).
    [Theory]
    [InlineData(0L, 20L, "The content is not valid JSON for the expected type (line 1, byte 21).")]
    [InlineData(2L, 0L, "The content is not valid JSON for the expected type (line 3, byte 1).")]
    public void InvalidSuccessContentCreate_JsonExceptionWithAPosition_HasTheFixedDetailWithThePosition(long lineNumber, long bytePositionInLine,
        string expected)
    {
        // Arrange
        var exception = new JsonException(JsonExceptionMessage, "$.id", lineNumber, bytePositionInLine);

        // Act
        var result = HttpClientErrors.InvalidSuccessContent.Create(exception, false).Build();

        // Assert
        result.Detail.ShouldBe(expected);
    }

    [Fact]
    public void InvalidSuccessContentCreate_JsonExceptionWithoutAPosition_HasTheFixedDetail()
    {
        // Arrange
        var exception = new JsonException(JsonExceptionMessage);

        // Act
        var result = HttpClientErrors.InvalidSuccessContent.Create(exception, false).Build();

        // Assert
        result.Detail.ShouldBe("The content is not valid JSON for the expected type.");
    }

    [Fact]
    public void InvalidSuccessContentCreate_JsonExceptionWithALineButNoBytePosition_HasTheFixedDetail()
    {
        // Arrange
        var exception = new JsonException(JsonExceptionMessage, "$.id", 0, null);

        // Act
        var result = HttpClientErrors.InvalidSuccessContent.Create(exception, false).Build();

        // Assert
        result.Detail.ShouldBe("The content is not valid JSON for the expected type.");
    }

    [Fact]
    public void InvalidSuccessContentCreate_ByDefault_StoresTheTypeButNotTheMessageOfTheException()
    {
        // Arrange
        var exception = new JsonException(JsonExceptionMessage, "$.id", 0, 20);

        // Act
        var result = HttpClientErrors.InvalidSuccessContent.Create(exception, false).Build();

        // Assert
        result.Metadata.Count.ShouldBe(1);
        result.Metadata.Keys.ShouldContain(HttpErrorMetadataKeys.ExceptionType);
        result.Metadata[HttpErrorMetadataKeys.ExceptionType].ShouldBe("System.Text.Json.JsonException");
    }

    [Fact]
    public void InvalidSuccessContentCreate_IncludeExceptionMessage_StoresTheMessageOfTheException()
    {
        // Arrange
        var exception = new JsonException(JsonExceptionMessage, "$.id", 0, 20);

        // Act
        var result = HttpClientErrors.InvalidSuccessContent.Create(exception, true).Build();

        // Assert
        result.Metadata.Count.ShouldBe(2);
        result.Metadata.Keys.ShouldContain(HttpErrorMetadataKeys.ExceptionMessage);
        result.Metadata[HttpErrorMetadataKeys.ExceptionMessage].ShouldBe(JsonExceptionMessage);
        result.Detail.ShouldBe("The content is not valid JSON for the expected type (line 1, byte 21).");
    }

    #endregion

    #region UnreadableContent.Create

    [Fact]
    public void UnreadableContentCreate_Exception_HasCategoryUnavailable()
    {
        // Arrange
        var exception = new IOException(ConnectionResetMessage);

        // Act
        var result = HttpClientErrors.UnreadableContent.Create(exception, false).Build();

        // Assert
        result.Category.ShouldBe(ErrorCategory.Unavailable);
        result.TypeUri.ShouldBe(HttpClientErrors.UnreadableContent.Uri);
        result.Title.ShouldBe(HttpClientErrors.UnreadableContent.Title);
    }

    // The detail is the fixed text of the HttpRequestError, of an HttpIOException or of an HttpRequestException alike.
    public static TheoryData<Exception, string> ExceptionsWithAnHttpRequestError
        => new()
        {
            { new HttpIOException(HttpRequestError.ResponseEnded, ConnectionResetMessage), "The response ended before it was complete." },
            { new HttpRequestException(HttpRequestError.ResponseEnded, ConnectionResetMessage), "The response ended before it was complete." },
            { new HttpRequestException(HttpRequestError.InvalidResponse, ConnectionResetMessage), "The response is not valid HTTP." },
            {
                new HttpRequestException(HttpRequestError.ConfigurationLimitExceeded, ConnectionResetMessage),
                "The response exceeded a limit that is configured for the client."
            },
        };

    [Theory]
    [MemberData(nameof(ExceptionsWithAnHttpRequestError))]
    public void UnreadableContentCreate_ExceptionWithAnHttpRequestError_HasItsFixedDetail(Exception exception, string expected)
    {
        // Act
        var result = HttpClientErrors.UnreadableContent.Create(exception, false).Build();

        // Assert
        result.Detail.ShouldBe(expected);
    }

    // The title says all that is known: the message is not the detail, as it can name the host and the port.
    public static TheoryData<Exception> ExceptionsWithoutAnHttpRequestError
        => new()
        {
            new IOException(ConnectionResetMessage),
            new HttpRequestException(ConnectionResetMessage),
            new HttpIOException(HttpRequestError.Unknown, ConnectionResetMessage),
        };

    [Theory]
    [MemberData(nameof(ExceptionsWithoutAnHttpRequestError))]
    public void UnreadableContentCreate_ExceptionWithoutAnHttpRequestError_HasNoDetail(Exception exception)
    {
        // Act
        var result = HttpClientErrors.UnreadableContent.Create(exception, false).Build();

        // Assert
        result.Detail.ShouldBeNull();
    }

    [Fact]
    public void UnreadableContentCreate_ByDefault_DoesNotStoreTheMessageOfTheException()
    {
        // Arrange
        var exception = new HttpIOException(HttpRequestError.ResponseEnded, ConnectionResetMessage);

        // Act
        var result = HttpClientErrors.UnreadableContent.Create(exception, false).Build();

        // Assert
        result.Metadata.Count.ShouldBe(2);
        result.Metadata.Keys.ShouldContain(HttpErrorMetadataKeys.ExceptionType);
        result.Metadata.Keys.ShouldContain(HttpMetadataKeys.HttpRequestError);
        result.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ExceptionMessage);
    }

    [Fact]
    public void UnreadableContentCreate_IncludeExceptionMessage_StoresTheMessageOfTheException()
    {
        // Arrange
        var exception = new IOException(ConnectionResetMessage);

        // Act
        var result = HttpClientErrors.UnreadableContent.Create(exception, true).Build();

        // Assert
        result.Metadata.Keys.ShouldContain(HttpErrorMetadataKeys.ExceptionMessage);
        result.Metadata[HttpErrorMetadataKeys.ExceptionMessage].ShouldBe(ConnectionResetMessage);
        result.Detail.ShouldBeNull();
    }

    // An empty message says nothing, so it is not stored.
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void UnreadableContentCreate_IncludeExceptionMessageAndABlankMessage_DoesNotStoreTheMessage(string message)
    {
        // Arrange
        var exception = new IOException(message);

        // Act
        var result = HttpClientErrors.UnreadableContent.Create(exception, true).Build();

        // Assert
        result.Metadata.Keys.ShouldNotContain(HttpErrorMetadataKeys.ExceptionMessage);
        result.Metadata.Keys.ShouldContain(HttpErrorMetadataKeys.ExceptionType);
    }

    #endregion
}
