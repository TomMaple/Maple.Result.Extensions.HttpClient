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
public sealed class StringExtensionsUnitTests
{
    #region Truncate

    [Theory]
    [InlineData(null)]
    [InlineData(8)]
    [InlineData(9)]
    public void Truncate_TextNotLongerThanTheLimit_ReturnsTheSameText(int? maxLength)
    {
        // Arrange
        const string Text = "abc def ";

        // Act
        var result = Text.Truncate(maxLength);

        // Assert
        result.ShouldBeSameAs(Text);
    }

    [Theory]
    [InlineData(1, "a")]
    [InlineData(3, "abc")]
    [InlineData(7, "abc def")]
    public void Truncate_TextLongerThanTheLimit_ReturnsItsStart(int maxLength, string expected)
    {
        // Act
        var result = "abc defgh".Truncate(maxLength);

        // Assert
        result.ShouldBe(expected);
    }

    [Theory]
    [InlineData(4, "abc")]
    [InlineData(6, "abc")]
    public void Truncate_CutLeavesWhiteSpaceAtTheEnd_TrimsIt(int maxLength, string expected)
    {
        // Act
        var result = "abc   def".Truncate(maxLength);

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void Truncate_CutInsideASurrogatePair_DropsTheHighSurrogate()
    {
        // Act
        var result = "ab😀c".Truncate(3);

        // Assert
        result.ShouldBe("ab");
    }

    [Fact]
    public void Truncate_CutAfterASurrogatePair_KeepsThePair()
    {
        // Act
        var result = "ab😀c".Truncate(4);

        // Assert
        result.ShouldBe("ab😀");
    }

    [Theory]
    [InlineData("   abc", 3)]
    [InlineData("😀", 1)]
    public void Truncate_NothingLeftAfterTheCut_ReturnsAnEmptyText(string text, int maxLength)
    {
        // Act
        var result = text.Truncate(maxLength);

        // Assert
        result.ShouldBeEmpty();
    }

    // Control characters are not white space that is trimmed, except those that are white space (e.g., a line break).
    [Fact]
    public void Truncate_ControlCharacterBeforeTheCut_IsKept()
    {
        // Act
        var result = "ab\u0007cd".Truncate(3);

        // Assert
        result.ShouldBe("ab\u0007");
    }

    #endregion
}
