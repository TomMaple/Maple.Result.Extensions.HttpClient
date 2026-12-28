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

namespace Maple.Results.Extensions.HttpClient;

/// <summary>
///     What a function that maps or configures an error may need about the response, besides its body read as a type.
/// </summary>
/// <remarks>
///     It is passed to the <c>mapError</c> functions of the methods of <see cref="HttpResponseMessageExtensions" /> and to
///     <see cref="MapleResultHttpClientOptions.ConfigureError" />.
/// </remarks>
public sealed class HttpErrorContext
{
    #region constructors

    /// <summary>
    ///     Initializes a new instance of the <see cref="HttpErrorContext" /> class.
    /// </summary>
    internal HttpErrorContext(HttpResponseMessage response, string content, bool isContentTruncated, HttpStatusCode? problemStatusCode,
        ErrorCategory defaultCategory, string defaultTitle)
    {
        Response = response;
        Content = content;
        IsContentTruncated = isContentTruncated;
        ProblemStatusCode = problemStatusCode;
        DefaultCategory = defaultCategory;
        DefaultTitle = defaultTitle;
        ErrorStatusCode = problemStatusCode is { } bodyStatusCode
                          && HttpStatusCodeRanges.IsError(bodyStatusCode)
            ? bodyStatusCode
            : response.StatusCode;
    }

    #endregion

    /// <summary>
    ///     Gets the body of an error response as text, read once.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         It is the raw text, also when it could not be read as the type of the error body. It is empty when the response has no
    ///         body, when reading it failed (<see cref="HttpClientErrors.UnreadableContent" />), and for a response with a success status
    ///         code, whose content is not read as text (<see cref="HttpClientErrors.InvalidSuccessContent" />). Use this text instead of
    ///         reading the content of the <see cref="Response" /> again.
    ///     </para>
    ///     <para>
    ///         A body over <see cref="MapleResultHttpClientOptions.MaxErrorContentSize" /> is read only up to that size: this is then its
    ///         start, without a character that the limit splits, and <see cref="IsContentTruncated" /> is <see langword="true" />.
    ///     </para>
    /// </remarks>
    public string Content { get; }

    /// <summary>
    ///     Gets the category that the status code of the response maps to.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         It is the result of <see cref="MapleResultHttpClientOptions.MapStatus" />, or of
    ///         <see cref="MapleResultHttpClientOptions.GetDefaultCategory" /> when that function is not set or returns
    ///         <see langword="null" />. A success status code is never passed to the function: for the errors of a response with a success
    ///         status code (see <see cref="HttpClientErrors" />), this is <see cref="ErrorCategory.Failure" />.
    ///     </para>
    ///     <para>
    ///         For problem details of a success (<see cref="MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError" />), the
    ///         <see cref="ProblemStatusCode" /> maps instead when it is an error code (400 to 599); otherwise, this is
    ///         <see cref="ErrorCategory.Failure" />.
    ///     </para>
    /// </remarks>
    public ErrorCategory DefaultCategory { get; }

    /// <summary>
    ///     Gets the phrase of the status code of the response (e.g., “Not Found”), the title of an error that has no title of its own.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The phrase is the one of <i>RFC 9110</i> and of the HTTP status code registry, not the reason phrase of the response: HTTP/2
    ///         and HTTP/3 have none, and a server can send any text. A status code that is not registered has “Unknown Error”.
    ///     </para>
    ///     <para>
    ///         For problem details of a success (<see cref="MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError" />), it is the
    ///         phrase of the <see cref="ProblemStatusCode" /> when that is an error code (400 to 599); otherwise, “The response reports a
    ///         problem.”
    ///     </para>
    /// </remarks>
    public string DefaultTitle { get; }

    /// <summary>
    ///     Gets the status code that the error maps from: the <see cref="ProblemStatusCode" /> when it is an error code (400 to 599);
    ///     otherwise, the status code of the response. It decides whether the headers of the retry hint and the <c>retryAfter</c> of the
    ///     body are read.
    /// </summary>
    internal HttpStatusCode ErrorStatusCode { get; }

    /// <summary>
    ///     Gets a value indicating whether the body is longer than <see cref="MapleResultHttpClientOptions.MaxErrorContentSize" />, so that
    ///     <see cref="Content" /> is only its start.
    /// </summary>
    /// <remarks>
    ///     A body that was cut is not parsed: the error is the one of the status code, as for a response without a body, and a
    ///     <c>mapError</c> function gets <see langword="null" /> (or the default value) for the body. Its headers are still read.
    /// </remarks>
    public bool IsContentTruncated { get; }

    /// <summary>
    ///     Gets the <c>status</c> member of problem details of a response with a success status code, which
    ///     <see cref="MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError" /> maps to an error.
    /// </summary>
    /// <value>
    ///     The status code that the body states, when it is a whole number from 100 to 599; otherwise, and for an error response,
    ///     <see langword="null" />.
    /// </value>
    /// <remarks>
    ///     <see cref="StatusCode" /> is still the success status code that was received. The error stores both in its
    ///     <see cref="HttpResponseStatus" /> item; when it is an error code (400 to 599), it gives
    ///     <see cref="DefaultCategory" /> and <see cref="DefaultTitle" />, and the retry hint is read as on an error response.
    /// </remarks>
    public HttpStatusCode? ProblemStatusCode { get; }

    /// <summary>
    ///     Gets the <i>URI</i> of the request of the response, or <see langword="null" /> when the response has no request or the request
    ///     has no <i>URI</i>.
    /// </summary>
    public Uri? RequestUri => Response.RequestMessage?.RequestUri;

    /// <summary>
    ///     Gets the response: its status code, headers, content headers and request.
    /// </summary>
    /// <remarks>The body is in <see cref="Content" />; it has been read already.</remarks>
    public HttpResponseMessage Response { get; }

    /// <summary>
    ///     Gets the status code of the response.
    /// </summary>
    /// <remarks>
    ///     For problem details of a success, it is the success status code that was received; the status that the body states is
    ///     <see cref="ProblemStatusCode" />.
    /// </remarks>
    public HttpStatusCode StatusCode => Response.StatusCode;
}
