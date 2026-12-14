// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Content;
using Maple.Results.Extensions.HttpClient.Headers;
using Maple.Results.Extensions.HttpClient.Helpers;
using Maple.Results.Extensions.HttpClient.Mappers;
using Maple.Results.Extensions.HttpClient.ProblemDetails;
using Maple.Results.Http;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Maple.Results.Extensions.HttpClient;

/// <summary>
///     Extension methods that map an <see cref="HttpResponseMessage" /> to a <see cref="Result" /> or a <see cref="Result{T}" />.
/// </summary>
/// <remarks>
///     <para>
///         A response with a success status code is a successful result; any other status code is a failed result whose
///         <see cref="Error" /> has the category of the status code (see <see cref="MapleResultHttpClientOptions.GetDefaultCategory" />). The
///         methods without a <c>mapError</c> function read a problem details body (<i>RFC 9457</i>) into the error; the others give the
///         body to the function.
///     </para>
///     <para>
///         The methods map a response that the caller already has: they do not send a request, and they do not dispose the response.
///         Only a failure of the content becomes an error: content that cannot be read (<see cref="HttpClientErrors.UnreadableContent" />),
///         and content of a successful response that is not a value (<see cref="HttpClientErrors.InvalidSuccessContent" />). A cancellation
///         always stays an <see cref="OperationCanceledException" />. To map a failure before there is a response (e.g., no connection, or
///         the timeout of the client) too, call <c>ToResultAsync</c> on the task of the request (<see cref="HttpResponseMessageTaskExtensions" />).
///     </para>
///     <para>
///         The content is read to its end. The body of an error response and a value read as text are buffered, so the caller can read
///         them again afterwards. A value read as <i>JSON</i> is read from the stream of the content, which is disposed: content that was
///         buffered (the default of <see cref="System.Net.Http.HttpClient" />) can still be read, and content of a request sent with
///         <see cref="HttpCompletionOption.ResponseHeadersRead" /> cannot.
///     </para>
///     <para>
///         The content is read without the captured <see cref="SynchronizationContext" /> (<c>ConfigureAwait(false)</c>), so the
///         functions of the caller (a <c>mapError</c> function, <see cref="MapleResultHttpClientOptions.MapStatus" /> and
///         <see cref="MapleResultHttpClientOptions.ConfigureError" />) may run on a thread-pool thread, also in an application with a user interface
///         (e.g., WPF, Windows Forms, .NET MAUI or Blazor Server). They only build the error: they do not access the elements of a user
///         interface or other state bound to the context. <see cref="ResultConfiguration.ContinueOnCapturedContext" /> does not change
///         this, as it is the default of the delegates of the asynchronous extension methods of <i>Maple.Result</i> (e.g.,
///         <c>ThenAsync</c> or <c>MatchAsync</c>). The code after the <c>await</c> of a <c>ToResultAsync</c> method continues on the
///         context of the caller.
///     </para>
/// </remarks>
public static class HttpResponseMessageExtensions
{
    /// <summary>
    ///     The members that map an <see cref="HttpResponseMessage" /> to a <see cref="Result" /> or a <see cref="Result{T}" />.
    /// </summary>
    /// <param name="response">The response to map; it is not disposed.</param>
    extension(HttpResponseMessage response)
    {
        #region problem details

