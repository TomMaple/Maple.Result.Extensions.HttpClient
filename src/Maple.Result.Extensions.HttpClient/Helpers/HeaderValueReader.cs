// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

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
    internal static string? Read(HttpResponseMessage response, IReadOnlyList<string> headerNames, int maxLength)
    {
        var responseHeaders = response.Headers.NonValidated;
        var contentHeaders = response.Content.Headers.NonValidated;

        for (var index = 0; index < headerNames.Count; index++)
        {
            var headerName = headerNames[index];
            var value = ReadValue(responseHeaders, headerName, maxLength) ?? ReadValue(contentHeaders, headerName, maxLength);
            if (value is not null)
                return value;
        }

        return null;
    }

    #region helper methods

    /// <summary>
    ///     Appends the <paramref name="line" /> to the <paramref name="text" />, after a separator when the text has a line already:
    ///     without its control characters and without the white space at its ends. It stops when the text is full; a line without a
    ///     value appends nothing.
    /// </summary>
    private static void AppendLine(StringBuilder text, string line, int maxLength)
    {
        // The length to go back to when the line ends with white space, or has nothing to store.
        var lengthWithoutTrailingWhiteSpace = text.Length;
        var hasText = text.Length > 0;
        var hasStarted = false;

        foreach (var character in line)
        {
            if (char.IsControl(character))
                continue;

            if (char.IsWhiteSpace(character))
            {
                // White space counts only between two other characters, which is known when the next one comes.
                if (hasStarted && text.Length < maxLength)
                    text.Append(character);

                continue;
            }

            if (text.Length >= maxLength)
                return;

            if (!hasStarted)
            {
                hasStarted = true;
                if (hasText)
                    text.Append(LineSeparator);

                if (text.Length >= maxLength)
                    return;
            }

            text.Append(character);
            lengthWithoutTrailingWhiteSpace = text.Length;
        }

        text.Length = lengthWithoutTrailingWhiteSpace;
    }

    private static string? ReadValue(HttpHeadersNonValidated headers, string headerName, int maxLength)
    {
        if (!headers.TryGetValues(headerName, out var lines))
            return null;

        var text = new StringBuilder();
        foreach (var line in lines)
        {
            AppendLine(text, line, maxLength);
            if (text.Length >= maxLength)
                break;
        }

        // The separator of a line can pass the limit by one character.
        if (text.Length > maxLength)
            text.Length = maxLength;

        // A cut inside a surrogate pair leaves a high surrogate without its low one, which is not valid text.
        if (text.Length > 0 && char.IsHighSurrogate(text[^1]))
            text.Length--;

        while (text.Length > 0 && char.IsWhiteSpace(text[^1]))
            text.Length--;

        return text.Length > 0
            ? text.ToString()
            : null;
    }

    #endregion
}
