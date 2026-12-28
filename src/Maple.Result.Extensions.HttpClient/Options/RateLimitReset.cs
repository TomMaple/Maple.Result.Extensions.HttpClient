// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.HttpClient.Options;

/// <summary>
///     An entry of <see cref="MapleResultHttpClientOptions.RateLimitResets" />: a reset header of a rate limit, its format, and the
///     header that says whether the limit is used up.
/// </summary>
/// <remarks>
///     An entry is created by <see cref="RateLimitResetCollection.Add" />, which checks it, and cannot be changed.
/// </remarks>
public sealed class RateLimitReset
{
    #region constructors

    internal RateLimitReset(string headerName, RateLimitResetFormat format, string? remainingHeaderName)
    {
        HeaderName = headerName;
        Format = format;
        RemainingHeaderName = remainingHeaderName;
    }

    #endregion

    /// <summary>
    ///     Gets the format of the value of the reset header.
    /// </summary>
    public RateLimitResetFormat Format { get; }

    /// <summary>
    ///     Gets the name of the reset header, e.g., <c>x-ratelimit-reset</c>.
    /// </summary>
    public string HeaderName { get; }

    /// <summary>
    ///     Gets the name of the header with what is left of the limit, e.g., <c>x-ratelimit-remaining</c>, or <see langword="null" />.
    /// </summary>
    /// <value>
    ///     The name: the reset counts only when this header has one value that is <c>0</c>. <see langword="null" />: the reset counts on
    ///     every response whose status code is one of <see cref="MapleResultHttpClientOptions.RateLimitResetStatusCodes" />.
    /// </value>
    public string? RemainingHeaderName { get; }
}
