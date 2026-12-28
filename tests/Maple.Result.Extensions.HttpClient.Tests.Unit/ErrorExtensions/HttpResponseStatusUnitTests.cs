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

/// <summary>
/// The item with the status code of the response of an error (#138). It is internal: no response carries it.
/// </summary>
public sealed class HttpResponseStatusUnitTests
{
    [Fact]
    public void Type_Item_IsNotPublic()
    {
        // Arrange
        var sut = new HttpResponseStatus(HttpStatusCode.NotFound, null);

        // Act & Assert
        sut.ShouldNotBeAssignableTo<IPublicErrorExtension>();
    }

    // The text is a contract with another process that reads the error.
    [Theory]
    [InlineData(HttpStatusCode.NotFound, null, """{"statusCode":404}""")]
    [InlineData(HttpStatusCode.OK, HttpStatusCode.Conflict, """{"statusCode":200,"problemStatusCode":409}""")]
    public void Write_Item_ReturnsTheTextThatTryReadReads(HttpStatusCode statusCode, HttpStatusCode? problemStatusCode, string expected)
    {
        // Arrange
        var sut = new HttpResponseStatus(statusCode, problemStatusCode);

        // Act
        var text = sut.Write();
        var isRead = HttpResponseStatus.TryRead(text, out var item);

        // Assert
        text.ShouldBe(expected);
        isRead.ShouldBeTrue();
        item.ShouldBe(sut);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("404")]
    [InlineData("[]")]
    [InlineData("{")]
    [InlineData("{}")]
    [InlineData("""{"statusCode":"404"}""")]
    [InlineData("""{"statusCode":404.5}""")]
    [InlineData("""{"statusCode":-1}""")]
    [InlineData("""{"statusCode":1000}""")]
    [InlineData("""{"problemStatusCode":409}""")]
    [InlineData("""{"statusCode":200,"problemStatusCode":"409"}""")]
    [InlineData("""{"statusCode":200,"problemStatusCode":1000}""")]
    [InlineData("""{"statusCode":"\ud800"}""")]
    public void TryRead_TextThatIsNotAStatus_ReturnsFalse(string? value)
    {
        // Act
        var result = HttpResponseStatus.TryRead(value, out var item);

        // Assert
        result.ShouldBeFalse();
        item.ShouldBeNull();
    }

    // A string of .NET can hold a lone surrogate itself, which is no JSON text.
    [Fact]
    public void TryRead_LoneSurrogateThatIsNotEscaped_ReturnsFalse()
    {
        // Act
        var result = HttpResponseStatus.TryRead("{\"statusCode\":404,\"x\":\"\ud800\"}", out var item);

        // Assert
        result.ShouldBeFalse();
        item.ShouldBeNull();
    }

    // A later version may write more members.
    [Fact]
    public void TryRead_UnknownMember_IgnoresIt()
    {
        // Act
        var result = HttpResponseStatus.TryRead("""{"statusCode":404,"problemStatusCode":null,"version":"2"}""", out var item);

        // Assert
        result.ShouldBeTrue();
        item.ShouldBe(new HttpResponseStatus(HttpStatusCode.NotFound, null));
    }

    // The name starts as the one of the item, so the parser would compare the damaged part too.
    [Fact]
    public void TryRead_LoneSurrogateInAnUnknownMember_IgnoresTheMember()
    {
        // Act
        var result = HttpResponseStatus.TryRead("""{"statusCode":404,"status\ud800":1,"version":"\udc00"}""", out var item);

        // Assert
        result.ShouldBeTrue();
        item.ShouldBe(new HttpResponseStatus(HttpStatusCode.NotFound, null));
    }
}
