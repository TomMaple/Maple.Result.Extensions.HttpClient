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

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.ErrorExtensions;

/// <summary>
/// The item with the kind of failure of a request that .NET reports (#138). It is internal: no response carries it.
/// </summary>
public sealed class HttpRequestFailureUnitTests
{
    public static TheoryData<HttpRequestError> RequestErrors => new(Enum.GetValues<HttpRequestError>());

    [Fact]
    public void Type_Item_IsNotPublic()
    {
        // Arrange
        var sut = new HttpRequestFailure(HttpRequestError.ConnectionError);

        // Act & Assert
        sut.ShouldNotBeAssignableTo<IPublicErrorExtension>();
    }

    [Theory]
    [MemberData(nameof(RequestErrors))]
    public void Write_Item_ReturnsTheNameThatTryReadReads(HttpRequestError requestError)
    {
        // Arrange
        var sut = new HttpRequestFailure(requestError);

        // Act
        var text = sut.Write();
        var isRead = HttpRequestFailure.TryRead(text, out var item);

        // Assert
        text.ShouldBe(requestError.ToString());
        isRead.ShouldBeTrue();
        item.ShouldBe(sut);
    }

    // A number is the text of a member that a later version of .NET adds, so it is read.
    [Fact]
    public void Write_ValueThatIsNotAMember_ReturnsTheNumberThatTryReadReads()
    {
        // Arrange
        var sut = new HttpRequestFailure((HttpRequestError)99);

        // Act
        var text = sut.Write();
        var isRead = HttpRequestFailure.TryRead(text, out var item);

        // Assert
        text.ShouldBe("99");
        isRead.ShouldBeTrue();
        item.ShouldBe(sut);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("connectionerror")]
    [InlineData(" ConnectionError")]
    [InlineData("NameResolutionError,ConnectionError")]
    [InlineData("SomethingElse")]
    [InlineData("1")]
    public void TryRead_TextThatIsNotTheWrittenOne_ReturnsFalse(string? value)
    {
        // Act
        var result = HttpRequestFailure.TryRead(value, out var item);

        // Assert
        result.ShouldBeFalse();
        item.ShouldBeNull();
    }
}
