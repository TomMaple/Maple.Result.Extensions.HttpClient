// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Helpers;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.Helpers;

/// <summary>
/// Cuts a text of an error body to MaxErrorTextLength (#55).
/// </summary>
public class TextCutterUnitTests
{
    #region Cut

    [Theory]
    [InlineData(null)]
    [InlineData(8)]
    [InlineData(9)]
    public void Cut_TextNotLongerThanTheLimit_ReturnsTheSameText(int? maxLength)
    {
        // Arrange
        const string Text = "abc def ";

        // Act
        var result = TextCutter.Cut(Text, maxLength);

        // Assert
        result.ShouldBeSameAs(Text);
    }

    [Theory]
    [InlineData(1, "a")]
    [InlineData(3, "abc")]
    [InlineData(7, "abc def")]
    public void Cut_TextLongerThanTheLimit_ReturnsItsStart(int maxLength, string expected)
    {
        // Act
        var result = TextCutter.Cut("abc defgh", maxLength);

        // Assert
        result.ShouldBe(expected);
    }

    [Theory]
    [InlineData(4, "abc")]
    [InlineData(6, "abc")]
    public void Cut_CutLeavesWhiteSpaceAtTheEnd_TrimsIt(int maxLength, string expected)
    {
        // Act
        var result = TextCutter.Cut("abc   def", maxLength);

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void Cut_CutInsideASurrogatePair_DropsTheHighSurrogate()
    {
        // Act
        var result = TextCutter.Cut("ab😀c", 3);

        // Assert
        result.ShouldBe("ab");
    }

    [Fact]
    public void Cut_CutAfterASurrogatePair_KeepsThePair()
    {
        // Act
        var result = TextCutter.Cut("ab😀c", 4);

        // Assert
        result.ShouldBe("ab😀");
    }

    [Theory]
    [InlineData("   abc", 3)]
    [InlineData("😀", 1)]
    public void Cut_NothingLeftAfterTheCut_ReturnsAnEmptyText(string text, int maxLength)
    {
        // Act
        var result = TextCutter.Cut(text, maxLength);

        // Assert
        result.ShouldBeEmpty();
    }

    // Control characters are not white space that is trimmed, except those that are white space (e.g., a line break).
    [Fact]
    public void Cut_ControlCharacterBeforeTheCut_IsKept()
    {
        // Act
        var result = TextCutter.Cut("ab\u0007cd", 3);

        // Assert
        result.ShouldBe("ab\u0007");
    }

    #endregion
}
