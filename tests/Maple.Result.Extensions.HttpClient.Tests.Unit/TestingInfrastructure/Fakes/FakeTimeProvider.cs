// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;

/// <summary>
/// A clock that stands still until a test moves it, and counts how often it is read.
/// </summary>
internal sealed class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    private DateTimeOffset _utcNow = utcNow;

    /// <summary>
    /// The number of calls of <see cref="GetUtcNow" />.
    /// </summary>
    public int ReadCount { get; private set; }

    /// <summary>
    /// Moves the clock forward.
    /// </summary>
    public void Advance(TimeSpan time)
    {
        _utcNow += time;
    }

    public override DateTimeOffset GetUtcNow()
    {
        ReadCount++;

        return _utcNow;
    }
}
