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
using Maple.Results.Extensions.HttpClient.Mappers;
using Maple.Results.Extensions.HttpClient.Options;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Maple.Results.Extensions.HttpClient;

/// <summary>
///     Extension methods that map the task of a request (e.g., of <see cref="System.Net.Http.HttpClient.GetAsync(string)" />) to a
///     <see cref="Result" /> or a <see cref="Result{T}" />: its response, and a failure without a response.
/// </summary>
/// <remarks>
///     <para>
///         The methods await the task. A response is mapped as by the same overload of <see cref="HttpResponseMessageExtensions" />, and
///         is then disposed in every case (after a success, after an error, and when the reading of the content or a <c>mapError</c>
///         function throws): the caller never gets the response, so <see cref="HttpErrorContext.Response" /> is valid only inside
///         <c>mapError</c> and <see cref="MapleResultHttpClientOptions.ConfigureError" />.
///     </para>
///     <code>
///         var result = await httpClient.GetAsync($"orders/{id}", cancellationToken)
///             .ToResultFromJsonAsync&lt;Order&gt;(cancellationToken: cancellationToken);
///     </code>
///     <para>When the task fails without a response:</para>
///     <list type="bullet">
///         <item>
///             <description>
///                 An <see cref="HttpRequestException" /> becomes the error <see cref="HttpClientErrors.RequestFailed" />. One with a status
///                 code and <see cref="HttpRequestError.Unknown" /> (e.g., of <see cref="HttpResponseMessage.EnsureSuccessStatusCode" /> in a
///                 handler) becomes the error of that status code, as for a response without content: its category (see
///                 <see cref="MapleResultHttpClientOptions.MapStatus" />), the type <c>about:blank</c>, the phrase of the status code as the
///                 title, and the status code as an <see cref="HttpResponseStatus" /> item.
///             </description>
///         </item>
///         <item>
///             <description>
///                 An <see cref="OperationCanceledException" /> whose inner exception is a <see cref="TimeoutException" /> (the timeout of the
///                 client) becomes the error <see cref="HttpClientErrors.RequestTimedOut" />.
///             </description>
///         </item>
///         <item>
///             <description>
///                 Any other exception propagates as it is: another cancellation (e.g., of the token of the request), a canceled task,
///                 <see cref="InvalidOperationException" />, <see cref="ObjectDisposedException" />, the rejection of a resilience pipeline
///                 (e.g., of an open circuit), and any other type.
///             </description>
///         </item>
///     </list>
///     <para>
///         These errors store the type of the exception in an <see cref="ExceptionInfo" /> item, and its message only with
///         <see cref="MapleResultHttpClientOptions.IncludeExceptionMessage" />. A <c>mapError</c> function and
///         <see cref="MapleResultHttpClientOptions.ConfigureError" /> do not run for them, as there is no response.
///     </para>
///     <para>
///         Without a response, the options are the <c>options</c> argument; without one, those of the request, which the handler of
///         <c>AddMapleResult</c> remembers for an exception that passes through it (also when another handler or
///         <see cref="System.Net.Http.HttpClient" /> wraps it); without those, <see cref="MapleResultHttpClientOptions.Default" />. The
///         exception of a handler that runs before the handler of <c>AddMapleResult</c> (one added before it) does not pass through it.
///     </para>
///     <para>
///         The task and the content are awaited without the captured <see cref="SynchronizationContext" /> (<c>ConfigureAwait(false)</c>),
///         as for a response (see <see cref="HttpResponseMessageExtensions" />).
///     </para>
/// </remarks>
public static class HttpResponseMessageTaskExtensions
{
    #region consts

    private const string NullResponseMessage = "The asynchronous operation represented by ‘responseTask’ returned null.";

    #endregion

