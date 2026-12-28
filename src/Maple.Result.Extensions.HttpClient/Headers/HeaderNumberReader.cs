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
using System;
using System.Globalization;

namespace Maple.Results.Extensions.HttpClient.Headers;

/// <summary>
///     Reads the numbers of the headers of the retry hint, so that <c>retry-after-ms</c>, the resets of
///     <see cref="RateLimitResetFormat.UnixTime" /> and <see cref="RateLimitResetFormat.Seconds" />, and the numbers of a
///     <see cref="RateLimitResetFormat.GoDuration" /> accept and refuse the same text.
/// </summary>
internal static class HeaderNumberReader
{
    /// <summary>
    ///     Converts a number of units to ticks, rounded up: a part of a tick is never dropped, so a hint is never earlier than the server
    ///     said.
    /// </summary>
    /// <param name="value">The number, zero or more.</param>
    /// <param name="ticksPerUnit">
    ///     The ticks of one unit, a power of ten (e.g., <see cref="TimeSpan.TicksPerSecond" />), so that <paramref name="maxTicks" />
    ///     divided by it is exact.
    /// </param>
    /// <param name="maxTicks">The largest number of ticks, e.g., those of <see cref="TimeSpan.MaxValue" />.</param>
    /// <returns>The ticks, or <see langword="null" /> if they are more than <paramref name="maxTicks" />.</returns>
    internal static long? ToTicks(decimal value, long ticksPerUnit, long maxTicks)
    {
        // Checked before the product, which could be larger than a decimal. With an exact quotient, the product is then at most
        // maxTicks, a whole number, and so is its ceiling.
        if (value > (decimal)maxTicks / ticksPerUnit)
            return null;

        return (long)decimal.Ceiling(value * ticksPerUnit);
    }

    /// <summary>
    ///     Reads a number: digits, with a fraction after a <c>.</c> or without (e.g., <c>1500</c>, <c>1500.5</c>, <c>.5</c> or
    ///     <c>5.</c>).
    /// </summary>
    /// <param name="text">The text, without white space at its ends.</param>
    /// <param name="value">The number, zero or more.</param>
    /// <returns>
    ///     <see langword="true" /> if the text is such a number; <see langword="false" /> for anything else, e.g., a sign, an exponent, a
    ///     unit, a group separator, white space, or more digits than a <see cref="decimal" /> holds.
    /// </returns>
    internal static bool TryRead(ReadOnlySpan<char> text, out decimal value)
    {
        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
    }
}