        /// <summary>
        ///     Maps the response to a <see cref="Result" />: a success for a success status code, otherwise the error of the status code,
        ///     read from a problem details body (<i>RFC 9457</i>) when the response has one.
        /// </summary>
        /// <param name="options">
        ///     The settings of the mapping; when <see langword="null" />, the instance stored on the request of the response under
        ///     <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, or else <see cref="MapleResultHttpClientOptions.Default" />. The instance becomes
        ///     read-only.
        /// </param>
        /// <param name="cancellationToken">The token that cancels the reading of the content.</param>
        /// <returns>
        ///     A task with a successful result for a success status code (the content is not read), or with a failed result for any other
        ///     status code.
        /// </returns>
        /// <remarks>
        ///     <para>
        ///         The error of a status code has the category that <see cref="MapleResultHttpClientOptions.MapStatus" /> or
        ///         <see cref="MapleResultHttpClientOptions.GetDefaultCategory" /> gives, the type <c>about:blank</c> (<see cref="ErrorUri.None" />) and the
        ///         phrase of the status code as its title (e.g., “Not Found”; never the reason phrase of the response).
        ///     </para>
        ///     <para>
        ///         A problem details body changes this error, as <i>Reading problem details</i> of the format of <i>Maple.Result</i>
        ///         describes (<see href="https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#reading-problem-details" />).
        ///         The body is read when its media type is <c>application/json</c> or has the <c>+json</c> suffix (e.g.,
        ///         <c>application/problem+json</c>), or when the response has no <c>Content-Type</c> and the body is a <i>JSON</i> object; any
        ///         other body (e.g., the HTML page of a proxy) is not read, and is never used as the title. Its members are read as follows:
        ///     </para>
        ///     <list type="bullet">
        ///         <item>
        ///             <description>
        ///                 <c>type</c> and <c>instance</c>: read with <see cref="ErrorUri.TryParse" />; a relative reference that does not
        ///                 start with <c>/</c> (e.g., <c>out-of-credit</c>) is resolved against the URI of the request. A missing or invalid
        ///                 <c>type</c> is <c>about:blank</c>, and a missing or invalid <c>instance</c> is none.
        ///             </description>
        ///         </item>
        ///         <item>
        ///             <description>
        ///                 <c>title</c> and <c>detail</c>: as sent; a missing or blank title keeps the phrase of the status code.
        ///             </description>
        ///         </item>
        ///         <item>
        ///             <description>
        ///                 <c>status</c>: not read; the status code of the response decides the category (the member is advisory,
        ///                 <i>RFC 9457</i>, section 3.1.2).
        ///             </description>
        ///         </item>
        ///         <item>
        ///             <description>
        ///                 <c>errors</c>: the array of <i>RFC 9457</i> (an item without a detail is dropped, and an invalid pointer is
        ///                 dropped from its item), or the object of <c>ValidationProblemDetails</c> of ASP.NET Core, whose keys become JSON
        ///                 Pointers (<c>Items[0].Name</c> is <c>/Items/0/Name</c>; see <see cref="MapleResultHttpClientOptions.ErrorKeyNamingPolicy" />).
        ///             </description>
        ///         </item>
        ///         <item>
        ///             <description>
        ///                 <c>detailTemplated</c>: its <c>templateId</c> and <c>params</c>; a template that <see cref="TemplatedMessage" />
        ///                 rejects is dropped as a whole.
        ///             </description>
        ///         </item>
        ///         <item>
        ///             <description>
        ///                 Every other member: an entry of the metadata under its own name, only for <c>traceId</c>, for the retry hint
        ///                 (<c>retryable</c>, <c>retryAfterSeconds</c>, <c>retryAfterDate</c>) on the status codes of
        ///                 <see cref="MapleResultHttpClientOptions.RetryAfterStatusCodes" />, and for a member that
        ///                 <see cref="MapleResultHttpClientOptions.MetadataFromBody" /> accepts; the keys of <see cref="HttpErrorMetadataKeys" />
        ///                 are never read from a body. The value is a plain one: a <see cref="string" />, a <see cref="bool" />,
        ///                 <see langword="null" />, an <see cref="int" />, a <see cref="long" />, a <see cref="decimal" /> or a
        ///                 <see cref="double" />, an <see cref="object" /> array, or a <see cref="System.Collections.Generic.Dictionary{TKey,TValue}" />
        ///                 of <see cref="string" /> and <see cref="object" />. A key that the core rejects (e.g., <c>Title</c>) is dropped, and of
        ///                 two keys that differ only in case the last one is kept.
        ///             </description>
        ///         </item>
        ///     </list>
        ///     <para>
        ///         Every text that becomes a part of the error (the <c>title</c>, the <c>detail</c>, the details of <c>errors</c>, the
        ///         parameters of a template and the texts in the metadata) is cut to <see cref="MapleResultHttpClientOptions.MaxErrorTextLength" />
        ///         characters, 2048 by default.
        ///     </para>
        ///     <para>
        ///         A body that is not a <i>JSON</i> object and a member of the wrong type do not throw: the error of the status code, or that
        ///         part of it, stays. To read an error body in another format, use an overload with a <c>mapError</c> function.
        ///     </para>
        ///     <para>
        ///         Every error has the status code of the response in its metadata (<see cref="HttpMetadataKeys.HttpStatusCode" />, read with
        ///         <see cref="ErrorHttpExtensions.TryGetHttpStatusCode" />). On the status codes of
        ///         <see cref="MapleResultHttpClientOptions.RetryAfterStatusCodes" /> (408, 413, 429, 502, 503 and 504 by default), the
        ///         first of the headers <c>retry-after-ms</c>, <c>x-ms-retry-after-ms</c> (a delay in milliseconds) and <c>Retry-After</c>
        ///         that can be parsed becomes the retry hint of the error, in the format of
        ///         <i>Maple.Result.Extensions.Resilience.Abstractions</i> (read with <c>TryGetRetryAfter</c>): a delay (e.g., <c>120</c>) is
        ///         stored in seconds, with its fraction (e.g., <c>1.5</c> for <c>retry-after-ms: 1500</c>), with when the wait ends, counted
        ///         from when the response was received (see <see cref="MapleResultHttpClientOptions.TimeProvider" />), and a date as it is. It
        ///         replaces a hint of the body in any case of its keys. On any other status code the headers add nothing, as a hint makes an
        ///         error retryable: e.g., on 409 or 412 the same request fails again, and on 3xx <c>Retry-After</c> times a redirect. A
        ///         header that cannot be parsed adds nothing either. <see cref="MapleResultHttpClientOptions.ConfigureError" /> runs last.
        ///     </para>
        ///     <para>
        ///         When the content of an error response cannot be read (e.g., the connection drops after the headers), the result is the
        ///         error <see cref="HttpClientErrors.UnreadableContent" /> of the category <see cref="ErrorCategory.Unavailable" />.
        ///     </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the <paramref name="response" /> is <see langword="null" />.</exception>
        /// <exception cref="InvalidOperationException">
        ///     If <see cref="MapleResultHttpClientOptions.MapStatus" /> returns a value that is not a defined <see cref="ErrorCategory" />, or
        ///     the options cannot be made read-only (see <see cref="MapleResultHttpClientOptions.MakeReadOnly" />).
        /// </exception>
        /// <exception cref="OperationCanceledException">
        ///     If the <paramref name="cancellationToken" /> is canceled; a cancellation is never turned into an error.
        /// </exception>
        /// <exception cref="ObjectDisposedException">If the content of the <paramref name="response" /> has to be read and was disposed.</exception>
        public Task<Result> ToResultAsync(MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(response);

            return ToResultCoreAsync(response, options, ProblemDetailsErrorMapper.Instance, cancellationToken);
        }