    /// <summary>
    ///     The members that map the task of a request to a <see cref="Result" /> or a <see cref="Result{T}" />.
    /// </summary>
    /// <param name="responseTask">The task of the request, e.g., of <c>HttpClient.GetAsync</c>; its response is disposed.</param>
    extension(Task<HttpResponseMessage> responseTask)
    {
        #region problem details

        /// <summary>
        ///     Maps the response that the task of a request gives to a <see cref="Result" />, as the overload for a response does; a request
        ///     that fails without a response (e.g., no connection, or the timeout of the client) becomes a failed result too.
        /// </summary>
        /// <param name="options">
        ///     The settings of the mapping; when <see langword="null" />, those of the request (stored under
        ///     <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, e.g., by <c>AddMapleResult</c>), or else
        ///     <see cref="MapleResultHttpClientOptions.Default" />. The instance becomes read-only.
        /// </param>
        /// <param name="cancellationToken">The token that cancels the reading of the content; it does not cancel the request.</param>
        /// <returns>
        ///     A task with a successful result for a success status code, or with a failed result for any other status code and for a request
        ///     that failed without a response.
        /// </returns>
        /// <remarks>
        ///     A response is mapped as by <c>ToResultAsync(options, cancellationToken)</c> of
        ///     <see cref="HttpResponseMessageExtensions" />, and then disposed. A failure without a response is mapped as
        ///     <see cref="HttpResponseMessageTaskExtensions" /> describes.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="responseTask" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     If the task gives <see langword="null" />, <see cref="MapleResultHttpClientOptions.MapStatus" /> returns a value that is not a
        ///     defined <see cref="ErrorCategory" />, <see cref="MapleResultHttpClientOptions.MapBaseUri" /> returns a relative URI, or the options
        ///     cannot be made read-only.
        /// </exception>
        /// <exception cref="OperationCanceledException">
        ///     If the request was canceled other than by the timeout of the client, or the <paramref name="cancellationToken" /> is canceled.
        /// </exception>
        public Task<Result> ToResultAsync(MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(responseTask);

            return ToResultCoreAsync(responseTask, options, ProblemDetailsErrorMapper.Instance, cancellationToken);
        }

        /// <summary>
        ///     Maps the response that the task of a request gives to a <see cref="Result{T}" />, as the overload for a response does; a request
        ///     that fails without a response (e.g., no connection, or the timeout of the client) becomes a failed result too.
        /// </summary>
        /// <typeparam name="T">The type of the value of a successful response.</typeparam>
        /// <param name="options">
        ///     The settings of the mapping; when <see langword="null" />, those of the request (stored under
        ///     <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, e.g., by <c>AddMapleResult</c>), or else
        ///     <see cref="MapleResultHttpClientOptions.Default" />. The instance becomes read-only.
        /// </param>
        /// <param name="cancellationToken">The token that cancels the reading of the content; it does not cancel the request.</param>
        /// <returns>
        ///     A task with the value of a successful response, or with a failed result for any other status code, content that is not a value,
        ///     and a request that failed without a response.
        /// </returns>
        /// <remarks>
        ///     A response is mapped as by <c>ToResultFromJsonAsync&lt;T&gt;(options, cancellationToken)</c> of
        ///     <see cref="HttpResponseMessageExtensions" />, and then disposed. A failure without a response is mapped as
        ///     <see cref="HttpResponseMessageTaskExtensions" /> describes.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="responseTask" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     If the task gives <see langword="null" />, <see cref="MapleResultHttpClientOptions.MapStatus" /> returns a value that is not a
        ///     defined <see cref="ErrorCategory" />, <see cref="MapleResultHttpClientOptions.MapBaseUri" /> returns a relative URI, or the options
        ///     cannot be made read-only.
        /// </exception>
        /// <exception cref="OperationCanceledException">
        ///     If the request was canceled other than by the timeout of the client, or the <paramref name="cancellationToken" /> is canceled.
        /// </exception>
        public Task<Result<T>> ToResultFromJsonAsync<T>(MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(responseTask);

            return ToResultCoreAsync<T>(responseTask, options, ProblemDetailsErrorMapper.Instance, cancellationToken);
        }

