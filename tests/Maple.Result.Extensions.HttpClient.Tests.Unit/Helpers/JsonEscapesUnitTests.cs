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
/// Finds and replaces the escapes of lone surrogates in a JSON text (#143).
/// </summary>
public sealed class JsonEscapesUnitTests
{
    #region HasLoneSurrogate

    [Theory]
    [InlineData(@"""\ud800""")]
    [InlineData(@"""\uDC00""")]
    [InlineData(@"{""a\ud800"":1}")]
    public void HasLoneSurrogate_LoneSurrogate_ReturnsTrue(string json)
    {
        // Act
        var result = JsonEscapes.HasLoneSurrogate(json);

        // Assert
        result.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData(@"{""a"":""b\n""}")]
    [InlineData(@"""\ud83d\ude00""")]
    [InlineData(@"""\\ud800""")]
    public void HasLoneSurrogate_NoLoneSurrogate_ReturnsFalse(string json)
    {
        // Act
        var result = JsonEscapes.HasLoneSurrogate(json);

        // Assert
        result.ShouldBeFalse();
    }

    #endregion

    #region ReplaceLoneSurrogates

    [Theory]
    [InlineData(@"""a\ud800b""", @"""a\ufffdb""")] // a high one before a character
    [InlineData(@"""\ud800""", @"""\ufffd""")] // a high one at the end
    [InlineData(@"""\udc00""", @"""\ufffd""")] // a low one
    [InlineData(@"""\uDBFF\n""", @"""\ufffd\n""")] // the last high one, in upper case, before another escape
    [InlineData(@"""\uDFFF""", @"""\ufffd""")] // the last low one
    [InlineData(@"""\udc00\ud800""", @"""\ufffd\ufffd""")] // a pair in the wrong order
    [InlineData(@"""\ud800\ud800""", @"""\ufffd\ufffd""")] // two high ones
    [InlineData(@"""\ud800\ud83d\ude00""", @"""\ufffd\ud83d\ude00""")] // a high one before a valid pair
    [InlineData(@"""\ud83d\ude00\ude00""", @"""\ud83d\ude00\ufffd""")] // a low one after a valid pair
    [InlineData(@"""\\\ud800""", @"""\\\ufffd""")] // after an escaped backslash
    [InlineData(@"{""\ud800"":[""\udc00""]}", @"{""\ufffd"":[""\ufffd""]}")] // in a name and in a value
    public void ReplaceLoneSurrogates_LoneSurrogate_ReturnsTheReplacementCharacter(string json, string expected)
    {
        // Act
        var result = JsonEscapes.ReplaceLoneSurrogates(json);

        // Assert
        result.ShouldBe(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData(@"{""a"":""b""}")]
    [InlineData(@"""\ud83d\ude00""")] // a valid pair
    [InlineData(@"""\uD83D\uDE00""")]
    [InlineData(@"""\ud7ff\ue000""")] // the characters next to the surrogates
    [InlineData(@"""\\ud800""")] // an escaped backslash, and then text
    [InlineData(@"""\n\t\u00e9\""""")]
    [InlineData(@"""😀""")]
    public void ReplaceLoneSurrogates_NoLoneSurrogate_ReturnsTheSameText(string json)
    {
        // Act
        var result = JsonEscapes.ReplaceLoneSurrogates(json);

        // Assert
        result.ShouldBeSameAs(json);
    }

    // The parser rejects such a text; the replacement must not fail on it.
    [Theory]
    [InlineData(@"\")]
    [InlineData(@"""\u")]
    [InlineData(@"""\ud8")]
    [InlineData(@"""\ud8zz""")]
    [InlineData(@"""\u 800""")]
    public void ReplaceLoneSurrogates_IncompleteEscape_ReturnsTheSameText(string json)
    {
        // Act
        var result = JsonEscapes.ReplaceLoneSurrogates(json);

        // Assert
        result.ShouldBeSameAs(json);
    }

    #endregion
}
