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
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.Helpers;

/// <summary>
/// Reads the texts and the names of parsed JSON; one with the escape of a lone surrogate is not read, and nothing throws (#143).
/// </summary>
public sealed class JsonElementReaderUnitTests
{
    #region GetMember

    [Theory]
    [InlineData("""{"status":1}""")]
    [InlineData("""{"status":2,"status":1}""")] // the last one of a name that is repeated
    [InlineData("""{"stat\u0075s":1}""")] // the name with an escape
    [InlineData("""{"status":1,"stat\ud800":2,"\udc00":3}""")]
    public void GetMember_NameOfAMember_ReturnsItsValue(string json)
    {
        // Arrange
        var element = Parse(json);

        // Act
        var member = JsonElementReader.GetMember(element, "status");

        // Assert
        member.ShouldNotBeNull();
        member.Value.GetInt32().ShouldBe(1);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"Status":1}""")]
    [InlineData("""{"stat\ud800":1}""")]
    public void GetMember_NameOfNoMember_ReturnsNull(string json)
    {
        // Arrange
        var element = Parse(json);

        // Act
        var member = JsonElementReader.GetMember(element, "status");

        // Assert
        member.ShouldBeNull();
    }

    #endregion

    #region GetText

    [Theory]
    [InlineData(@"""""", "")]
    [InlineData(@"""a\n\""b""", "a\n\"b")]
    [InlineData(@"""\ud83d\ude00""", "😀")] // a valid pair
    [InlineData(@"""\uD83D\uDE00""", "😀")]
    [InlineData(@"""\ud7ff\ue000""", "\uD7FF\uE000")] // the characters next to the surrogates
    [InlineData(@"""\\ud800""", @"\ud800")] // an escaped backslash, and then text
    [InlineData(@"""\\\\ud800""", @"\\ud800")]
    public void GetText_ValidText_ReturnsIt(string json, string expected)
    {
        // Arrange
        var element = Parse(json);

        // Act
        var text = JsonElementReader.GetText(element);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory]
    [InlineData(@"""a\ud800b""")] // a high one before a character
    [InlineData(@"""\ud800""")] // a high one at the end
    [InlineData(@"""\udc00""")] // a low one
    [InlineData(@"""\uDBFF\n""")] // the last high one, in upper case, before another escape
    [InlineData(@"""\uDFFF""")] // the last low one
    [InlineData(@"""\ud800\u0041""")] // a high one before the escape of another character
    [InlineData(@"""\udc00\ud800""")] // a pair in the wrong order
    [InlineData(@"""\ud800\ud83d\ude00""")] // a high one before a valid pair
    [InlineData(@"""\ud83d\ude00\ude00""")] // a low one after a valid pair
    [InlineData(@"""\\\ud800""")] // after an escaped backslash
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("{}")]
    public void GetText_LoneSurrogateOrNoText_ReturnsNull(string json)
    {
        // Arrange
        var element = Parse(json);

        // Act
        var text = JsonElementReader.GetText(element);

        // Assert
        text.ShouldBeNull();
    }

    #endregion

    #region HasLoneSurrogate

    [Theory]
    [InlineData(@"""\ud800""", true)]
    [InlineData(@"[1,[""\ud800""]]", true)]
    [InlineData(@"{""a"":{""b"":""\udc00""}}", true)]
    [InlineData(@"{""a"":{""\ud800"":1}}", true)]
    [InlineData(@"{""a\ud83d\ude00"":[""\\ud800"",1,null]}", false)]
    [InlineData("1", false)]
    public void HasLoneSurrogate_Value_LooksAtAnyDepth(string json, bool expected)
    {
        // Arrange
        var element = Parse(json);

        // Act
        var result = JsonElementReader.HasLoneSurrogate(element);

        // Assert
        result.ShouldBe(expected);
    }

    #endregion

    #region TryGetName

    [Fact]
    public void TryGetName_ValidName_ReturnsIt()
    {
        // Arrange
        var property = ParseMember("""{"a\u0062\ud83d\ude00":1}""");

        // Act
        var result = JsonElementReader.TryGetName(property, out var name);

        // Assert
        result.ShouldBeTrue();
        name.ShouldBe("ab😀");
    }

    [Theory]
    [InlineData("""{"\ud800":1}""")]
    [InlineData("""{"a\udc00b":1}""")]
    public void TryGetName_LoneSurrogate_ReturnsFalse(string json)
    {
        // Arrange
        var property = ParseMember(json);

        // Act
        var result = JsonElementReader.TryGetName(property, out var name);

        // Assert
        result.ShouldBeFalse();
        name.ShouldBeNull();
    }

    #endregion

    #region helper methods

    private static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static JsonProperty ParseMember(string json)
    {
        return Parse(json)
            .EnumerateObject()
            .Single();
    }

    #endregion
}