        #endregion

        #region a function that changes the builder of the error

        /// <summary>
        ///     Maps the response that the task of a request gives to a <see cref="Result" />, with a function that changes the error of an error
        ///     response; a request that fails without a response becomes a failed result too.
        /// </summary>
        /// <typeparam name="TError">The type of the body of an error response.</typeparam>
        /// <param name="mapError">
        ///     The function that changes the error of an error response; it gets the body, the context of the response and a builder with
        ///     the error of the status code. It is not called for a request without a response.
        /// </param>
        /// <param name="options">
        ///     The settings of the mapping; when <see langword="null" />, those of the request (stored under
        ///     <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, e.g., by <c>AddMapleResult</c>), or else
        ///     <see cref="MapleResultHttpClientOptions.Default" />. The instance becomes read-only.
        /// </param>
        /// <param name="cancellationToken">The token that cancels the reading of the content; it does not cancel the request.</param>
        /// <returns>
        ///     A task with a successful result for a success status code, or with a failed result for any other status code and for a request
        ///     that failed without a response.
        /// </returns>
        /// <remarks>
        ///     A response is mapped as by <c>ToResultAsync&lt;TError&gt;(mapError, options, cancellationToken)</c> of
        ///     <see cref="HttpResponseMessageExtensions" />, and then disposed. A failure without a response is mapped as
        ///     <see cref="HttpResponseMessageTaskExtensions" /> describes, without the function.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="responseTask" /> or the <paramref name="mapError" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     If the task gives <see langword="null" />, <see cref="MapleResultHttpClientOptions.MapStatus" /> returns a value that is not a
        ///     defined <see cref="ErrorCategory" />, or the options cannot be made read-only.
        /// </exception>
        /// <exception cref="OperationCanceledException">
        ///     If the request was canceled other than by the timeout of the client, or the <paramref name="cancellationToken" /> is canceled.
        /// </exception>
        public Task<Result> ToResultAsync<TError>(Action<TError?, HttpErrorContext, ErrorBuilder> mapError,
            MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(responseTask);
            ArgumentNullException.ThrowIfNull(mapError);

            var errorMapper = new BuilderErrorMapper<TError>(mapError);

            return ToResultCoreAsync(responseTask, options, errorMapper, cancellationToken);
        }

        /// <summary>
        ///     Maps the response that the task of a request gives to a <see cref="Result{T}" />, with a function that changes the error of an error
        ///     response; a request that fails without a response becomes a failed result too.
        /// </summary>
        /// <typeparam name="T">The type of the value of a successful response.</typeparam>
        /// <typeparam name="TError">The type of the body of an error response.</typeparam>
        /// <param name="mapError">
        ///     The function that changes the error of an error response; it gets the body, the context of the response and a builder with
        ///     the error of the status code. It is not called for a request without a response.
        /// </param>
        /// <param name="options">
        ///     The settings of the mapping; when <see langword="null" />, those of the request (stored under
        ///     <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, e.g., by <c>AddMapleResult</c>), or else
        ///     <see cref="MapleResultHttpClientOptions.Default" />. The instance becomes read-only.
        /// </param>
        /// <param name="cancellationToken">The token that cancels the reading of the content; it does not cancel the request.</param>
        /// <returns>
        ///     A task with the value of a successful response, or with a failed result for any other status code, content that is not a value,
        ///     and a request that failed without a response.
        /// </returns>
        /// <remarks>
        ///     A response is mapped as by <c>ToResultFromJsonAsync&lt;T, TError&gt;(mapError, options, cancellationToken)</c> of
        ///     <see cref="HttpResponseMessageExtensions" />, and then disposed. A failure without a response is mapped as
        ///     <see cref="HttpResponseMessageTaskExtensions" /> describes, without the function.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="responseTask" /> or the <paramref name="mapError" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     If the task gives <see langword="null" />, <see cref="MapleResultHttpClientOptions.MapStatus" /> returns a value that is not a
        ///     defined <see cref="ErrorCategory" />, or the options cannot be made read-only.
        /// </exception>
        /// <exception cref="OperationCanceledException">
        ///     If the request was canceled other than by the timeout of the client, or the <paramref name="cancellationToken" /> is canceled.
        /// </exception>
        public Task<Result<T>> ToResultFromJsonAsync<T, TError>(Action<TError?, HttpErrorContext, ErrorBuilder> mapError,
            MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(responseTask);
            ArgumentNullException.ThrowIfNull(mapError);

            var errorMapper = new BuilderErrorMapper<TError>(mapError);

            return ToResultCoreAsync<T>(responseTask, options, errorMapper, cancellationToken);
        }

