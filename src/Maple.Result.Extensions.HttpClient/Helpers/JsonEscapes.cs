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
using System.Globalization;

namespace Maple.Results.Extensions.HttpClient.Helpers;

/// <summary>
///     Finds the escapes of lone surrogates in a <i>JSON</i> text, e.g., <c>\ud800</c> without a low surrogate after it.
/// </summary>
/// <remarks>
///     Such an escape is valid <i>JSON</i> but not valid Unicode (<i>RFC 8259</i>, section 8.2). <see cref="System.Text.Json" /> parses it, and
///     then throws an <see cref="InvalidOperationException" /> when the text or the name is read, compared or written. The text is therefore
///     checked before it is parsed, so that no reader of its elements has to expect the exception.
/// </remarks>
internal static class JsonEscapes
{
    #region consts

    // The length of an escape of a character by its code, e.g., \ud800.
    private const int CodeEscapeLength = 6;

    private const string ReplacementEscape = @"\ufffd";

    #endregion

    /// <summary>
    ///     Whether the text has the escape of a lone surrogate.
    /// </summary>
    internal static bool HasLoneSurrogate(string json)
    {
        return IndexOfLoneSurrogate(json, 0) >= 0;
    }

    /// <summary>
    ///     Returns the text with the escape of each lone surrogate replaced by the one of <c>U+FFFD</c>, the replacement character.
    /// </summary>
    /// <returns>The same instance when there is no such escape. A text that is not <i>JSON</i> is not <i>JSON</i> afterwards either.</returns>
    internal static string ReplaceLoneSurrogates(string json)
    {
        var index = IndexOfLoneSurrogate(json, 0);
        if (index < 0)
            return json;

        // Both escapes have the same length, so they are replaced in place.
        var characters = json.ToCharArray();
        while (index >= 0)
        {
            ReplacementEscape.CopyTo(0, characters, index, CodeEscapeLength);
            index = IndexOfLoneSurrogate(json, index + CodeEscapeLength);
        }

        return new string(characters);
    }

    #region helper methods

    /// <summary>
    ///     Returns the index of the first escape of a lone surrogate, or -1 if there is none.
    /// </summary>
    /// <param name="json">The text.</param>
    /// <param name="start">Where the search starts: not inside an escape.</param>
    private static int IndexOfLoneSurrogate(string json, int start)
    {
        var index = json.IndexOf('\\', start);
        while (index >= 0)
        {
            var length = CodeEscapeLength;
            if (!TryReadCodeEscape(json, index, out var character))
            {
                // Another escape, e.g., \n or \\: a backslash that is escaped does not start the next one.
                length = 2;
            }
            else if (char.IsSurrogate(character))
            {
                var isPair = char.IsHighSurrogate(character)
                    && TryReadCodeEscape(json, index + CodeEscapeLength, out var nextCharacter)
                    && char.IsLowSurrogate(nextCharacter);

                if (!isPair)
                    return index;

                length = 2 * CodeEscapeLength;
            }

            // A text that ends inside an escape is not JSON; its last escape can be shorter than the length.
            var nextIndex = Math.Min(index + length, json.Length);
            index = json.IndexOf('\\', nextIndex);
        }

        return -1;
    }

    /// <summary>
    ///     Reads the escape of a character by its code (<c>\u</c> and four hexadecimal digits) at the index.
    /// </summary>
    private static bool TryReadCodeEscape(string json, int index, out char character)
    {
        character = default;

        var escape = json.AsSpan(index);
        if (escape.Length < CodeEscapeLength
            || !escape.StartsWith(@"\u"))
        {
            return false;
        }

        var digits = escape[2..CodeEscapeLength];
        if (!ushort.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
            return false;

        character = (char)code;

        return true;
    }

    #endregion
}
