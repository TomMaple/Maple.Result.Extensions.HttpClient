// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Http;

namespace Maple.Results.Extensions.HttpClient;

/// <summary>
///     The keys of the <see cref="Error.Metadata" /> entries that this package adds to an error for content that could not be read or
///     deserialized, or for a request without a response (see <see cref="HttpClientErrors" />).
/// </summary>
/// <remarks>
///     <para>
///         The keys and the types of their values are a contract, so they never change: when an error is written as problem details
///         (<i>RFC 9457</i>), each entry is a member of that object, which other services and clients read.
///     </para>
///     <para>
///         The keys that describe an HTTP call are those of the core, shared by the packages that write and read HTTP:
///         <see cref="HttpMetadataKeys.HttpStatusCode" /> on every error mapped from a response, and
///         <see cref="HttpMetadataKeys.HttpRequestError" /> on <see cref="HttpClientErrors.UnreadableContent" /> and
///         <see cref="HttpClientErrors.RequestFailed" />.
///     </para>
/// </remarks>
public static class HttpErrorMetadataKeys
{
    /// <summary>
    ///     <c>exceptionMessage</c>: the message of the exception (a <see cref="string" />), on an error of <see cref="HttpClientErrors" />
    ///     when <see cref="MapleResultHttpClientOptions.IncludeExceptionMessage" /> is set and the message is not empty.
    /// </summary>
    public const string ExceptionMessage = "exceptionMessage";

    /// <summary>
    ///     <c>exceptionType</c>: the full name of the type of the exception (a <see cref="string" />, e.g.,
    ///     <c>System.Text.Json.JsonException</c>), on an error that this package creates for content that could not be read or
    ///     deserialized, or for a request without a response (see <see cref="HttpClientErrors" /> and
    ///     <see cref="HttpResponseMessageTaskExtensions" />).
    /// </summary>
    public const string ExceptionType = "exceptionType";
}