        #endregion

        #region a function that returns the error

        /// <summary>
        ///     Maps the response that the task of a request gives to a <see cref="Result" />, with a function that returns the error of an error
        ///     response; a request that fails without a response becomes a failed result too.
        /// </summary>
        /// <typeparam name="TError">The type of the body of an error response.</typeparam>
        /// <param name="mapError">
        ///     The function that returns the error of an error response; it gets the body and the context of the response. It is not called
        ///     for a request without a response.
        /// </param>
        /// <param name="options">
        ///     The settings of the mapping; when <see langword="null" />, those of the request (stored under
        ///     <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, e.g., by <c>AddMapleResult</c>), or else
        ///     <see cref="MapleResultHttpClientOptions.Default" />. The instance becomes read-only.
        /// </param>
        /// <param name="cancellationToken">The token that cancels the reading of the content; it does not cancel the request.</param>
        /// <returns>
        ///     A task with a successful result for a success status code, or with a failed result for any other status code and for a request
        ///     that failed without a response.
        /// </returns>
        /// <remarks>
        ///     A response is mapped as by <c>ToResultAsync&lt;TError&gt;(mapError, options, cancellationToken)</c> of
        ///     <see cref="HttpResponseMessageExtensions" />, and then disposed. A failure without a response is mapped as
        ///     <see cref="HttpResponseMessageTaskExtensions" /> describes, without the function.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="responseTask" /> or the <paramref name="mapError" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     If the task gives <see langword="null" />, <see cref="MapleResultHttpClientOptions.MapStatus" /> returns a value that is not a
        ///     defined <see cref="ErrorCategory" />, or the options cannot be made read-only.
        /// </exception>
        /// <exception cref="OperationCanceledException">
        ///     If the request was canceled other than by the timeout of the client, or the <paramref name="cancellationToken" /> is canceled.
        /// </exception>
        public Task<Result> ToResultAsync<TError>(Func<TError?, HttpErrorContext, Error> mapError,
            MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(responseTask);
            ArgumentNullException.ThrowIfNull(mapError);

            var errorMapper = new FunctionErrorMapper<TError>(mapError);

            return ToResultCoreAsync(responseTask, options, errorMapper, cancellationToken);
        }