        /// <summary>
        ///     Maps the response to a <see cref="Result{T}" />: the content read as <typeparamref name="T" /> for a success status code,
        ///     otherwise the error of the status code.
        /// </summary>
        /// <typeparam name="T">The type of the value of a successful response.</typeparam>
        /// <returns>
        ///     A task with a successful result that has the value for a success status code, or with a failed result for any other status
        ///     code and for content that is not a value.
        /// </returns>
        /// <remarks>
        ///     <para>
        ///         The content of a response with a success status code is read as <i>JSON</i> with
        ///         <see cref="MapleResultHttpClientOptions.JsonSerializerOptions" />, whatever its media type. Only when <typeparamref name="T" /> is
        ///         <see cref="string" /> and the media type is a text one (<c>text/*</c>), the content is the value as it is.
        ///     </para>
        ///     <para>
        ///         A successful result always has a value. When the response has no content, or its content is the <i>JSON</i> value
        ///         <c>null</c> or cannot be read as a <typeparamref name="T" />, the result is the error
        ///         <see cref="HttpClientErrors.InvalidSuccessContent" /> of the category <see cref="ErrorCategory.Critical" />; when the
        ///         content could not be deserialized, its detail has the position where the reading stopped, and the type of the exception
        ///         is in its metadata (<see cref="HttpErrorMetadataKeys.ExceptionType" />). When the content cannot be read at all, it is the error
        ///         <see cref="HttpClientErrors.UnreadableContent" />. A response without content is a 204 (No Content) or a 205 (Reset
        ///         Content), whose content is not read, or one whose content has no bytes. To read such a response as a success without a
        ///         value, call <see cref="ToResultOrDefaultAsync{T}(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)" />.
        ///     </para>
        ///     <para>
        ///         Any other status code gives the error that
        ///         <see cref="ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)" /> describes.
        ///     </para>
        /// </remarks>
        /// <exception cref="NotSupportedException">
        ///     If the <see cref="MapleResultHttpClientOptions.JsonSerializerOptions" /> have no metadata of <typeparamref name="T" /> (e.g., a
        ///     source-generated context that does not name the type); this is not turned into an error.
        /// </exception>
        /// <inheritdoc cref="ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)" />
        public Task<Result<T>> ToResultAsync<T>(MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(response);

            return ToResultCoreAsync<T>(response, options, ProblemDetailsErrorMapper.Instance, cancellationToken);
        }

        #endregion

        #region a function that changes the builder of the error

        /// <summary>
        ///     Maps the response to a <see cref="Result" />; the error of an error response is the error of the status code, changed by a
        ///     function that gets the body read as <typeparamref name="TError" />.
        /// </summary>
        /// <typeparam name="TError">The type of the body of an error response.</typeparam>
        /// <param name="mapError">
        ///     The function that changes the error. It gets the body, the context of the response, and a builder that has the error of the
        ///     status code: its category, the type <c>about:blank</c> and its phrase as the title. It may run on a thread-pool thread, without
        ///     the <see cref="SynchronizationContext" /> of the caller (see <see cref="HttpResponseMessageExtensions" />).
        /// </param>
        /// <param name="options">
        ///     The settings of the mapping; when <see langword="null" />, the instance stored on the request of the response under
        ///     <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, or else <see cref="MapleResultHttpClientOptions.Default" />. The instance becomes
        ///     read-only.
        /// </param>
        /// <param name="cancellationToken">The token that cancels the reading of the content.</param>
        /// <returns>
        ///     A task with a successful result for a success status code (the content is not read), or with a failed result for any other
        ///     status code.
        /// </returns>
        /// <remarks>
        ///     <para>
        ///         The body is read as <i>JSON</i> with <see cref="MapleResultHttpClientOptions.JsonSerializerOptions" />. A body that is empty or not a
        ///         <typeparamref name="TError" /> is not an error by itself: the function gets <see langword="null" /> (the default value of
        ///         a value type) and can read the text in <see cref="HttpErrorContext.Content" />.
        ///     </para>
        ///     <para>
        ///         After the function, the status code of the response is stored in the metadata
        ///         (<see cref="HttpMetadataKeys.HttpStatusCode" />), and the retry hint of the headers (e.g., <c>Retry-After</c>) on the
        ///         status codes of <see cref="MapleResultHttpClientOptions.RetryAfterStatusCodes" /> (as for the overload without a function); they replace
        ///         what the function stored under those keys. Then <see cref="MapleResultHttpClientOptions.ConfigureError" /> runs.
        ///     </para>
        ///     <para>
        ///         An exception that the function throws is not caught. The function is not called for a success status code, nor when the
        ///         content cannot be read: the result is the error <see cref="HttpClientErrors.UnreadableContent" /> then.
        ///     </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="response" /> or the <paramref name="mapError" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     If <see cref="MapleResultHttpClientOptions.MapStatus" /> returns a value that is not a defined <see cref="ErrorCategory" />, or
        ///     the options cannot be made read-only (see <see cref="MapleResultHttpClientOptions.MakeReadOnly" />).
        /// </exception>
        /// <exception cref="NotSupportedException">
        ///     If the <see cref="MapleResultHttpClientOptions.JsonSerializerOptions" /> have no metadata of a type that has to be read (e.g., a
        ///     source-generated context that does not name the type); this is not turned into an error.
        /// </exception>
        /// <exception cref="OperationCanceledException">
        ///     If the <paramref name="cancellationToken" /> is canceled; a cancellation is never turned into an error.
        /// </exception>
        /// <exception cref="ObjectDisposedException">If the content of the <paramref name="response" /> has to be read and was disposed.</exception>
        public Task<Result> ToResultAsync<TError>(Action<TError?, HttpErrorContext, ErrorBuilder> mapError,
            MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(response);
            ArgumentNullException.ThrowIfNull(mapError);

            var errorMapper = new BuilderErrorMapper<TError>(mapError);

            return ToResultCoreAsync(response, options, errorMapper, cancellationToken);
        }

