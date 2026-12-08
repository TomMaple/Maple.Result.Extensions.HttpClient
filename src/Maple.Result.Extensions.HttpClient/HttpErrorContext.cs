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
using System.Net.Http;

namespace Maple.Results.Extensions.HttpClient;

/// <summary>
///     What a function that maps or configures an error may need about the response, besides its body read as a type.
/// </summary>
/// <remarks>
///     It is passed to the <c>mapError</c> functions of the <c>ToResultAsync</c> methods of <see cref="HttpResponseMessageExtensions" />
///     and to <see cref="MapleResultHttpClientOptions.ConfigureError" />.
/// </remarks>
public sealed class HttpErrorContext
{
    #region constructors

    /// <summary>
    ///     Initializes a new instance of the <see cref="HttpErrorContext" /> class.
    /// </summary>
    internal HttpErrorContext(HttpResponseMessage response, string content, bool isContentTruncated, ErrorCategory defaultCategory, string defaultTitle)
    {
        Response = response;
        Content = content;
        IsContentTruncated = isContentTruncated;
        DefaultCategory = defaultCategory;
        DefaultTitle = defaultTitle;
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
    ///     It is the result of <see cref="MapleResultHttpClientOptions.MapStatus" />, or of
    ///     <see cref="MapleResultHttpClientOptions.GetDefaultCategory" /> when that function is not set or returns <see langword="null" />.
    ///     A success status code is never passed to the function: for the errors of a response with a success status code (see
    ///     <see cref="HttpClientErrors" />), this is <see cref="ErrorCategory.Failure" />.
    /// </remarks>
    public ErrorCategory DefaultCategory { get; }

    /// <summary>
    ///     Gets the phrase of the status code of the response (e.g., “Not Found”), the title of an error that has no title of its own.
    /// </summary>
    /// <remarks>
    ///     The phrase is the one of <i>RFC 9110</i> and of the HTTP status code registry, not the reason phrase of the response: HTTP/2
    ///     and HTTP/3 have none, and a server can send any text. A status code that is not registered has “Unknown Error”.
    /// </remarks>
    public string DefaultTitle { get; }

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
    public HttpStatusCode StatusCode => Response.StatusCode;
}
