// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.Resilience.Abstractions;

namespace Maple.Results.Extensions.HttpClient.Headers;

/// <summary>
///     Extension methods of <see cref="ErrorBuilder" /> that store the retry hint of the headers of a response (<see cref="RetryHint" />), as
///     the item of the Resilience abstractions (<see cref="RetryAfter" />).
/// </summary>
internal static class ErrorBuilderRetryHintExtensions
{
    /// <summary>
    ///     The members that store the retry hint of a response on an <see cref="ErrorBuilder" />.
    /// </summary>
    /// <param name="builder">The builder of the error.</param>
    extension(ErrorBuilder builder)
    {
        /// <summary>
        ///     Stores the hint of the headers as the retry hint of the error: a delay with when the wait ends, counted from when the
        ///     response was received, or a date. It replaces another hint of the error (e.g., one of the body).
        /// </summary>
        /// <param name="hint">The hint of the headers of the response.</param>
        /// <returns>The same <see cref="ErrorBuilder" /> instance.</returns>
        internal ErrorBuilder WithRetryAfter(RetryHint hint)
        {
            var retryAfter = hint.Delay is { } delay
                ? new RetryAfter(delay, hint.Time)
                : new RetryAfter(hint.Time);

            return builder.Set(retryAfter);
        }
    }
}