        /// <summary>
        ///     Maps the response that the task of a request gives to a <see cref="Result{T}" />, with a function that returns the error of an error
        ///     response; a request that fails without a response becomes a failed result too.
        /// </summary>
        /// <typeparam name="T">The type of the value of a successful response.</typeparam>
        /// <typeparam name="TError">The type of the body of an error response.</typeparam>
        /// <param name="mapError">
        ///     The function that returns the error of an error response; it gets the body and the context of the response. It is not called
        ///     for a request without a response.
        /// </param>
        /// <param name="options">
        ///     The settings of the mapping; when <see langword="null" />, those of the request (stored under
        ///     <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, e.g., by <c>AddMapleResult</c>), or else
        ///     <see cref="MapleResultHttpClientOptions.Default" />. The instance becomes read-only.
        /// </param>
        /// <param name="cancellationToken">The token that cancels the reading of the content; it does not cancel the request.</param>
        /// <returns>
        ///     A task with the value of a successful response, or with a failed result for any other status code, content that is not a value,
        ///     and a request that failed without a response.
        /// </returns>
        /// <remarks>
        ///     A response is mapped as by <c>ToResultFromJsonAsync&lt;T, TError&gt;(mapError, options, cancellationToken)</c> of
        ///     <see cref="HttpResponseMessageExtensions" />, and then disposed. A failure without a response is mapped as
        ///     <see cref="HttpResponseMessageTaskExtensions" /> describes, without the function.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="responseTask" /> or the <paramref name="mapError" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     If the task gives <see langword="null" />, <see cref="MapleResultHttpClientOptions.MapStatus" /> returns a value that is not a
        ///     defined <see cref="ErrorCategory" />, or the options cannot be made read-only.
        /// </exception>
        /// <exception cref="OperationCanceledException">
        ///     If the request was canceled other than by the timeout of the client, or the <paramref name="cancellationToken" /> is canceled.
        /// </exception>
        public Task<Result<T>> ToResultFromJsonAsync<T, TError>(Func<TError?, HttpErrorContext, Error> mapError,
            MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(responseTask);
            ArgumentNullException.ThrowIfNull(mapError);

            var errorMapper = new FunctionErrorMapper<TError>(mapError);

            return ToResultCoreAsync<T>(responseTask, options, errorMapper, cancellationToken);
        }

        #endregion

        #region a value that may be absent

        /// <summary>
        ///     Maps the response that the task of a request gives to a <see cref="Result{T}" /> whose value may be absent, as the overload
        ///     for a response does; a request that fails without a response (e.g., no connection, or the timeout of the client) becomes a
        ///     failed result too.
        /// </summary>
        /// <typeparam name="T">
        ///     The type of the value of a successful response. A value type gives its default value for an absent value (e.g., <c>0</c> for
        ///     an <c>int</c>), the same as for a body of <c>0</c>; read a nullable value type (e.g., <c>int?</c>) to get
        ///     <see langword="null" /> instead.
        /// </typeparam>
        /// <param name="options">
        ///     The settings of the mapping; when <see langword="null" />, those of the request (stored under
        ///     <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, e.g., by <c>AddMapleResult</c>), or else
        ///     <see cref="MapleResultHttpClientOptions.Default" />. The instance becomes read-only.
        /// </param>
        /// <param name="cancellationToken">The token that cancels the reading of the content; it does not cancel the request.</param>
        /// <returns>
        ///     A task with the value of a successful response, or the default value of <typeparamref name="T" /> for a response without
        ///     one, or with a failed result for any other status code, content that is not a value, and a request that failed without a
        ///     response.
        /// </returns>
        /// <remarks>
        ///     A response is mapped as by <c>ToResultFromJsonOrDefaultAsync&lt;T&gt;(options, cancellationToken)</c> of
        ///     <see cref="HttpResponseMessageExtensions" />, and then disposed. A failure without a response is mapped as
        ///     <see cref="HttpResponseMessageTaskExtensions" /> describes.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="responseTask" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     If the task gives <see langword="null" />, <see cref="MapleResultHttpClientOptions.MapStatus" /> returns a value that is not a
        ///     defined <see cref="ErrorCategory" />, <see cref="MapleResultHttpClientOptions.MapBaseUri" /> returns a relative URI, or the options
        ///     cannot be made read-only.
        /// </exception>
        /// <exception cref="OperationCanceledException">
        ///     If the request was canceled other than by the timeout of the client, or the <paramref name="cancellationToken" /> is canceled.
        /// </exception>
        public Task<Result<T?>> ToResultFromJsonOrDefaultAsync<T>(MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(responseTask);

            return ToResultOrDefaultCoreAsync<T>(responseTask, options, ProblemDetailsErrorMapper.Instance, cancellationToken);
        }