        /// <summary>
        ///     Maps the response to a <see cref="Result{T}" />: the content read as <typeparamref name="T" /> for a success status code;
        ///     the error of an error response is the error of the status code, changed by a function that gets the body read as
        ///     <typeparamref name="TError" />.
        /// </summary>
        /// <typeparam name="T">The type of the value of a successful response.</typeparam>
        /// <typeparam name="TError">The type of the body of an error response.</typeparam>
        /// <returns>
        ///     A task with a successful result that has the value for a success status code, or with a failed result for any other status
        ///     code and for content that is not a value.
        /// </returns>
        /// <remarks>
        ///     The value is read as <see cref="ToResultAsync{T}(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)" /> describes, and
        ///     the error is mapped as
        ///     <see cref="ToResultAsync{TError}(HttpResponseMessage, Action{TError, HttpErrorContext, ErrorBuilder}, MapleResultHttpClientOptions, CancellationToken)" />
        ///     describes.
        /// </remarks>
        /// <inheritdoc cref="ToResultAsync{TError}(HttpResponseMessage, Action{TError, HttpErrorContext, ErrorBuilder}, MapleResultHttpClientOptions, CancellationToken)" />
        public Task<Result<T>> ToResultAsync<T, TError>(Action<TError?, HttpErrorContext, ErrorBuilder> mapError,
            MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(response);
            ArgumentNullException.ThrowIfNull(mapError);

            var errorMapper = new BuilderErrorMapper<TError>(mapError);

            return ToResultCoreAsync<T>(response, options, errorMapper, cancellationToken);
        }

        #endregion

        #region a function that returns the error

        /// <summary>
        ///     Maps the response to a <see cref="Result" />; the error of an error response is the one that a function returns for the
        ///     body read as <typeparamref name="TError" />.
        /// </summary>
        /// <typeparam name="TError">The type of the body of an error response.</typeparam>
        /// <param name="mapError">
        ///     The function that returns the error. It gets the body and the context of the response, which has the category and the title
        ///     of the status code (<see cref="HttpErrorContext.DefaultCategory" />, <see cref="HttpErrorContext.DefaultTitle" />). It may run
        ///     on a thread-pool thread, without the <see cref="SynchronizationContext" /> of the caller (see
        ///     <see cref="HttpResponseMessageExtensions" />).
        /// </param>
        /// <param name="options">
        ///     The settings of the mapping; when <see langword="null" />, the instance stored on the request of the response under
        ///     <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, or else <see cref="MapleResultHttpClientOptions.Default" />. The instance becomes
        ///     read-only.
        /// </param>
        /// <param name="cancellationToken">The token that cancels the reading of the content.</param>
        /// <returns>
        ///     A task with a successful result for a success status code (the content is not read), or with a failed result for any other
        ///     status code.
        /// </returns>
        /// <remarks>
        ///     <para>
        ///         The body is read as <i>JSON</i> with <see cref="MapleResultHttpClientOptions.JsonSerializerOptions" />. A body that is empty or not a
        ///         <typeparamref name="TError" /> is not an error by itself: the function gets <see langword="null" /> (the default value of
        ///         a value type) and can read the text in <see cref="HttpErrorContext.Content" />.
        ///     </para>
        ///     <para>
        ///         The result has a copy of the returned error with the status code of the response in its metadata
        ///         (<see cref="HttpMetadataKeys.HttpStatusCode" />) and the retry hint of the headers (e.g., <c>Retry-After</c>) on the
        ///         status codes of <see cref="MapleResultHttpClientOptions.RetryAfterStatusCodes" /> (as for the overload without a function), which
        ///         replace entries of those keys, changed by <see cref="MapleResultHttpClientOptions.ConfigureError" />. The category is the
        ///         one of the returned error.
        ///     </para>
        ///     <para>
        ///         An exception that the function throws is not caught. The function is not called for a success status code, nor when the
        ///         content cannot be read: the result is the error <see cref="HttpClientErrors.UnreadableContent" /> then.
        ///     </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="response" /> or the <paramref name="mapError" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     If the <paramref name="mapError" /> function returns <see langword="null" />, if
        ///     <see cref="MapleResultHttpClientOptions.MapStatus" /> returns a value that is not a defined <see cref="ErrorCategory" />, or if
        ///     the options cannot be made read-only (see <see cref="MapleResultHttpClientOptions.MakeReadOnly" />).
        /// </exception>
        /// <exception cref="NotSupportedException">
        ///     If the <see cref="MapleResultHttpClientOptions.JsonSerializerOptions" /> have no metadata of a type that has to be read (e.g., a
        ///     source-generated context that does not name the type); this is not turned into an error.
        /// </exception>
        /// <exception cref="OperationCanceledException">
        ///     If the <paramref name="cancellationToken" /> is canceled; a cancellation is never turned into an error.
        /// </exception>
        /// <exception cref="ObjectDisposedException">If the content of the <paramref name="response" /> has to be read and was disposed.</exception>
        public Task<Result> ToResultAsync<TError>(Func<TError?, HttpErrorContext, Error> mapError,
            MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(response);
            ArgumentNullException.ThrowIfNull(mapError);

            var errorMapper = new FunctionErrorMapper<TError>(mapError);

            return ToResultCoreAsync(response, options, errorMapper, cancellationToken);
        }

