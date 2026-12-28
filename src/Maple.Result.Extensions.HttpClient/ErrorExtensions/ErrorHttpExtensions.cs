// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System;
using System.Net;

namespace Maple.Results.Extensions.HttpClient.ErrorExtensions;

/// <summary>
///     Extension methods of <see cref="Error" /> that read what this package stores about the HTTP response of an error.
/// </summary>
public static class ErrorHttpExtensions
{
    /// <summary>
    ///     The members that read what this package stores about the HTTP response of an <see cref="Error" />.
    /// </summary>
    /// <param name="error">The error.</param>
    extension(Error error)
    {
        /// <summary>
        ///     Gets the HTTP status code of the response that the error was mapped from: the <see cref="HttpResponseStatus.StatusCode" /> of
        ///     its <see cref="HttpResponseStatus" /> item.
        /// </summary>
        /// <param name="statusCode">The status code if the error has one; otherwise, the default value (<c>0</c>).</param>
        /// <returns><see langword="true" /> if the error has a status code; otherwise, <see langword="false" />.</returns>
        /// <remarks>
        ///     An error that was not mapped from a response (e.g., one created by the application) has no status code.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the <paramref name="error" /> is <see langword="null" />.</exception>
        public bool TryGetHttpStatusCode(out HttpStatusCode statusCode)
        {
            ArgumentNullException.ThrowIfNull(error);

            var isFound = error.TryGet<HttpResponseStatus>(out var responseStatus);
            statusCode = responseStatus?.StatusCode ?? default;

            return isFound;
        }
    }
}