        /// <summary>
        ///     Maps the response that the task of a request gives to a <see cref="Result{T}" /> whose value may be absent, with a function
        ///     that changes the error of an error response; a request that fails without a response becomes a failed result too.
        /// </summary>
        /// <typeparam name="T">
        ///     The type of the value of a successful response. A value type gives its default value for an absent value (e.g., <c>0</c> for
        ///     an <c>int</c>), the same as for a body of <c>0</c>; read a nullable value type (e.g., <c>int?</c>) to get
        ///     <see langword="null" /> instead.
        /// </typeparam>
        /// <typeparam name="TError">The type of the body of an error response.</typeparam>
        /// <param name="mapError">
        ///     The function that changes the error of an error response; it gets the body, the context of the response and a builder with
        ///     the error of the status code. It is not called for a request without a response.
        /// </param>
        /// <param name="options">
        ///     The settings of the mapping; when <see langword="null" />, those of the request (stored under
        ///     <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, e.g., by <c>AddMapleResult</c>), or else
        ///     <see cref="MapleResultHttpClientOptions.Default" />. The instance becomes read-only.
        /// </param>
        /// <param name="cancellationToken">The token that cancels the reading of the content; it does not cancel the request.</param>
        /// <returns>
        ///     A task with the value of a successful response, or the default value of <typeparamref name="T" /> for a response without
        ///     one, or with a failed result for any other status code, content that is not a value, and a request that failed without a
        ///     response.
        /// </returns>
        /// <remarks>
        ///     A response is mapped as by <c>ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(mapError, options, cancellationToken)</c> of
        ///     <see cref="HttpResponseMessageExtensions" />, and then disposed. A failure without a response is mapped as
        ///     <see cref="HttpResponseMessageTaskExtensions" /> describes, without the function.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="responseTask" /> or the <paramref name="mapError" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     If the task gives <see langword="null" />, <see cref="MapleResultHttpClientOptions.MapStatus" /> returns a value that is not a
        ///     defined <see cref="ErrorCategory" />, or the options cannot be made read-only.
        /// </exception>
        /// <exception cref="OperationCanceledException">
        ///     If the request was canceled other than by the timeout of the client, or the <paramref name="cancellationToken" /> is canceled.
        /// </exception>
        public Task<Result<T?>> ToResultFromJsonOrDefaultAsync<T, TError>(Action<TError?, HttpErrorContext, ErrorBuilder> mapError,
            MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(responseTask);
            ArgumentNullException.ThrowIfNull(mapError);

            var errorMapper = new BuilderErrorMapper<TError>(mapError);

            return ToResultOrDefaultCoreAsync<T>(responseTask, options, errorMapper, cancellationToken);
        }