        /// <summary>
        ///     Maps the response to a <see cref="Result{T}" />: the content read as <typeparamref name="T" /> for a success status code;
        ///     the error of an error response is the one that a function returns for the body read as <typeparamref name="TError" />.
        /// </summary>
        /// <typeparam name="T">The type of the value of a successful response.</typeparam>
        /// <typeparam name="TError">The type of the body of an error response.</typeparam>
        /// <returns>
        ///     A task with a successful result that has the value for a success status code, or with a failed result for any other status
        ///     code and for content that is not a value.
        /// </returns>
        /// <remarks>
        ///     The value is read as <see cref="ToResultAsync{T}(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)" /> describes, and
        ///     the error is mapped as
        ///     <see cref="ToResultAsync{TError}(HttpResponseMessage, Func{TError, HttpErrorContext, Error}, MapleResultHttpClientOptions, CancellationToken)" />
        ///     describes.
        /// </remarks>
        /// <inheritdoc cref="ToResultAsync{TError}(HttpResponseMessage, Func{TError, HttpErrorContext, Error}, MapleResultHttpClientOptions, CancellationToken)" />
        public Task<Result<T>> ToResultAsync<T, TError>(Func<TError?, HttpErrorContext, Error> mapError,
            MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(response);
            ArgumentNullException.ThrowIfNull(mapError);

            var errorMapper = new FunctionErrorMapper<TError>(mapError);

            return ToResultCoreAsync<T>(response, options, errorMapper, cancellationToken);
        }

        #endregion

        #region a value that may be absent

        /// <summary>
        ///     Maps the response to a <see cref="Result{T}" /> whose value may be absent: the content read as <typeparamref name="T" />
        ///     for a success status code, or the default value of <typeparamref name="T" /> when the response has none; otherwise the error
        ///     of the status code.
        /// </summary>
        /// <typeparam name="T">
        ///     The type of the value of a successful response. A value type gives its default value for an absent value (e.g., <c>0</c> for
        ///     an <c>int</c>), the same as for a body of <c>0</c>; read a nullable value type (e.g., <c>int?</c>) to get
        ///     <see langword="null" /> instead.
        /// </typeparam>
        /// <returns>
        ///     A task with a successful result that has the value, or the default value of <typeparamref name="T" /> for a response without
        ///     one (<see langword="null" /> for a reference type or a nullable value type), or with a failed result for any other status
        ///     code and for content that is not a value.
        /// </returns>
        /// <remarks>
        ///     <para>
        ///         The content is read as <see cref="ToResultAsync{T}(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)" />
        ///         describes, and a response without a value is a success with the default value of <typeparamref name="T" />: a 204 (No
        ///         Content) or a 205 (Reset Content), whose content is not read (<i>RFC 9110</i>, sections 15.3.5 and 15.3.6); content without
        ///         bytes (<c>Content-Length: 0</c>, or streamed content that ends at once); the <i>JSON</i> value <c>null</c>; and an empty
        ///         text when <typeparamref name="T" /> is <see cref="string" /> and the media type is a text one (<c>text/*</c>). Content
        ///         that is not a <typeparamref name="T" /> (e.g., only white space, or the HTML page of a proxy) is still the error
        ///         <see cref="HttpClientErrors.InvalidSuccessContent" />.
        ///     </para>
        ///     <para>
        ///         An absent value is the default value of <typeparamref name="T" />, as with <c>FirstOrDefault</c> of LINQ. For a value
        ///         type, that default is not <see langword="null" />: for an <c>int</c>, it is <c>0</c>, so a 204 and a body of <c>0</c> give
        ///         the same result. Read an <c>int?</c> to tell them apart. The <i>JSON</i> value <c>null</c> cannot be read as an
        ///         <c>int</c> at all, so it is the error <see cref="HttpClientErrors.InvalidSuccessContent" /> for an <c>int</c>, and
        ///         <see langword="null" /> for an <c>int?</c>.
        ///     </para>
        ///     <para>
        ///         Any other status code gives the error that
        ///         <see cref="ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)" /> describes, also a 404: a
        ///         404 of a proxy or of a wrong URL is not an absent value. Problem details of a success are an error too (see
        ///         <see cref="MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError" />).
        ///     </para>
        /// </remarks>
        /// <inheritdoc cref="ToResultAsync{T}(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)" />
        public Task<Result<T?>> ToResultOrDefaultAsync<T>(MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(response);

            return ToValueResultCoreAsync<T>(response, options, ProblemDetailsErrorMapper.Instance, false, cancellationToken);
        }

