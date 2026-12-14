// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Helpers;
using Maple.Results.Extensions.Resilience.Abstractions;
using Maple.Results.Http;
using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient;

/// <summary>
///     The errors that this package creates itself, when the content of a response cannot be turned into a result or a request ends
///     without a response; each nested class holds the type (<see cref="Error.TypeUri" />) and the title (<see cref="Error.Title" />) of
///     one error.
/// </summary>
/// <remarks>
///     <para>
///         An error mapped from an error response has the type that its body names, or <c>about:blank</c>; these errors are the failures
///         on the side of the client. Compare <see cref="Error.TypeUri" /> with the type of an error to recognise it, e.g.,
///         <c>error.TypeUri == HttpClientErrors.UnreadableContent.Uri</c>.
///     </para>
///     <para>
///         The types are <i>URI Tags</i> (<i>RFC 4151</i>) and a contract, so they never change. The title of a type is the same for
///         every occurrence (<i>RFC 9457</i>, section 3.1.3); what differs is in <see cref="Error.Detail" /> and
///         <see cref="Error.Metadata" />.
///     </para>
///     <para>
///         Like every error that a method of <see cref="HttpResponseMessageExtensions" /> returns for a response, the errors of the content
///         get the entries about the response (<see cref="HttpErrorMetadataKeys" />) and the changes of
///         <see cref="MapleResultHttpClientOptions.ConfigureError" />. The errors of a request without a response
///         (<see cref="RequestFailed" /> and <see cref="RequestTimedOut" />, from the methods of
///         <see cref="HttpResponseMessageTaskExtensions" />) have no response, so they get neither.
///     </para>
/// </remarks>
public static class HttpClientErrors
{
    /// <summary>
    ///     The response has a success status code, but its content is not a value of the expected type (it is empty, the <i>JSON</i> value
    ///     <c>null</c>, or cannot be deserialized).
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The error has the category <see cref="ErrorCategory.Critical" />: the server broke the contract of its <i>API</i>, or the
    ///         expected type is wrong; neither is an expected error that a retry or the client of a service could fix
    ///         (<see cref="ErrorCategory.Failure" />, written as a 422).
    ///     </para>
    ///     <para>
    ///         The detail is a fixed text for each case; for content that cannot be deserialized, it has the position where the reading
    ///         stopped, counted from 1 (e.g., “The content is not valid JSON for the expected type (line 1, byte 21).”). The message of the
    ///         exception is not the detail, as it names the expected type and can repeat a part of the content: it is stored under
    ///         <see cref="HttpErrorMetadataKeys.ExceptionMessage" /> only with
    ///         <see cref="MapleResultHttpClientOptions.IncludeExceptionMessage" />.
    ///     </para>
    ///     <para>
    ///         A <c>ToResultFromJsonAsync&lt;T&gt;</c> method returns it for a response without content and for the <i>JSON</i> value
    ///         <c>null</c> too, as a successful result always has a value. A <c>ToResultFromJsonOrDefaultAsync&lt;T&gt;</c> method reads those as a
    ///         success with the default value of <c>T</c>, and returns it only for content that is not a <c>T</c>.
    ///     </para>
    /// </remarks>
    public static class InvalidSuccessContent
    {
        /// <summary>
        ///     <c>tag:mapledev.engineer,2026-03-03:errors:result/http-client/invalid-success-content</c>, the type of the error.
        /// </summary>
        public static ErrorUri Uri { get; } = ErrorUri.Tag("tag:mapledev.engineer,2026-03-03:errors:result/http-client/invalid-success-content");

        /// <summary>
        ///     “The HTTP response content could not be deserialized.”, the title of the error.
        /// </summary>
        public const string Title = "The HTTP response content could not be deserialized.";

        /// <summary>
        ///     The detail of the error for content that cannot be deserialized, when the position is not known.
        /// </summary>
        internal const string InvalidJsonDetail = "The content is not valid JSON for the expected type.";

        /// <summary>
        ///     The detail of the error for content that cannot be deserialized, with the line ({0}) and the byte in the line ({1}), both
        ///     counted from 1.
        /// </summary>
        internal const string InvalidJsonAtPositionDetail = "The content is not valid JSON for the expected type (line {0}, byte {1}).";

        /// <summary>
        ///     The detail of the error for a response without content.
        /// </summary>
        internal const string NoContentDetail = "The response has no content.";

        /// <summary>
        ///     The detail of the error for the <i>JSON</i> value <c>null</c>.
        /// </summary>
        internal const string NullContentDetail = "The content of the response is the JSON value ‘null’.";

