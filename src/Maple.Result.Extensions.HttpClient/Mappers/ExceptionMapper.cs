// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.ErrorExtensions;
using Maple.Results.Extensions.HttpClient.Helpers;
using Maple.Results.Extensions.HttpClient.Options;
using System;
using System.Net;
using System.Net.Http;

namespace Maple.Results.Extensions.HttpClient.Mappers;

/// <summary>
///     Maps the exception of a request that ended without a response: an <see cref="HttpRequestException" /> and the timeout of the
///     client. Every other exception propagates.
/// </summary>
internal static class ExceptionMapper
{
    /// <summary>
    ///     Whether the <paramref name="exception" /> becomes an error: an <see cref="HttpRequestException" />, or an
    ///     <see cref="OperationCanceledException" /> whose inner exception is a <see cref="TimeoutException" />, as
    ///     <see cref="System.Net.Http.HttpClient" /> reports its timeout.
    /// </summary>
    internal static bool CanMap(Exception exception)
    {
        return exception is HttpRequestException or OperationCanceledException { InnerException: TimeoutException };
    }

    /// <summary>
    ///     Returns the error of an exception that <see cref="CanMap" /> accepts, with the options of the argument, else those remembered
    ///     for the exception, else <see cref="MapleResultHttpClientOptions.Default" />.
    /// </summary>
    internal static Error Map(Exception exception, MapleResultHttpClientOptions? options)
    {
        var resolvedOptions = MapleResultHttpClientOptions.Resolve(exception, options);
        var includeExceptionMessage = resolvedOptions.IncludeExceptionMessage;

        var builder = exception switch
        {
            HttpRequestException { HttpRequestError: HttpRequestError.Unknown, StatusCode: { } statusCode } requestException
                => CreateStatusCodeBuilder(requestException, statusCode, resolvedOptions),

            HttpRequestException requestException => HttpClientErrors.RequestFailed.Create(requestException, includeExceptionMessage),

            _ => HttpClientErrors.RequestTimedOut.Create(exception, includeExceptionMessage)
        };

        return builder.Build();
    }

    #region helper methods

    /// <summary>
    ///     The error of a status code that an exception reports (e.g., of <see cref="HttpResponseMessage.EnsureSuccessStatusCode" />): the
    ///     server answered, so it is the error of a response with that status code and no content. There are no headers, so there is no
    ///     retry hint.
    /// </summary>
    private static ErrorBuilder CreateStatusCodeBuilder(HttpRequestException exception, HttpStatusCode statusCode, MapleResultHttpClientOptions options)
    {
        var category = options.GetCategory(statusCode);
        var title = HttpStatusPhrases.Get(statusCode);

        var responseStatus = new HttpResponseStatus(statusCode, null);

        return new ErrorBuilder(category, ErrorUri.None, title)
            .Set(responseStatus)
            .WithException(exception, options.IncludeExceptionMessage);
    }

    #endregion
}