        /// <summary>
        ///     Maps the response to a <see cref="Result{T}" /> whose value may be absent: the content read as <typeparamref name="T" />
        ///     for a success status code, or the default value of <typeparamref name="T" /> when the response has none; the error of an
        ///     error response is the error of the status code, changed by a function that gets the body read as
        ///     <typeparamref name="TError" />.
        /// </summary>
        /// <typeparam name="T">
        ///     The type of the value of a successful response. A value type gives its default value for an absent value (e.g., <c>0</c> for
        ///     an <c>int</c>), the same as for a body of <c>0</c>; read a nullable value type (e.g., <c>int?</c>) to get
        ///     <see langword="null" /> instead.
        /// </typeparam>
        /// <typeparam name="TError">The type of the body of an error response.</typeparam>
        /// <returns>
        ///     A task with a successful result that has the value, or the default value of <typeparamref name="T" /> for a response without
        ///     one, or with a failed result for any other status code and for content that is not a value.
        /// </returns>
        /// <remarks>
        ///     The value is read as
        ///     <see cref="ToResultOrDefaultAsync{T}(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)" /> describes, and
        ///     the error is mapped as
        ///     <see cref="ToResultAsync{TError}(HttpResponseMessage, Action{TError, HttpErrorContext, ErrorBuilder}, MapleResultHttpClientOptions, CancellationToken)" />
        ///     describes.
        /// </remarks>
        /// <inheritdoc cref="ToResultAsync{TError}(HttpResponseMessage, Action{TError, HttpErrorContext, ErrorBuilder}, MapleResultHttpClientOptions, CancellationToken)" />
        public Task<Result<T?>> ToResultOrDefaultAsync<T, TError>(Action<TError?, HttpErrorContext, ErrorBuilder> mapError,
            MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(response);
            ArgumentNullException.ThrowIfNull(mapError);

            var errorMapper = new BuilderErrorMapper<TError>(mapError);

            return ToValueResultCoreAsync<T>(response, options, errorMapper, false, cancellationToken);
        }

        /// <summary>
        ///     Maps the response to a <see cref="Result{T}" /> whose value may be absent: the content read as <typeparamref name="T" />
        ///     for a success status code, or the default value of <typeparamref name="T" /> when the response has none; the error of an
        ///     error response is the one that a function returns for the body read as <typeparamref name="TError" />.
        /// </summary>
        /// <typeparam name="T">
        ///     The type of the value of a successful response. A value type gives its default value for an absent value (e.g., <c>0</c> for
        ///     an <c>int</c>), the same as for a body of <c>0</c>; read a nullable value type (e.g., <c>int?</c>) to get
        ///     <see langword="null" /> instead.
        /// </typeparam>
        /// <typeparam name="TError">The type of the body of an error response.</typeparam>
        /// <returns>
        ///     A task with a successful result that has the value, or the default value of <typeparamref name="T" /> for a response without
        ///     one, or with a failed result for any other status code and for content that is not a value.
        /// </returns>
        /// <remarks>
        ///     The value is read as
        ///     <see cref="ToResultOrDefaultAsync{T}(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)" /> describes, and
        ///     the error is mapped as
        ///     <see cref="ToResultAsync{TError}(HttpResponseMessage, Func{TError, HttpErrorContext, Error}, MapleResultHttpClientOptions, CancellationToken)" />
        ///     describes.
        /// </remarks>
        /// <inheritdoc cref="ToResultAsync{TError}(HttpResponseMessage, Func{TError, HttpErrorContext, Error}, MapleResultHttpClientOptions, CancellationToken)" />
        public Task<Result<T?>> ToResultOrDefaultAsync<T, TError>(Func<TError?, HttpErrorContext, Error> mapError,
            MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(response);
            ArgumentNullException.ThrowIfNull(mapError);

            var errorMapper = new FunctionErrorMapper<TError>(mapError);

            return ToValueResultCoreAsync<T>(response, options, errorMapper, false, cancellationToken);
        }

        #endregion
    }

    #region internal methods

    /// <summary>
    ///     Maps a response to a <see cref="Result" />, with the options of the call (the argument, of the request, or the default).
    /// </summary>
    internal static async Task<Result> ToResultCoreAsync(HttpResponseMessage response, MapleResultHttpClientOptions? options, ErrorMapper errorMapper,
        CancellationToken cancellationToken)
    {
        var resolvedOptions = MapleResultHttpClientOptions.Resolve(response, options);
        if (!IsError(response, resolvedOptions))
            return Result.Success();

        var error = await ReadErrorAsync(response, resolvedOptions, errorMapper, cancellationToken).ConfigureAwait(false);

        return Result.FromError(error);
    }

