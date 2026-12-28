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
using System.Buffers;

namespace Maple.Results.Extensions.HttpClient.Headers;

/// <summary>
///     Reads a duration in the format of <c>time.ParseDuration</c> of Go (<see cref="RateLimitResetFormat.GoDuration" />), e.g.,
///     <c>6m0s</c> of the <c>x-ratelimit-reset-tokens</c> header of OpenAI.
/// </summary>
/// <remarks>
///     The rules of Go (<c>src/time/format.go</c>): a sequence of numbers with a fraction or without, each followed by its unit
///     (<c>ns</c>, <c>us</c>, <c>µs</c>, <c>μs</c>, <c>ms</c>, <c>s</c>, <c>m</c>, <c>h</c>), or <c>0</c> alone. Go also reads a sign
///     before the first number; a reset is never negative, so a sign is refused. The sum is exact, and a part of a tick is rounded up
///     once, at the end.
/// </remarks>
internal static class GoDurationReader
{
    #region consts

    private static readonly SearchValues<char> NumberCharacters = SearchValues.Create(".0123456789");

    #endregion

    /// <summary>
    ///     Reads the duration.
    /// </summary>
    /// <param name="text">The text, without white space at its ends.</param>
    /// <returns>
    ///     The duration, or <see langword="null" /> if the text is not one, or the duration is longer than a <see cref="TimeSpan" />.
    /// </returns>
    internal static TimeSpan? Read(ReadOnlySpan<char> text)
    {
        // The only number without a unit.
        if (text is "0")
            return TimeSpan.Zero;

        if (text.IsEmpty)
            return null;

        var totalTicks = 0m;
        while (!text.IsEmpty)
        {
            // A number needs a unit after it: -1 is a number at the end, 0 a unit without a number (also a sign).
            var numberLength = text.IndexOfAnyExcept(NumberCharacters);
            if (numberLength <= 0)
                return null;

            var numberText = text[..numberLength];
            if (!HeaderNumberReader.TryRead(numberText, out var number))
                return null;

            text = text[numberLength..];
            var unitLength = text.IndexOfAny(NumberCharacters);
            if (unitLength < 0)
                unitLength = text.Length;

            var unit = text[..unitLength];
            if (GetTicksPerUnit(unit) is not { } ticksPerUnit
                || number > TimeSpan.MaxValue.Ticks / ticksPerUnit)
            {
                return null;
            }

            totalTicks += number * ticksPerUnit;
            if (totalTicks > TimeSpan.MaxValue.Ticks)
                return null;

            text = text[unitLength..];
        }

        // At most TimeSpan.MaxValue.Ticks, a whole number, and so is its ceiling.
        var totalTicksRoundedUp = (long)decimal.Ceiling(totalTicks);

        return TimeSpan.FromTicks(totalTicksRoundedUp);
    }

    #region helper methods

    /// <summary>
    ///     Returns the ticks of a unit of Go, or <see langword="null" /> for one that Go does not know (the units are case-sensitive).
    /// </summary>
    private static decimal? GetTicksPerUnit(ReadOnlySpan<char> unit)
    {
        return unit switch
        {
            "ns" => 0.01m,
            "us" or "µs" or "μs" => TimeSpan.TicksPerMicrosecond,
            "ms" => TimeSpan.TicksPerMillisecond,
            "s" => TimeSpan.TicksPerSecond,
            "m" => TimeSpan.TicksPerMinute,
            "h" => TimeSpan.TicksPerHour,
            _ => null
        };
    }

    #endregion
}
