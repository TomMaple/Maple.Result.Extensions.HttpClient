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

namespace Maple.Results.Extensions.HttpClient.ProblemDetails;

/// <summary>
///     Limits the total length of the pointers that the error details of one body have.
/// </summary>
/// <param name="maxTotalLength">
///     The greatest total length (<see cref="MapleResultHttpClientOptions.MaxErrorPointersLength" />), or <see langword="null" /> for no limit.
/// </param>
internal sealed class ErrorPointerLimiter(int? maxTotalLength)
{
    #region fields

    private int _totalLength;

    #endregion

    /// <summary>
    ///     Returns the pointer and counts its length, or returns <see langword="null" /> when the total length would exceed the limit; a
    ///     pointer that is not returned is not counted.
    /// </summary>
    /// <param name="pointer">The pointer of an error detail, or <see langword="null" /> if it has none.</param>
    internal string? Limit(string? pointer)
    {
        if (pointer is null
            || maxTotalLength is not { } maxLength)
        {
            return pointer;
        }

        if (pointer.Length > maxLength - _totalLength)
            return null;

        _totalLength += pointer.Length;

        return pointer;
    }
}
