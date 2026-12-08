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

namespace Maple.Results.Extensions.HttpClient.Helpers;

/// <summary>
///     Extension methods of <see cref="ErrorBuilder" /> that store the exception of an error that the package creates itself.
/// </summary>
internal static class ErrorBuilderExceptionExtensions
{
    /// <summary>
    ///     The members that store an exception on an <see cref="ErrorBuilder" />.
    /// </summary>
    /// <param name="builder">The builder of the error.</param>
    extension(ErrorBuilder builder)
    {
        /// <summary>
        ///     Stores the type of the <paramref name="exception" /> under <see cref="HttpErrorMetadataKeys.ExceptionType" />, and its message
        ///     under <see cref="HttpErrorMetadataKeys.ExceptionMessage" /> when <paramref name="includeExceptionMessage" /> is set and the
        ///     message is not blank. The message of an inner exception is not stored.
        /// </summary>
        /// <param name="exception">The exception that the error was created from.</param>
        /// <param name="includeExceptionMessage"><see cref="MapleResultHttpClientOptions.IncludeExceptionMessage" /> of the options.</param>
        /// <returns>The same <see cref="ErrorBuilder" /> instance.</returns>
        internal ErrorBuilder WithException(Exception exception, bool includeExceptionMessage)
        {
            var exceptionType = exception.GetType();
            var exceptionTypeName = exceptionType.ToString();
            builder.WithMetadata(HttpErrorMetadataKeys.ExceptionType, exceptionTypeName);

            var message = exception.Message;
            if (!includeExceptionMessage
                || string.IsNullOrWhiteSpace(message))
            {
                return builder;
            }

            return builder.WithMetadata(HttpErrorMetadataKeys.ExceptionMessage, message);
        }
    }
}
