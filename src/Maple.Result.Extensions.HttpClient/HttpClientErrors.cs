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
using Maple.Results.Http;
using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient;

/// <summary>
///     The errors that this package creates itself, when the content of a response cannot be turned into a result; each nested class
///     holds the type (<see cref="Error.TypeUri" />) and the title (<see cref="Error.Title" />) of one error.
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
///         Like every error that a <c>ToResultAsync</c> method returns, these errors get the entries about the response
///         (<see cref="HttpErrorMetadataKeys" />) and the changes of <see cref="MapleResultHttpClientOptions.ConfigureError" />.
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
    /// </remarks>
    public static class InvalidSuccessContent
    {
        /// <summary>
        ///     <c>tag:mapledev.engineer,2026-03-03:result.httpClient.invalidSuccessContent</c>, the type of the error.
        /// </summary>
        public static ErrorUri Uri { get; } = ErrorUri.Tag("tag:mapledev.engineer,2026-03-03:result.httpClient.invalidSuccessContent");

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

            return WithException(builder, exception, includeExceptionMessage);
        }

        /// <summary>
        ///     Returns the fixed detail, with the position of the <paramref name="exception" /> when it has one. <i>System.Text.Json</i>
        ///     counts the line and the byte from 0; the detail counts them from 1, as an editor does.
        /// </summary>
        private static string GetDetail(JsonException exception)
        {
            if (exception.LineNumber is not { } lineNumber || exception.BytePositionInLine is not { } bytePositionInLine)
                return InvalidJsonDetail;

            var line = lineNumber + 1;
            var byteInLine = bytePositionInLine + 1;

            return string.Format(CultureInfo.InvariantCulture, InvalidJsonAtPositionDetail, line, byteInLine);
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
        ///     <c>tag:mapledev.engineer,2026-03-03:result.httpClient.unreadableContent</c>, the type of the error.
        /// </summary>
        public static ErrorUri Uri { get; } = ErrorUri.Tag("tag:mapledev.engineer,2026-03-03:result.httpClient.unreadableContent");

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
            WithException(builder, exception, includeExceptionMessage);

            var requestError = GetHttpRequestError(exception);
            if (requestError is null or HttpRequestError.Unknown)
                return builder;

            var requestErrorValue = requestError.Value;
            var requestErrorName = requestErrorValue.ToString();
            var detail = HttpRequestErrorDetails.Get(requestErrorValue);

            return builder
                .WithDetail(detail)
                .WithMetadata(HttpMetadataKeys.HttpRequestError, requestErrorName);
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
    ///     Stores the type of the exception in the metadata, and its message too when <paramref name="includeExceptionMessage" /> is set
    ///     and the message is not blank.
    /// </summary>
    private static ErrorBuilder WithException(ErrorBuilder builder, Exception exception, bool includeExceptionMessage)
    {
        var exceptionType = exception.GetType();
        var exceptionTypeName = exceptionType.ToString();
        builder.WithMetadata(HttpErrorMetadataKeys.ExceptionType, exceptionTypeName);

        var message = exception.Message;
        if (!includeExceptionMessage || string.IsNullOrWhiteSpace(message))
            return builder;

        return builder.WithMetadata(HttpErrorMetadataKeys.ExceptionMessage, message);
    }

    #endregion
}
