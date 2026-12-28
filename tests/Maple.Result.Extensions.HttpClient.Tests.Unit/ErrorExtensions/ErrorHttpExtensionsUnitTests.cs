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
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.ErrorExtensions;

public sealed class ErrorHttpExtensionsUnitTests
{
    #region TryGetHttpStatusCode

    [Fact]
    public void TryGetHttpStatusCode_NullError_ThrowsArgumentNullException()
    {
        // Arrange
        Error error = null!;

        // Act
        var exception = Record.Exception(() => error.TryGetHttpStatusCode(out _));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentNullException>();
        argumentException.ParamName.ShouldBe("error");
    }

    [Fact]
    public void TryGetHttpStatusCode_NoItem_ReturnsFalse()
    {
        // Arrange
        var error = Error.Failure(ErrorUri.None, "Title");

        // Act
        var result = error.TryGetHttpStatusCode(out var statusCode);

        // Assert
        result.ShouldBeFalse();
        statusCode.ShouldBe(default);
    }

    // The status code of the response as it was received, not the one that problem details of a success state.
    [Fact]
    public void TryGetHttpStatusCode_Item_ReturnsTheStatusCodeOfTheResponse()
    {
        // Arrange
        var error = Error
            .Failure(ErrorUri.None, "Title")
            .With(new HttpResponseStatus(HttpStatusCode.OK, HttpStatusCode.Conflict));

        // Act
        var result = error.TryGetHttpStatusCode(out var statusCode);

        // Assert
        result.ShouldBeTrue();
        statusCode.ShouldBe(HttpStatusCode.OK);
    }

    // The item of an error that another process wrote is in its written form until it is asked for.
    [Fact]
    public void TryGetHttpStatusCode_ItemInItsWrittenForm_ReturnsTheStatusCode()
    {
        // Arrange
        var error = ErrorBuilder
            .Failure(ErrorUri.None, "Title")
            .SetUnresolved("Maple.Results.Extensions.HttpClient.ErrorExtensions.HttpResponseStatus", """{"statusCode":404}""")
            .Build();

        // Act
        var result = error.TryGetHttpStatusCode(out var statusCode);

        // Assert
        result.ShouldBeTrue();
        statusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    // A member of a body cannot pass for the status code that this client received (#138).
    [Fact]
    public void TryGetHttpStatusCode_MetadataWithTheFormerKey_ReturnsFalse()
    {
        // Arrange
        var error = Error
            .Failure(ErrorUri.None, "Title")
            .WithMetadata("httpStatusCode", 404);

        // Act
        var result = error.TryGetHttpStatusCode(out _);

        // Assert
        result.ShouldBeFalse();
    }

    #endregion
}
