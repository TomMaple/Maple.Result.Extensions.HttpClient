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
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;

namespace Maple.Results.Extensions.HttpClient.Helpers;

/// <summary>
///     Reads the value of a header of a response as text that is safe to store: without control characters, trimmed and not longer
///     than a limit.
/// </summary>
/// <remarks>
///     The headers are read without validation (<see cref="HttpHeaders.NonValidated" />): the text is the one that the server sent,
///     also for a header whose format .NET knows and cannot parse, and reading it does not parse the headers of the response.
/// </remarks>
internal static class HeaderValueReader
{
    #region consts

    // RFC 9110, section 5.3: the lines of a field are combined in order, separated by a comma and optional white space.
    private const string LineSeparator = ", ";

    #endregion

    /// <summary>
    ///     Returns the value of the first of the <paramref name="headerNames" /> that has one, or <see langword="null" /> when none
    ///     has. A name is looked up in the headers of the <paramref name="response" /> and then in the headers of its content.
    /// </summary>
    /// <param name="response">The response.</param>
    /// <param name="headerNames">The names of the headers, in the order in which they are looked up.</param>
    /// <param name="maxLength">The greatest length of the value, or <see langword="null" /> for no limit.</param>
    internal static string? Read(HttpResponseMessage response, IReadOnlyList<string> headerNames, int? maxLength)
    {
        var responseHeaders = response.Headers.NonValidated;
        var contentHeaders = response.Content.Headers.NonValidated;

        for (var index = 0; index < headerNames.Count; index++)
        {
            var headerName = headerNames[index];
            var value = ReadValue(responseHeaders, headerName, maxLength)
                        ?? ReadValue(contentHeaders, headerName, maxLength);

            if (value is not null)
                return value;
        }

        return null;
    }

    #region helper methods

    /// <summary>
    ///     Appends the <paramref name="line" /> to the <paramref name="text" />, after a separator when the text has a line already:
    ///     without its control characters and without the white space at its ends. With a <paramref name="maxLength" />, it stops
    ///     when the text is longer than it, so that the cut can tell a text that is longer from one that just fits. A line without a
    ///     value appends nothing.
    /// </summary>
    private static void AppendLine(StringBuilder text, string line, int? maxLength)
    {
        var trimmed = TrimLine(line);
        if (trimmed.IsEmpty)
            return;

        if (text.Length > 0)
            text.Append(LineSeparator);

        // White space between two other characters is kept; a control character is removed wherever it is.
        foreach (var character in trimmed)
        {
            if (IsLongerThan(text, maxLength))
                return;

            if (!char.IsControl(character))
                text.Append(character);
        }
    }

    /// <summary>
    ///     Returns whether the <paramref name="text" /> is longer than the <paramref name="maxLength" />; never when there is no limit.
    /// </summary>
    private static bool IsLongerThan(StringBuilder text, int? maxLength)
    {
        return maxLength is { } limit && text.Length > limit;
    }

    /// <summary>
    ///     Returns whether the <paramref name="character" /> is removed from the ends of a line: a control character or white space.
    /// </summary>
    private static bool IsTrimCharacter(char character)
    {
        return char.IsControl(character) || char.IsWhiteSpace(character);
    }

    private static string? ReadValue(HttpHeadersNonValidated headers, string headerName, int? maxLength)
    {
        if (!headers.TryGetValues(headerName, out var lines))
            return null;

        var text = new StringBuilder();
        foreach (var line in lines)
        {
            AppendLine(text, line, maxLength);
            if (IsLongerThan(text, maxLength))
                break;
        }

        // The lines are trimmed, so only a cut can leave a high surrogate or white space at the end; TextTruncator removes both.
        var value = TextTruncator.Truncate(text.ToString(), maxLength);

        return value.Length > 0
            ? value
            : null;
    }

    /// <summary>
    ///     Returns the <paramref name="line" /> without the control characters and the white space at its ends, as a part of the same
    ///     text (nothing is copied); it is empty when nothing is left.
    /// </summary>
    private static ReadOnlySpan<char> TrimLine(string line)
    {
        var start = 0;
        while (start < line.Length && IsTrimCharacter(line[start]))
            start++;

        var end = line.Length;
        while (end > start && IsTrimCharacter(line[end - 1]))
            end--;

        var length = end - start;

        return line.AsSpan(start, length);
    }

    #endregion
}
