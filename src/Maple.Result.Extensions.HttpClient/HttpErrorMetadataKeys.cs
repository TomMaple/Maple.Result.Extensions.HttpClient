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
///     deserialized, for a request without a response (see <see cref="HttpClientErrors" />), or for problem details of a response with a
///     success status code (see <see cref="MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError" />).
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

    /// <summary>
    ///     <c>problemStatusCode</c>: the <c>status</c> member of a problem details body (an <see cref="int" />) of a response with a success
    ///     status code, which <see cref="MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError" /> maps to an error.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         It is stored next to <see cref="HttpMetadataKeys.HttpStatusCode" />, which is the success status code that was received: the
    ///         status line says that the request succeeded, and this is the status that the body states (e.g., <c>409</c>). It is stored
    ///         whenever the member is a whole number from 100 to 599, also when it is not an error code, so that a body that contradicts
    ///         itself shows (e.g., <c>200</c>); only a code from 400 to 599 gives the category and decides whether the retry hint is read.
    ///     </para>
    ///     <para>
    ///         An error response has none: its status code decides, and the <c>status</c> member of its body is advisory (<i>RFC 9457</i>,
    ///         section 3.1.2).
    ///     </para>
    /// </remarks>
    public const string ProblemStatusCode = "problemStatusCode";
}