    /// <summary>
    ///     Maps a response to a <see cref="Result{T}" /> that always has a value, with the options of the call (the argument, of the
    ///     request, or the default).
    /// </summary>
    internal static async Task<Result<T>> ToResultCoreAsync<T>(HttpResponseMessage response, MapleResultHttpClientOptions? options, ErrorMapper errorMapper,
        CancellationToken cancellationToken)
    {
        var result = await ToValueResultCoreAsync<T>(response, options, errorMapper, true, cancellationToken).ConfigureAwait(false);

        // A value is required, so a successful result never has the default value of a nullable T.
        return result!;
    }

    /// <summary>
    ///     Maps a response to a <see cref="Result{T}" />, with the options of the call (the argument, of the request, or the default). A
    ///     response without a value is the error <see cref="HttpClientErrors.InvalidSuccessContent" /> when a value is required, and
    ///     otherwise a success with the default value of <typeparamref name="T" />.
    /// </summary>
    internal static async Task<Result<T?>> ToValueResultCoreAsync<T>(HttpResponseMessage response, MapleResultHttpClientOptions? options,
        ErrorMapper errorMapper, bool isValueRequired, CancellationToken cancellationToken)
    {
        var resolvedOptions = MapleResultHttpClientOptions.Resolve(response, options);
        if (!IsError(response, resolvedOptions))
            return await ReadValueAsync<T>(response, resolvedOptions, isValueRequired, cancellationToken).ConfigureAwait(false);

        var error = await ReadErrorAsync(response, resolvedOptions, errorMapper, cancellationToken).ConfigureAwait(false);

        return Result<T?>.FromError(error);
    }

    #endregion

    #region helper methods

    /// <summary>
    ///     Builds the error after it was mapped, with what every error of a response gets: the entries about the response (the status
    ///     code, the status of problem details of a success and the retry hint of the headers), which replace entries of the same
    ///     keys, and then
    ///     <see cref="MapleResultHttpClientOptions.ConfigureError" />.
    /// </summary>
    private static Error BuildError(ErrorBuilder builder, HttpErrorContext context, MapleResultHttpClientOptions options, RetryHint? retryHint)
    {
        var statusCode = (int)context.StatusCode;
        builder.WithMetadata(HttpMetadataKeys.HttpStatusCode, statusCode);
        if (context.ProblemStatusCode is { } problemStatusCode)
        {
            var problemStatus = (int)problemStatusCode;
            builder.WithMetadata(HttpErrorMetadataKeys.ProblemStatusCode, problemStatus);
        }

        if (retryHint is { } hint)
            builder.WithRetryAfter(hint);

        builder.WithHeaderMetadata(context.Response, options);
        options.ConfigureError?.Invoke(context, builder);

        return builder.Build();
    }

    /// <summary>
    ///     Creates the context of the response. A success status code never reaches the status map: the errors of such a response are
    ///     about its content.
    /// </summary>
    private static HttpErrorContext CreateContext(HttpResponseMessage response, MapleResultHttpClientOptions options, string content,
        bool isContentTruncated)
    {
        var statusCode = response.StatusCode;
        var defaultCategory = response.IsSuccessStatusCode
            ? ErrorCategory.Failure
            : options.GetCategory(statusCode);

        var defaultTitle = HttpStatusPhrases.Get(statusCode);

        return new HttpErrorContext(response, content, isContentTruncated, null, defaultCategory, defaultTitle);
    }

    /// <summary>
    ///     Creates the context of an error response, or of problem details of a success, whose <c>status</c> member then plays the part of
    ///     the status code of an error response: when it is an error code (400 to 599), it gives the category and the title; otherwise,
    ///     the error is a <see cref="ErrorCategory.Failure" /> with a fixed title.
    /// </summary>
    private static HttpErrorContext CreateErrorContext(HttpResponseMessage response, MapleResultHttpClientOptions options, ContentText content)
    {
        if (!response.IsSuccessStatusCode)
            return CreateContext(response, options, content.Text, content.IsTruncated);

        // A part of a body is not the body: one that was cut is not read.
        var problemStatusCode = content.IsTruncated
            ? null
            : ProblemDetailsReader.ReadStatus(content.Text);

        if (problemStatusCode is not { } statusCode
            || !HttpStatusCodeRanges.IsError(statusCode))
        {
            return new HttpErrorContext(response, content.Text, content.IsTruncated, problemStatusCode, ErrorCategory.Failure,
                HttpStatusPhrases.ProblemOfSuccess);
        }

        var defaultCategory = options.GetCategory(statusCode);
        var defaultTitle = HttpStatusPhrases.Get(statusCode);

        return new HttpErrorContext(response, content.Text, content.IsTruncated, problemStatusCode, defaultCategory, defaultTitle);
    }

    /// <summary>
    ///     Whether the response is known to have no content without reading it: a 204 (No Content) or a 205 (Reset Content), which have
    ///     none (<i>RFC 9110</i>, sections 15.3.5 and 15.3.6), or content whose length is zero.
    /// </summary>
    private static bool HasNoContent(HttpResponseMessage response)
    {
        return response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.ResetContent
               || HttpContentReader.IsEmpty(response.Content);
    }

