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
/// The item with the exception of an error that the package creates itself (#138). It is internal: no response carries it.
/// </summary>
public sealed class ExceptionInfoUnitTests
{
    [Fact]
    public void Type_Item_IsNotPublic()
    {
        // Arrange
        var sut = new ExceptionInfo("System.IO.IOException", null);

        // Act & Assert
        sut.ShouldNotBeAssignableTo<IPublicErrorExtension>();
    }

    [Fact]
    public void Ctor_NullTypeName_ThrowsArgumentNullException()
    {
        // Act
        var exception = Record.Exception(() => new ExceptionInfo(null!, "The connection was reset."));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("TypeName");
    }

    [Theory]
    [InlineData(null, """{"typeName":"System.IO.IOException"}""")]
    [InlineData("Reset by ‘db’.", """{"typeName":"System.IO.IOException","message":"Reset by ‘db’."}""")]
    public void Write_Item_ReturnsTheTextThatTryReadReads(string? message, string expected)
    {
        // Arrange
        var sut = new ExceptionInfo("System.IO.IOException", message);

        // Act
        var text = sut.Write();
        var isRead = ExceptionInfo.TryRead(text, out var item);

        // Assert
        text.ShouldBe(expected);
        isRead.ShouldBeTrue();
        item.ShouldBe(sut);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("System.IO.IOException")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"typeName":1}""")]
    [InlineData("""{"message":"The connection was reset."}""")]
    [InlineData("""{"typeName":"System.IO.IOException","message":1}""")]
    [InlineData("""{"typeName":"\ud800"}""")]
    [InlineData("""{"typeName":"T","message":"\ud800"}""")]
    public void TryRead_TextThatIsNotAnException_ReturnsFalse(string? value)
    {
        // Act
        var result = ExceptionInfo.TryRead(value, out var item);

        // Assert
        result.ShouldBeFalse();
        item.ShouldBeNull();
    }

    // A string of .NET can hold a lone surrogate itself, which is no JSON text.
    [Fact]
    public void TryRead_LoneSurrogateThatIsNotEscaped_ReturnsFalse()
    {
        // Act
        var result = ExceptionInfo.TryRead("{\"typeName\":\"\ud800\"}", out var item);

        // Assert
        result.ShouldBeFalse();
        item.ShouldBeNull();
    }

    // The name starts as the one of the item, so the parser would compare the damaged part too.
    [Fact]
    public void TryRead_LoneSurrogateInAnUnknownMember_IgnoresTheMember()
    {
        // Act
        var result = ExceptionInfo.TryRead("""{"typeName":"T","type\ud800":1,"version":"\udc00"}""", out var item);

        // Assert
        result.ShouldBeTrue();
        item.ShouldBe(new ExceptionInfo("T", null));
    }
}
