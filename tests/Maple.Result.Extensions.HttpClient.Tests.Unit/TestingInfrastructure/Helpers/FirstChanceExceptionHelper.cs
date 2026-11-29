// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System.Runtime.ExceptionServices;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;

/// <summary>
/// Counts the exceptions that code throws, also those that it catches itself.
/// </summary>
internal static class FirstChanceExceptionHelper
{
    /// <summary>
    /// Returns the number of exceptions thrown on the current thread while the <paramref name="action" /> runs, caught or not; the
    /// exceptions of other threads (e.g., of tests that run in parallel) are not counted.
    /// </summary>
    internal static int CountThrown(Action action)
    {
        var threadId = Environment.CurrentManagedThreadId;
        var count = 0;

        void OnFirstChanceException(object? sender, FirstChanceExceptionEventArgs e)
        {
            if (Environment.CurrentManagedThreadId == threadId)
                Interlocked.Increment(ref count);
        }

        AppDomain.CurrentDomain.FirstChanceException += OnFirstChanceException;
        try
        {
            action();
        }
        finally
        {
            AppDomain.CurrentDomain.FirstChanceException -= OnFirstChanceException;
        }

        return count;
    }
}