    /// <summary>
    ///     Whether the response is mapped to an error: its status code is not a success, or it is problem details of a success and
    ///     <see cref="MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError" /> is set.
    /// </summary>
    private static bool IsError(HttpResponseMessage response, MapleResultHttpClientOptions options)
    {
        if (!response.IsSuccessStatusCode)
            return true;

        return options.MapSuccessProblemDetailsAsError
               && ProblemDetailsReader.IsProblemJson(response.Content);
    }

    /// <summary>
    ///     Whether the exception is a failure of reading the content, which becomes an error; a cancellation, a disposed response and
    ///     any other exception are not.
    /// </summary>
    private static bool IsReadFailure(Exception exception)
    {
        return exception is IOException or HttpRequestException;
    }

    private static async Task<Error> ReadErrorAsync(HttpResponseMessage response, MapleResultHttpClientOptions options, ErrorMapper errorMapper,
        CancellationToken cancellationToken)
    {
        // Before the content: a delay counts from the moment the response was received, not from when its body has been read. The status
        // code of problem details of a success is in the body, so their header is read after it.
        var isSuccess = response.IsSuccessStatusCode;
        var retryHint = isSuccess
            ? null
            : RetryHint.Read(response, options, response.StatusCode);

        ContentText content;
        try
        {
            content = await HttpContentReader.ReadTextAsync(response.Content, options.MaxErrorContentSize, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (IsReadFailure(exception))
        {
            var failureContext = CreateContext(response, options, string.Empty, false);
            var failureBuilder = HttpClientErrors.UnreadableContent.Create(exception, options.IncludeExceptionMessage);

            return BuildError(failureBuilder, failureContext, options, retryHint);
        }

        var context = CreateErrorContext(response, options, content);

        // Without the handler of AddMapleResult, which notes when the response arrived, a delay counts from here, a little later.
        if (isSuccess)
            retryHint = RetryHint.Read(response, options, context.ErrorStatusCode);

        var builder = errorMapper.CreateBuilder(context, options);

        return BuildError(builder, context, options, retryHint);
    }

    /// <summary>
    ///     Whether the content is the value as it is: a text content for a <see cref="string" />. Any other content is <i>JSON</i>.
    /// </summary>
    private static bool ReadsRawText<T>(HttpContent content)
    {
        return typeof(T) == typeof(string)
               && HttpContentReader.IsText(content);
    }

    /// <summary>
    ///     Reads the value of a successful response. A response without a value (no content, the <i>JSON</i> value <c>null</c>, or an
    ///     empty text) is the error <see cref="HttpClientErrors.InvalidSuccessContent" /> when <paramref name="isValueRequired" />, and
    ///     otherwise a success with the default value of <typeparamref name="T" />.
    /// </summary>
    private static async Task<Result<T?>> ReadValueAsync<T>(HttpResponseMessage response, MapleResultHttpClientOptions options, bool isValueRequired,
        CancellationToken cancellationToken)
    {
        var content = response.Content;
        ErrorBuilder errorBuilder;

        try
        {
            string missingValueDetail;
            if (HasNoContent(response))
            {
                missingValueDetail = HttpClientErrors.InvalidSuccessContent.NoContentDetail;
            }
            else if (ReadsRawText<T>(content))
            {
                // The body of a success has no limit of this package yet (#102).
                var contentText = await HttpContentReader.ReadTextAsync(content, null, cancellationToken).ConfigureAwait(false);
                var text = contentText.Text;
                if (text.Length > 0)
                {
                    // T is string here (see ReadsRawText); the compiler accepts the conversion only by way of object.
                    object textObject = text;
                    var textValue = (T)textObject;

                    return Result<T?>.FromValue(textValue);
                }

                missingValueDetail = HttpClientErrors.InvalidSuccessContent.NoContentDetail;
            }
            else
            {
                var jsonTypeInfo = JsonReader.GetTypeInfo<T>(options.JsonSerializerOptions);
                var json = await HttpContentReader.ReadJsonAsync(content, jsonTypeInfo, cancellationToken).ConfigureAwait(false);
                if (json.Value is not null)
                    return Result<T?>.FromValue(json.Value);

                missingValueDetail = json.IsEmpty
                    ? HttpClientErrors.InvalidSuccessContent.NoContentDetail
                    : HttpClientErrors.InvalidSuccessContent.NullContentDetail;
            }

            if (!isValueRequired)
                return Result<T?>.FromValue(default);

            errorBuilder = HttpClientErrors.InvalidSuccessContent.Create(missingValueDetail);
        }
        catch (JsonException exception)
        {
            errorBuilder = HttpClientErrors.InvalidSuccessContent.Create(exception, options.IncludeExceptionMessage);
        }
        catch (Exception exception) when (IsReadFailure(exception))
        {
            errorBuilder = HttpClientErrors.UnreadableContent.Create(exception, options.IncludeExceptionMessage);
        }

        // A success status code has no retry hint: the headers time a retry only on error status codes.
        var context = CreateContext(response, options, string.Empty, false);
        var error = BuildError(errorBuilder, context, options, null);

        return Result<T?>.FromError(error);
    }

    #endregion
}