        /// <summary>
        ///     Maps the response that the task of a request gives to a <see cref="Result{T}" /> whose value may be absent, with a function
        ///     that returns the error of an error response; a request that fails without a response becomes a failed result too.
        /// </summary>
        /// <typeparam name="T">
        ///     The type of the value of a successful response. A value type gives its default value for an absent value (e.g., <c>0</c> for
        ///     an <c>int</c>), the same as for a body of <c>0</c>; read a nullable value type (e.g., <c>int?</c>) to get
        ///     <see langword="null" /> instead.
        /// </typeparam>
        /// <typeparam name="TError">The type of the body of an error response.</typeparam>
        /// <param name="mapError">
        ///     The function that returns the error of an error response; it gets the body and the context of the response. It is not
        ///     called for a request without a response.
        /// </param>
        /// <param name="options">
        ///     The settings of the mapping; when <see langword="null" />, those of the request (stored under
        ///     <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, e.g., by <c>AddMapleResult</c>), or else
        ///     <see cref="MapleResultHttpClientOptions.Default" />. The instance becomes read-only.
        /// </param>
        /// <param name="cancellationToken">The token that cancels the reading of the content; it does not cancel the request.</param>
        /// <returns>
        ///     A task with the value of a successful response, or the default value of <typeparamref name="T" /> for a response without
        ///     one, or with a failed result for any other status code, content that is not a value, and a request that failed without a
        ///     response.
        /// </returns>
        /// <remarks>
        ///     A response is mapped as by <c>ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(mapError, options, cancellationToken)</c> of
        ///     <see cref="HttpResponseMessageExtensions" />, and then disposed. A failure without a response is mapped as
        ///     <see cref="HttpResponseMessageTaskExtensions" /> describes, without the function.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="responseTask" /> or the <paramref name="mapError" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     If the task gives <see langword="null" />, the <paramref name="mapError" /> function returns <see langword="null" />,
        ///     <see cref="MapleResultHttpClientOptions.MapStatus" /> returns a value that is not a defined <see cref="ErrorCategory" />, or
        ///     the options cannot be made read-only.
        /// </exception>
        /// <exception cref="OperationCanceledException">
        ///     If the request was canceled other than by the timeout of the client, or the <paramref name="cancellationToken" /> is canceled.
        /// </exception>
        public Task<Result<T?>> ToResultFromJsonOrDefaultAsync<T, TError>(Func<TError?, HttpErrorContext, Error> mapError,
            MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(responseTask);
            ArgumentNullException.ThrowIfNull(mapError);

            var errorMapper = new FunctionErrorMapper<TError>(mapError);

            return ToResultOrDefaultCoreAsync<T>(responseTask, options, errorMapper, cancellationToken);
        }

        #endregion
    }

    #region helper methods

    private static async Task<Result> ToResultCoreAsync(Task<HttpResponseMessage> responseTask, MapleResultHttpClientOptions? options,
        ErrorMapper errorMapper, CancellationToken cancellationToken)
    {
        HttpResponseMessage? response;
        try
        {
            response = await responseTask.ConfigureAwait(false);
        }
        catch (Exception exception) when (ExceptionMapper.CanMap(exception))
        {
            var error = ExceptionMapper.Map(exception, options);
            return Result.FromError(error);
        }

        using var receivedResponse = response
            ?? throw new InvalidOperationException(NullResponseMessage);

        return await HttpResponseMessageExtensions.ToResultCoreAsync(receivedResponse, options, errorMapper, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<Result<T>> ToResultCoreAsync<T>(Task<HttpResponseMessage> responseTask, MapleResultHttpClientOptions? options,
        ErrorMapper errorMapper, CancellationToken cancellationToken)
    {
        HttpResponseMessage? response;
        try
        {
            response = await responseTask.ConfigureAwait(false);
        }
        catch (Exception exception) when (ExceptionMapper.CanMap(exception))
        {
            var error = ExceptionMapper.Map(exception, options);
            return Result<T>.FromError(error);
        }

        using var receivedResponse = response
            ?? throw new InvalidOperationException(NullResponseMessage);

        return await HttpResponseMessageExtensions.ToResultCoreAsync<T>(receivedResponse, options, errorMapper, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<Result<T?>> ToResultOrDefaultCoreAsync<T>(Task<HttpResponseMessage> responseTask, MapleResultHttpClientOptions? options,
        ErrorMapper errorMapper, CancellationToken cancellationToken)
    {
        HttpResponseMessage? response;
        try
        {
            response = await responseTask.ConfigureAwait(false);
        }
        catch (Exception exception) when (ExceptionMapper.CanMap(exception))
        {
            var error = ExceptionMapper.Map(exception, options);
            return Result<T?>.FromError(error);
        }

        using var receivedResponse = response
            ?? throw new InvalidOperationException(NullResponseMessage);

        return await HttpResponseMessageExtensions.ToValueResultCoreAsync<T>(receivedResponse, options, errorMapper, false, cancellationToken)
            .ConfigureAwait(false);
    }

    #endregion
}