        /// <summary>
        ///     Creates the error of a success response whose content is missing or <c>null</c>.
        /// </summary>
        internal static ErrorBuilder Create(string detail)
        {
            var builder = ErrorBuilder.Critical(Uri, Title);
            return builder.WithDetail(detail);
        }

        /// <summary>
        ///     Creates the error of a success response whose content could not be deserialized.
        /// </summary>
        internal static ErrorBuilder Create(JsonException exception, bool includeExceptionMessage)
        {
            var detail = GetDetail(exception);
            var builder = ErrorBuilder.Critical(Uri, Title);
            builder.WithDetail(detail);

            return builder.WithException(exception, includeExceptionMessage);
        }

        #region helper methods

        /// <summary>
        ///     Returns the fixed detail, with the position of the <paramref name="exception" /> when it has one. <i>System.Text.Json</i>
        ///     counts the line and the byte from 0; the detail counts them from 1, as an editor does.
        /// </summary>
        private static string GetDetail(JsonException exception)
        {
            if (exception.LineNumber is not { } lineNumber
                || exception.BytePositionInLine is not { } bytePositionInLine)
            {
                return InvalidJsonDetail;
            }

            var line = lineNumber + 1;
            var byteInLine = bytePositionInLine + 1;

            return string.Format(CultureInfo.InvariantCulture, InvalidJsonAtPositionDetail, line, byteInLine);
        }

        #endregion
    }

    /// <summary>
    ///     The request ended without a response, with an <see cref="HttpRequestException" /> (e.g., the name of the host could not be
    ///     resolved, or no connection could be established).
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The error has the category <see cref="ErrorCategory.Unavailable" />: the failure is transient, as
    ///         <i>Microsoft.Extensions.Http.Resilience</i> treats every <see cref="HttpRequestException" />. Three kinds that .NET reports
    ///         only for a cause that the same request meets again are not retryable (<see cref="ResilienceMetadataKeys.Retryable" /> is
    ///         <see langword="false" />): <see cref="HttpRequestError.ConfigurationLimitExceeded" />,
    ///         <see cref="HttpRequestError.VersionNegotiationError" /> and <see cref="HttpRequestError.ExtendedConnectNotSupported" />.
    ///     </para>
    ///     <para>
    ///         The detail is a fixed text for the <see cref="HttpRequestError" /> of the exception (e.g., “The name of the host could not be
    ///         resolved.” for <see cref="HttpRequestError.NameResolutionError" />), whose name is stored under
    ///         <see cref="HttpMetadataKeys.HttpRequestError" />; <see cref="HttpRequestError.Unknown" /> gives no detail. The message of the
    ///         exception is not the detail, as it can name the host and the port: it is stored under
    ///         <see cref="HttpErrorMetadataKeys.ExceptionMessage" /> only with
    ///         <see cref="MapleResultHttpClientOptions.IncludeExceptionMessage" />.
    ///     </para>
    ///     <para>
    ///         An <see cref="HttpRequestException" /> with a status code and <see cref="HttpRequestError.Unknown" /> (e.g., of
    ///         <see cref="HttpResponseMessage.EnsureSuccessStatusCode" />) is not this error: the server answered, so it becomes the error of
    ///         that status code.
    ///     </para>
    /// </remarks>
    public static class RequestFailed
    {
        /// <summary>
        ///     <c>tag:mapledev.engineer,2026-03-03:errors:result/http-client/request-failed</c>, the type of the error.
        /// </summary>
        public static ErrorUri Uri { get; } = ErrorUri.Tag("tag:mapledev.engineer,2026-03-03:errors:result/http-client/request-failed");

        /// <summary>
        ///     “The HTTP request failed without a response.”, the title of the error.
        /// </summary>
        public const string Title = "The HTTP request failed without a response.";

        /// <summary>
        ///     Creates the error of a request that failed without a response.
        /// </summary>
        internal static ErrorBuilder Create(HttpRequestException exception, bool includeExceptionMessage)
        {
            var builder = ErrorBuilder.Unavailable(Uri, Title);
            builder.WithException(exception, includeExceptionMessage);

            var requestError = exception.HttpRequestError;
            WithHttpRequestError(builder, requestError);

            return IsMetAgainByARetry(requestError)
                ? builder.WithRetryable(false)
                : builder;
        }

        #region helper methods

        /// <summary>
        ///     Whether .NET reports the <paramref name="requestError" /> only for a cause that the same request meets again: a limit of the
        ///     client, a version of HTTP that the server refuses, or an extended CONNECT that it does not announce.
        /// </summary>
        private static bool IsMetAgainByARetry(HttpRequestError requestError)
        {
            return requestError is HttpRequestError.ConfigurationLimitExceeded
                or HttpRequestError.VersionNegotiationError
                or HttpRequestError.ExtendedConnectNotSupported;
        }

        #endregion
    }

