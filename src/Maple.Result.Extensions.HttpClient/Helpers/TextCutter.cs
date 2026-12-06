// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.HttpClient.Helpers;

/// <summary>
///     Cuts a text of the body of an error to <see cref="MapleResultHttpClientOptions.MaxErrorTextLength" />.
/// </summary>
/// <remarks>
///     The rules are those of a header value (<see cref="MapleResultHttpClientOptions.MaxHeaderMetadataLength" />): a cut does not split
///     a surrogate pair, and the white space that it leaves at the end is trimmed. A text that is not cut is returned as it is, with its
///     white space and its control characters.
/// </remarks>
internal static class TextCutter
{
    /// <summary>
    ///     Returns the <paramref name="text" />, or its start of at most <paramref name="maxLength" /> characters when it is longer.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="maxLength">The greatest length, or <see langword="null" /> for no limit.</param>
    /// <returns>The same instance when the text is not cut; otherwise its start, which is empty when only white space is left.</returns>
    internal static string Cut(string text, int? maxLength)
    {
        if (maxLength is not { } limit || text.Length <= limit)
            return text;

        var length = limit;

        // A cut inside a surrogate pair leaves a high surrogate without its low one, which is not valid text.
        if (char.IsHighSurrogate(text[length - 1]))
            length--;

        while (length > 0 && char.IsWhiteSpace(text[length - 1]))
            length--;

        return text[..length];
    }
}
