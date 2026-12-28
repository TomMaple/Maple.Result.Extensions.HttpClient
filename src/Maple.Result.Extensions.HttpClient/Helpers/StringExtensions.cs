// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Options;

namespace Maple.Results.Extensions.HttpClient.Helpers;

/// <summary>
///     Extension methods of <see cref="string" /> that the readers of a response share.
/// </summary>
internal static class StringExtensions
{
    /// <summary>
    ///     The members of a <see cref="string" />.
    /// </summary>
    /// <param name="text">The text.</param>
    extension(string text)
    {
        /// <summary>
        ///     Returns the text, or its start of at most <paramref name="maxLength" /> characters when it is longer: a text of the body of
        ///     an error is cut to <see cref="MapleResultHttpClientOptions.MaxErrorTextLength" />, and the value of a header to
        ///     <see cref="MapleResultHttpClientOptions.MaxHeaderMetadataLength" />.
        /// </summary>
        /// <param name="maxLength">The greatest length, or <see langword="null" /> for no limit.</param>
        /// <returns>The same instance when the text is not cut; otherwise its start, which is empty when only white space is left.</returns>
        /// <remarks>
        ///     A cut does not split a surrogate pair, and the white space that it leaves at the end is trimmed. A text that is not cut is
        ///     returned as it is, with its white space and its control characters.
        /// </remarks>
        internal string Truncate(int? maxLength)
        {
            // A comparison with null is false, and null means no limit.
            if (text.Length > maxLength)
            {
                var length = maxLength.Value;

                // A cut inside a surrogate pair leaves a high surrogate without its low one, which is not valid text.
                if (char.IsHighSurrogate(text[length - 1]))
                    length--;

                while (length > 0
                       && char.IsWhiteSpace(text[length - 1]))
                {
                    length--;
                }

                return text[..length];
            }

            return text;
        }
    }
}
