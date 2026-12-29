// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Helpers;

/// <summary>
///     Reads the texts and the names of parsed <i>JSON</i>. One with the escape of a lone surrogate (e.g., <c>\ud800</c> without a low
///     surrogate after it) is not read, and nothing throws.
/// </summary>
/// <remarks>
///     Such an escape is valid <i>JSON</i> but not valid Unicode (<i>RFC 8259</i>, section 8.2). A <see cref="JsonDocument" /> accepts it, and
///     reading, comparing or writing the text or the name throws an <see cref="InvalidOperationException" />. The raw text is checked before,
///     as a body can have any number of them, and catching an exception for each one is slow.
/// </remarks>
internal static class JsonElementReader
{
    #region consts

    // The length of an escape of a character by its code, e.g., \ud800, and of any other one, e.g., \n.
    private const int CodeEscapeLength = 6;
    private const int ShortEscapeLength = 2;

    #endregion

    /// <summary>
    ///     Returns the value of the member of an object, the last one of a name that is repeated; <see langword="null" /> if there is none.
    /// </summary>
    /// <remarks>Unlike <see cref="JsonElement.TryGetProperty(string, out JsonElement)" />, it does not throw for the name of another member.</remarks>
    internal static JsonElement? GetMember(JsonElement element, string name)
    {
        JsonElement? member = null;
        foreach (var property in element.EnumerateObject())
        {
            if (HasName(property, name))
                member = property.Value;
        }

        return member;
    }

    /// <summary>
    ///     Returns the text of a string; <see langword="null" /> if the element is not a string, or has a lone surrogate.
    /// </summary>
    internal static string? GetText(JsonElement element)
    {
        return element.ValueKind != JsonValueKind.String
            || HasLoneSurrogate(element)
                ? null
                : element.GetString();
    }

    /// <summary>
    ///     Whether a text or a name in the element, at any depth, has a lone surrogate.
    /// </summary>
    internal static bool HasLoneSurrogate(JsonElement element)
    {
        var json = JsonMarshal.GetRawUtf8Value(element);
        return HasLoneSurrogate(json);
    }

    /// <summary>
    ///     Whether the member has the name; <see langword="false" /> for a name with a lone surrogate.
    /// </summary>
    internal static bool HasName(JsonProperty property, string name)
    {
        var rawName = JsonMarshal.GetRawUtf8PropertyName(property);

        return !HasLoneSurrogate(rawName)
            && property.NameEquals(name);
    }

    /// <summary>
    ///     Gets the name of the member.
    /// </summary>
    /// <returns><see langword="false" /> if the name has a lone surrogate.</returns>
    internal static bool TryGetName(JsonProperty property, [NotNullWhen(true)] out string? name)
    {
        var rawName = JsonMarshal.GetRawUtf8PropertyName(property);

        name = HasLoneSurrogate(rawName)
            ? null
            : property.Name;

        return name is not null;
    }

    #region helper methods

    /// <summary>
    ///     Whether the text, a part of <i>JSON</i> that is parsed already, has the escape of a lone surrogate.
    /// </summary>
    private static bool HasLoneSurrogate(ReadOnlySpan<byte> json)
    {
        var index = json.IndexOf((byte)'\\');
        while (index >= 0)
        {
            json = json[index..];

            if (!TryReadCodeEscape(json, out var character))
            {
                // Another escape, e.g., \n or \\: a backslash that is escaped does not start the next one.
                json = json[ShortEscapeLength..];
            }
            else
            {
                json = json[CodeEscapeLength..];

                if (char.IsSurrogate(character))
                {
                    var isPair = char.IsHighSurrogate(character)
                        && TryReadCodeEscape(json, out var nextCharacter)
                        && char.IsLowSurrogate(nextCharacter);

                    if (!isPair)
                        return true;

                    json = json[CodeEscapeLength..];
                }
            }

            index = json.IndexOf((byte)'\\');
        }

        return false;
    }

    /// <summary>
    ///     Reads the escape of a character by its code (<c>\u</c> and four hexadecimal digits) at the start of the text.
    /// </summary>
    private static bool TryReadCodeEscape(ReadOnlySpan<byte> json, out char character)
    {
        character = default;

        if (!json.StartsWith(@"\u"u8))
            return false;

        // The parser has checked that the four digits are there.
        var digits = json[ShortEscapeLength..CodeEscapeLength];
        var code = ushort.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        character = (char)code;

        return true;
    }

    #endregion
}