    /// <summary>
    ///     The request ended without a response, with the timeout of the client (<see cref="System.Net.Http.HttpClient.Timeout" />, or
    ///     <see cref="SocketsHttpHandler.ConnectTimeout" />).
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The timeout is recognised as <see cref="System.Net.Http.HttpClient" /> documents it: an
    ///         <see cref="OperationCanceledException" /> whose inner exception is a <see cref="TimeoutException" />. Any other
    ///         cancellation (e.g., of the token of the caller) propagates.
    ///     </para>
    ///     <para>
    ///         The error has the category <see cref="ErrorCategory.Timeout" /> and no detail. The message of the exception (which has the
    ///         value of the timeout) is stored under <see cref="HttpErrorMetadataKeys.ExceptionMessage" /> only with
    ///         <see cref="MapleResultHttpClientOptions.IncludeExceptionMessage" />.
    ///     </para>
    /// </remarks>
    public static class RequestTimedOut
    {
        /// <summary>
        ///     <c>tag:mapledev.engineer,2026-03-03:errors:result/http-client/request-timed-out</c>, the type of the error.
        /// </summary>
        public static ErrorUri Uri { get; } = ErrorUri.Tag("tag:mapledev.engineer,2026-03-03:errors:result/http-client/request-timed-out");

        /// <summary>
        ///     “The HTTP request timed out.”, the title of the error.
        /// </summary>
        public const string Title = "The HTTP request timed out.";

        /// <summary>
        ///     Creates the error of a request that timed out.
        /// </summary>
        internal static ErrorBuilder Create(Exception exception, bool includeExceptionMessage)
        {
            var builder = ErrorBuilder.Timeout(Uri, Title);

            return builder.WithException(exception, includeExceptionMessage);
        }
    }

    /// <summary>
    ///     The status code and the headers of the response arrived, but reading its content failed (e.g., the connection was dropped).
    /// </summary>
    /// <remarks>
    ///     <para>The error has the category <see cref="ErrorCategory.Unavailable" />: the failure is transient.</para>
    ///     <para>
    ///         The detail is a fixed text for the <see cref="HttpRequestError" /> of the exception (e.g., “The response ended before it was
    ///         complete.” for <see cref="HttpRequestError.ResponseEnded" />), whose name is stored under
    ///         <see cref="HttpMetadataKeys.HttpRequestError" />; an exception without one gives no detail. The message of the
    ///         exception is not the detail, as it can name the host and the port: it is stored under
    ///         <see cref="HttpErrorMetadataKeys.ExceptionMessage" /> only with
    ///         <see cref="MapleResultHttpClientOptions.IncludeExceptionMessage" />.
    ///     </para>
    /// </remarks>
    public static class UnreadableContent
    {
        /// <summary>
        ///     <c>tag:mapledev.engineer,2026-03-03:errors:result/http-client/unreadable-content</c>, the type of the error.
        /// </summary>
        public static ErrorUri Uri { get; } = ErrorUri.Tag("tag:mapledev.engineer,2026-03-03:errors:result/http-client/unreadable-content");

        /// <summary>
        ///     “The HTTP response content could not be read.”, the title of the error.
        /// </summary>
        public const string Title = "The HTTP response content could not be read.";

        /// <summary>
        ///     Creates the error of a response whose content could not be read.
        /// </summary>
        internal static ErrorBuilder Create(Exception exception, bool includeExceptionMessage)
        {
            var builder = ErrorBuilder.Unavailable(Uri, Title);
            builder.WithException(exception, includeExceptionMessage);

            var requestError = GetHttpRequestError(exception);

            return requestError is { } value
                ? WithHttpRequestError(builder, value)
                : builder;
        }
    }

    #region helper methods

    private static HttpRequestError? GetHttpRequestError(Exception exception)
    {
        return exception switch
        {
            HttpIOException ioException => ioException.HttpRequestError,
            HttpRequestException requestException => requestException.HttpRequestError,
            _ => null
        };
    }

    /// <summary>
    ///     Stores the fixed detail of the <paramref name="requestError" /> and its name under <see cref="HttpMetadataKeys.HttpRequestError" />;
    ///     nothing for <see cref="HttpRequestError.Unknown" />. A value that is not a member has no detail.
    /// </summary>
    private static ErrorBuilder WithHttpRequestError(ErrorBuilder builder, HttpRequestError requestError)
    {
        if (requestError == HttpRequestError.Unknown)
            return builder;

        var requestErrorName = requestError.ToString();
        var detail = HttpRequestErrorDetails.Get(requestError);

        return builder
            .WithDetail(detail)
            .WithMetadata(HttpMetadataKeys.HttpRequestError, requestErrorName);
    }

    #endregion
}
