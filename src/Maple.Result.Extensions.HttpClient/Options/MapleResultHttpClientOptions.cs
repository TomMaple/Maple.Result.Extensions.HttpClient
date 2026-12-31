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
using Maple.Results.Extensions.HttpClient.Handlers;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Options;

/// <summary>
///     The settings of the mapping of an <see cref="HttpResponseMessage" /> to a result.
/// </summary>
/// <remarks>
///     <para>
///         Pass an instance to a method of <see cref="HttpResponseMessageExtensions" />, or set it on the request under
///         <see cref="RequestOptionsKey" />, so that every response of that request uses it. A call without either uses
///         <see cref="Default" />. For a client of <see cref="IHttpClientFactory" />, <c>AddMapleResult</c> of
///         <see cref="Microsoft.Extensions.DependencyInjection.MapleResultHttpClientBuilderExtensions" /> sets the options on every request
///         of the client.
///     </para>
///     <para>
///         An instance can be changed until it is first used or <see cref="MakeReadOnly" /> is called; after that, the setters throw an
///         <see cref="InvalidOperationException" />, as those of <see cref="System.Text.Json.JsonSerializerOptions" /> do. A read-only
///         instance is safe to share between threads and requests. There is no global setting: create an instance once (e.g., in a
///         static field) and reuse it.
///     </para>
/// </remarks>
public sealed class MapleResultHttpClientOptions
{
    #region consts

    private const int DefaultMaxErrorContentSize = 1024 * 1024;

    private const int DefaultMaxErrorPointersLength = 1024 * 1024;

    private const int DefaultMaxErrorTextLength = 2048;

    private const int DefaultMaxHeaderMetadataLength = 1024;

    private const string ReadOnlyMessage =
        "The options are read-only, because they were used or MakeReadOnly was called; create a new instance to change a setting.";

    private const string ReflectionJustification =
        "The reflection-based resolver is used only where reflection-based serialization is enabled (JsonSerializer.IsReflectionEnabledByDefault). "
        + "A trimmed or Native AOT application disables it by default: the options need a source-generated resolver then, and a type without "
        + "metadata is reported with a NotSupportedException that names it.";

    private const string RequestOptionsKeyName = "Maple.Results.Extensions.HttpClient.Options.MapleResultHttpClientOptions";

    #endregion

    private volatile bool _isReadOnly;

    /// <summary>
    ///     Gets or sets a function that changes every error before it is returned, e.g., to add the method of the request or a value
    ///     that is parsed from a header of the response.
    /// </summary>
    /// <value>The function, or <see langword="null" /> (the default) for none.</value>
    /// <remarks>
    ///     It runs last: after the body was mapped and after the <see cref="HttpResponseStatus" />, the retry hint and the
    ///     entries of <see cref="MetadataFromHeaders" /> were added, so what it sets is kept. It runs for every error that a method returns for a
    ///     response, also for the errors of <see cref="HttpClientErrors" />. An exception that it throws is not caught. It may run on a
    ///     thread-pool thread, without the <see cref="System.Threading.SynchronizationContext" /> of the caller (see
    ///     <see cref="HttpResponseMessageExtensions" />).
    /// </remarks>
    /// <exception cref="InvalidOperationException">If the value is set on a read-only instance.</exception>
    public Action<HttpErrorContext, ErrorBuilder>? ConfigureError
    {
        get;
        set
        {
            EnsureMutable();

            field = value;
        }
    }

    /// <summary>
    ///     Gets the read-only instance with the default settings, used by a call that has no options of its own.
    /// </summary>
    public static MapleResultHttpClientOptions Default { get; } = CreateDefault();

    /// <summary>
    ///     Gets or sets the naming policy that changes the names in the keys of the <c>errors</c> object of ASP.NET Core
    ///     (<c>ValidationProblemDetails</c>) when they are turned into JSON Pointers, e.g., <see cref="JsonNamingPolicy.CamelCase" />.
    /// </summary>
    /// <value>The policy, or <see langword="null" /> (the default) to keep the case of the keys.</value>
    /// <remarks>
    ///     <para>
    ///         ASP.NET Core writes the errors of a model as an object whose keys are the names of the .NET properties (e.g.,
    ///         <c>Items[0].Name</c>), not the names of the JSON input. Each key becomes a pointer segment by segment
    ///         (<c>/Items/0/Name</c>); the policy is applied to each name, never to an index, so camel case gives <c>/items/0/name</c>. The
    ///         keys of the binding errors of <i>System.Text.Json</i> (e.g., <c>$.items[0].name</c>) are read the same way.
    ///     </para>
    ///     <para>
    ///         The pointers of the <c>errors</c> array of <i>RFC 9457</i> are pointers already: they are never changed. An exception that
    ///         the policy throws is not caught.
    ///     </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">If the value is set on a read-only instance.</exception>
    public JsonNamingPolicy? ErrorKeyNamingPolicy
    {
        get;
        set
        {
            EnsureMutable();

            field = value;
        }
    }

    /// <summary>
    ///     Gets the members of a problem details body that are read as extension items of its error, e.g., a <c>Quota</c> of the application
    ///     from the member <c>quota</c>.
    /// </summary>
    /// <value>The types of the items, each with the name of its member. Empty by default.</value>
    /// <remarks>
    ///     <para>
    ///         An item that is read here is typed while the response is mapped, so <see cref="ConfigureError" /> and code that enumerates
    ///         <see cref="Error.Extensions" /> find it. A public item can also be left to <see cref="MetadataFromBody" />, by its name: the
    ///         core then reads it when the code asks for it (<see cref="Error.TryGet{T}" />). <see cref="BodyExtensionRegistry" /> has the
    ///         rules.
    ///     </para>
    ///     <para>The registry becomes read-only together with this instance.</para>
    /// </remarks>
    public BodyExtensionRegistry ExtensionsFromBody { get; } = new();

    /// <summary>
    ///     Gets or sets a value that tells whether an error of <see cref="HttpClientErrors" /> stores the message of its exception, in
    ///     its <see cref="ExceptionInfo" /> item.
    /// </summary>
    /// <value><see langword="true" /> to store the message; the default is <see langword="false" />.</value>
    /// <remarks>
    ///     <para>
    ///         The detail of such an error is a fixed text, and the type of the exception is always stored
    ///         (<see cref="ExceptionInfo.TypeName" />). The message says more, e.g., the path in the content where the reading
    ///         stopped, but it is not safe to pass on: the message of a <see cref="JsonException" /> names the expected .NET type and can
    ///         repeat a part of the content, and the message of an exception of <see cref="System.Net.Http.HttpClient" /> can name the host
    ///         and the port. The item is internal, so a service that passes the error on does not write it into its response, but it is in the
    ///         logs and in what is sent to another .NET process.
    ///     </para>
    ///     <para>Only the message of the exception that was mapped is stored, not those of its inner exceptions; an empty message is not.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">If the value is set on a read-only instance.</exception>
    public bool IncludeExceptionMessage
    {
        get;
        set
        {
            EnsureMutable();

            field = value;
        }
    }

    /// <summary>
    ///     Gets or sets the options that read the content of a response as <i>JSON</i>: the value of a successful result and the body of
    ///     an error as a type of the caller.
    /// </summary>
    /// <value>The options; the default is <see cref="System.Text.Json.JsonSerializerOptions.Web" />.</value>
    /// <remarks>
    ///     <para>
    ///         The types are read through <see cref="System.Text.Json.JsonSerializerOptions.GetTypeInfo(Type)" />. Where reflection-based
    ///         serialization is enabled (the default, except in a trimmed or Native AOT application), any type can be read, and options
    ///         without a <see cref="System.Text.Json.JsonSerializerOptions.TypeInfoResolver" /> get the reflection-based one, as the
    ///         <see cref="JsonSerializer" /> does.
    ///     </para>
    ///     <para>
    ///         A trimmed or Native AOT application sets options with a source-generated resolver (a
    ///         <see cref="System.Text.Json.Serialization.JsonSerializerContext" />) that has the types it reads. A type without metadata
    ///         is reported with a <see cref="NotSupportedException" />.
    ///     </para>
    ///     <para>The options become read-only together with this instance.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">If the value is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">If the value is set on a read-only instance.</exception>
    public JsonSerializerOptions JsonSerializerOptions
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            EnsureMutable();

            field = value;
        }
    } = GetWebJsonSerializerOptions();

    /// <summary>
    ///     Gets or sets a function that chooses the base URI against which a relative <c>type</c> or <c>instance</c> of a problem details
    ///     body (e.g., <c>out-of-credit</c>) is resolved.
    /// </summary>
    /// <value>
    ///     The function, or <see langword="null" /> (the default) to resolve against the URI of the request, without its username, password
    ///     and query.
    /// </value>
    /// <remarks>
    ///     <para>
    ///         The function gets the URI of the request without its username, password and query, which can be credentials, and returns an
    ///         absolute URI. The scheme, the host, the port and the path of that URI become a part of the error, which is logged and sent on:
    ///         set the function when one of them is not for others, e.g., a token in the path or the name of an internal host. With
    ///         <see langword="null" /> as its result, the reference is not resolved and counts as invalid: such a <c>type</c> is
    ///         <c>about:blank</c>, and such an <c>instance</c> is none. Return <see langword="null" /> for this, not <c>about:blank</c>: that
    ///         is an absolute URI, so the reference is resolved against it (e.g., to <c>about:out-of-credit</c>).
    ///     </para>
    ///     <para>
    ///         It is called for each relative reference that does not start with <c>/</c>, when the URI of the request is known. An absolute
    ///         URI and a reference that starts with <c>/</c> are kept as sent.
    ///     </para>
    ///     <para>
    ///         A relative URI as its result makes the method that maps the response throw an <see cref="InvalidOperationException" />, and an
    ///         exception that the function throws is not caught. It may run on a thread-pool thread, without the
    ///         <see cref="System.Threading.SynchronizationContext" /> of the caller (see <see cref="HttpResponseMessageExtensions" />).
    ///     </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">If the value is set on a read-only instance.</exception>
    public Func<Uri, Uri?>? MapBaseUri
    {
        get;
        set
        {
            EnsureMutable();

            field = value;
        }
    }

    /// <summary>
    ///     Gets or sets a function that chooses the category of an error from the status code of the response.
    /// </summary>
    /// <value>The function, or <see langword="null" /> (the default) to use <see cref="GetDefaultCategory" /> for every status code.</value>
    /// <remarks>
    ///     <para>
    ///         When the function returns <see langword="null" />, <see cref="GetDefaultCategory" /> decides, so it has to name only the
    ///         status codes that it reads differently. It is not called for a success status code. The status code of the response decides
    ///         the category; the <c>status</c> member of a problem details body is not read (it is advisory, <i>RFC 9457</i>, section
    ///         3.1.2). The exception is problem details of a success, which <see cref="MapSuccessProblemDetailsAsError" /> maps to an error:
    ///         the function then gets the <c>status</c> member of the body, when it is an error code (400 to 599).
    ///     </para>
    ///     <para>
    ///         A value that is not a defined <see cref="ErrorCategory" /> makes the method that maps the response throw an
    ///         <see cref="InvalidOperationException" />, and an exception that the function throws is not caught. It may run on a
    ///         thread-pool thread, without the <see cref="System.Threading.SynchronizationContext" /> of the caller (see
    ///         <see cref="HttpResponseMessageExtensions" />).
    ///     </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">If the value is set on a read-only instance.</exception>
    public Func<HttpStatusCode, ErrorCategory?>? MapStatus
    {
        get;
        set
        {
            EnsureMutable();

            field = value;
        }
    }

    /// <summary>
    ///     Gets or sets a value that tells whether a response with a success status code and a problem details body
    ///     (<c>application/problem+json</c>) is an error.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> (the default) to map such a response to an error; <see langword="false" /> to read it as a success.
    /// </value>
    /// <remarks>
    ///     <para>
    ///         A server that sends problem details states that the body is a problem, whatever the status code says. Every method of
    ///         <see cref="HttpResponseMessageExtensions" /> maps such a response as an error response, with the <c>mapError</c> function of
    ///         the caller when there is one. Set it to <see langword="false" /> to let the status code alone decide: a <c>200</c> with
    ///         problem details is then a success, and <c>ToResultFromJsonAsync&lt;T&gt;</c> reads its body as the value, which usually
    ///         gives an empty value or <see cref="HttpClientErrors.InvalidSuccessContent" />. Only the media type decides, exactly
    ///         <c>application/problem+json</c> (its case and its parameters ignored): never <c>application/json</c> or another <c>+json</c>
    ///         type, which are those of a normal success, and never the members of the body. The body is read up to
    ///         <see cref="MaxErrorContentSize" />.
    ///     </para>
    ///     <para>
    ///         The <c>status</c> member of the body plays the part of the status code of an error response, when it is an error code (400
    ///         to 599): it gives the category (with <see cref="MapStatus" />), the title of an error without one, and decides whether the
    ///         retry hint of the headers (e.g., <c>Retry-After</c>) is read. Without such a status, or when the body cannot be read as a
    ///         <i>JSON</i> object or is longer than the limit, the error has the category <see cref="ErrorCategory.Failure" />, the title “The
    ///         response reports a problem.” and no hint of the headers. The hint of the body (<c>retryAfter</c> and <c>retryable</c>) needs no
    ///         such status.
    ///     </para>
    ///     <para>
    ///         The <see cref="HttpResponseStatus" /> of the error has the success status code that was received, and the <c>status</c> member
    ///         when it is a status code (100 to 599). The
    ///         <see cref="HttpErrorContext" /> has both (<see cref="HttpErrorContext.StatusCode" />,
    ///         <see cref="HttpErrorContext.ProblemStatusCode" />). An error response is not affected: its status code decides.
    ///     </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">If the value is set on a read-only instance.</exception>
    public bool MapSuccessProblemDetailsAsError
    {
        get;
        set
        {
            EnsureMutable();

            field = value;
        }
    } = true;

    /// <summary>
    ///     Gets or sets the greatest size of the body of an error that is read, in bytes; a longer body is not parsed.
    /// </summary>
    /// <value>The size, or <see langword="null" /> for no limit; the default is 1 048 576 (1 MiB).</value>
    /// <remarks>
    ///     <para>
    ///         The body of another service is not trusted, and a proxy can answer with a large error page. The read stops one byte after
    ///         the limit: a longer body gives the error of the status code alone, as a response without a body does, and
    ///         <see cref="HttpErrorContext.IsContentTruncated" /> is <see langword="true" />. The headers are still read (the retry hint,
    ///         <see cref="MetadataFromHeaders" />), <see cref="ConfigureError" /> runs, and a <c>mapError</c> function gets
    ///         <see langword="null" /> for the body. <see cref="HttpErrorContext.Content" /> holds the start of the body.
    ///     </para>
    ///     <para>
    ///         The bytes are counted as the stream of the content gives them: after a decompression of the handler, before the decoding of
    ///         the character set. <c>Content-Length</c> is not used. It does not apply to the body of a success, apart from problem details
    ///         that <see cref="MapSuccessProblemDetailsAsError" /> maps to an error: a longer one is then an error without a status.
    ///     </para>
    ///     <para>
    ///         By default (<see cref="System.Net.Http.HttpCompletionOption.ResponseContentRead" />), <see cref="System.Net.Http.HttpClient" />
    ///         has buffered the whole body before it is mapped, up to its own limit for every body,
    ///         <see cref="System.Net.Http.HttpClient.MaxResponseContentBufferSize" />: this limit then keeps the text and what is read from
    ///         it small. With <see cref="System.Net.Http.HttpCompletionOption.ResponseHeadersRead" />, it stops the read itself.
    ///     </para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">If the value is zero or negative.</exception>
    /// <exception cref="InvalidOperationException">If the value is set on a read-only instance.</exception>
    public int? MaxErrorContentSize
    {
        get;
        set
        {
            if (value is { } size)
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size, nameof(value));

            EnsureMutable();

            field = value;
        }
    } = DefaultMaxErrorContentSize;

    /// <summary>
    ///     Gets or sets the greatest total length of the pointers that the error details of one body have, in characters
    ///     (<see cref="char" /> values); an error detail whose pointer does not fit is kept without it.
    /// </summary>
    /// <value>The length, or <see langword="null" /> for no limit; the default is 1,048,576.</value>
    /// <remarks>
    ///     <para>
    ///         The <c>errors</c> object of ASP.NET Core has a key once for all its messages, while each message becomes an
    ///         <see cref="ErrorDetail" /> with the pointer of the key. The pointer is repeated wherever the error is written (e.g., a log), so
    ///         without a limit a small body with a long key and many messages makes an error that is many times larger, up to more than the
    ///         memory holds. Use <see langword="null" /> only for a service that you trust.
    ///     </para>
    ///     <para>
    ///         The pointers are counted in the order of the body, for this object and for the array of <i>RFC 9457</i>. A pointer is never cut,
    ///         as a part of it would point to something else: <see cref="ErrorDetail.PropertyPointer" /> is <see langword="null" /> when the
    ///         pointer would exceed the limit, and a shorter one after it can still fit. The messages are all kept.
    ///     </para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">If the value is zero or negative.</exception>
    /// <exception cref="InvalidOperationException">If the value is set on a read-only instance.</exception>
    public int? MaxErrorPointersLength
    {
        get;
        set
        {
            if (value is { } length)
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length, nameof(value));

            EnsureMutable();

            field = value;
        }
    } = DefaultMaxErrorPointersLength;

    /// <summary>
    ///     Gets or sets the greatest length of a text that is read from the body of an error, in characters (<see cref="char" /> values);
    ///     a longer text is cut.
    /// </summary>
    /// <value>The length, or <see langword="null" /> for no limit; the default is 2048.</value>
    /// <remarks>
    ///     <para>
    ///         It applies to every text of a problem details body that becomes a part of the error: the <c>title</c>, the <c>detail</c>, the
    ///         detail of each item of <c>errors</c>, the parameters of a template, and every text inside another member that is kept
    ///         (e.g., <c>traceId</c>, or a text in an object that <see cref="ExtensionsFromBody" /> or <see cref="MetadataFromBody" /> accepts), at
    ///         any depth. It does not
    ///         apply to the value of a successful response, to the text of the body in <see cref="HttpErrorContext.Content" />, or to the
    ///         names of members and the identifiers (<c>type</c>, <c>instance</c>, a pointer, the identifier of a template).
    ///     </para>
    ///     <para>
    ///         The body of another service is not trusted, and the error is logged and written into problem details: the limit keeps a server
    ///         from filling them. A cut does not split a surrogate pair, and white space that it leaves at the end is trimmed; a
    ///         <c>title</c> or a <c>detail</c> that is blank after the cut counts as missing. Control characters are kept, as <i>JSON</i>
    ///         allows them in a text (e.g., a line break in a detail).
    ///     </para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">If the value is zero or negative.</exception>
    /// <exception cref="InvalidOperationException">If the value is set on a read-only instance.</exception>
    public int? MaxErrorTextLength
    {
        get;
        set
        {
            if (value is { } length)
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length, nameof(value));

            EnsureMutable();

            field = value;
        }
    } = DefaultMaxErrorTextLength;

    /// <summary>
    ///     Gets or sets the greatest length of a value that an entry of <see cref="MetadataFromHeaders" /> stores, in characters
    ///     (<see cref="char" /> values); a longer value is cut.
    /// </summary>
    /// <value>The length, or <see langword="null" /> for no limit; the default is 1024.</value>
    /// <remarks>
    ///     A header of a response is not trusted, and the metadata of an error is logged and written into problem details: the limit
    ///     keeps a server from filling them. The default is 1024 characters, which holds an identifier and also a longer header that an
    ///     application stores as text, e.g., a challenge of <c>WWW-Authenticate</c> or a <c>Link</c>. The headers of one response are
    ///     limited by the handler too (<see cref="System.Net.Http.SocketsHttpHandler.MaxResponseHeadersLength" />, 64 KB by default). A
    ///     cut does not split a surrogate pair, and white space that it leaves at the end is trimmed.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">If the value is zero or negative.</exception>
    /// <exception cref="InvalidOperationException">If the value is set on a read-only instance.</exception>
    public int? MaxHeaderMetadataLength
    {
        get;
        set
        {
            if (value is { } length)
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length, nameof(value));

            EnsureMutable();

            field = value;
        }
    } = DefaultMaxHeaderMetadataLength;

    /// <summary>
    ///     Gets the members of a problem details body that are kept as the metadata of its error, e.g., <c>orderId</c>.
    /// </summary>
    /// <value>The names, the functions over the name and the types that accept a member. Empty by default.</value>
    /// <remarks>
    ///     <para>
    ///         Apart from <c>traceId</c> and the retry hint (<c>retryAfter</c> and <c>retryable</c>), which are read by default, a member
    ///         that is not a standard one is dropped unless an entry accepts it; <see cref="BodyMetadataFilter" /> has the rules. A member that
    ///         the code reads as an extension item is added to <see cref="ExtensionsFromBody" />. A member
    ///         that needs more (e.g., another key, or a value that is parsed) is read in <see cref="ConfigureError" /> from
    ///         <see cref="HttpErrorContext.Content" />.
    ///     </para>
    ///     <para>The filter becomes read-only together with this instance.</para>
    /// </remarks>
    public BodyMetadataFilter MetadataFromBody { get; } = new();

    /// <summary>
    ///     Gets the headers of a response that are stored in the metadata of its error, e.g., the identifier that the server gave the
    ///     request.
    /// </summary>
    /// <value>The entries: each has the key of the metadata and the names of one or more headers. Empty by default.</value>
    /// <remarks>
    ///     <para>
    ///         Apart from the headers that are read by default (e.g., <c>Retry-After</c> and <c>retry-after-ms</c> for the retry hint), no
    ///         header is stored unless an entry names it. An entry stores the first of its headers that has a value, as a
    ///         <see cref="string" /> of at most
    ///         <see cref="MaxHeaderMetadataLength" /> characters, on every error that is mapped from a response;
    ///         <see cref="HeaderMetadataCollection" /> has the rules. A header that needs more than its text (e.g., a value that is
    ///         parsed, or one that depends on the status code) is read in <see cref="ConfigureError" />.
    ///     </para>
    ///     <para>The entries become read-only together with this instance.</para>
    /// </remarks>
    public HeaderMetadataCollection MetadataFromHeaders { get; } = new();

    /// <summary>
    ///     Gets the reset headers of the rate limits of an API that are read as the retry hint of an error, e.g., the
    ///     <c>x-ratelimit-reset</c> of GitHub, each with its format and the header that says whether the limit is used up.
    /// </summary>
    /// <value>The entries, in the order in which they are read. Empty by default.</value>
    /// <remarks>
    ///     <para>
    ///         A reset is read on the status codes of <see cref="RateLimitResetStatusCodes" />, only when <c>retry-after-ms</c>,
    ///         <c>x-ms-retry-after-ms</c> and <c>Retry-After</c> gave no hint, and only when its remaining header is <c>0</c>, so that
    ///         an error is retryable only when the limit is used up. The first entry that counts and can be read is the hint;
    ///         <see cref="RateLimitResetCollection" /> has the rules, and <see cref="RateLimitResetFormat" /> the formats.
    ///     </para>
    ///     <para>The entries become read-only together with this instance.</para>
    /// </remarks>
    public RateLimitResetCollection RateLimitResets { get; } = new();

    /// <summary>
    ///     Gets the status codes of an error response on which the resets of <see cref="RateLimitResets" /> are read as its retry hint.
    /// </summary>
    /// <value>The status codes; 408, 413, 429, 502, 503 and 504 by default.</value>
    /// <remarks>
    ///     <para>
    ///         APIs send the headers of their rate limits on every response, so a reset is read only where the status code can mean that a
    ///         limit is used up. Add a code for an API that answers a used up limit with it, e.g., 403 for GitHub;
    ///         <see cref="RateLimitResetStatusCodeCollection" /> has the rules. The headers <c>retry-after-ms</c>, <c>x-ms-retry-after-ms</c>
    ///         and <c>Retry-After</c> do not depend on it: they are read on every 4xx and 5xx.
    ///     </para>
    ///     <para>The collection becomes read-only together with this instance.</para>
    /// </remarks>
    public RateLimitResetStatusCodeCollection RateLimitResetStatusCodes { get; } = new();

    /// <summary>
    ///     Gets the key under which an instance is stored in the options of a request (<see cref="HttpRequestMessage.Options" />), for the
    ///     responses of that request.
    /// </summary>
    /// <remarks>
    ///     A method of <see cref="HttpResponseMessageExtensions" /> uses its <c>options</c> argument; without one, the instance of the
    ///     request of the response; without that, <see cref="Default" />. <c>AddMapleResult</c> of
    ///     <see cref="Microsoft.Extensions.DependencyInjection.MapleResultHttpClientBuilderExtensions" /> sets it on every request of a
    ///     client that has none yet.
    /// </remarks>
    public static HttpRequestOptionsKey<MapleResultHttpClientOptions> RequestOptionsKey { get; } = new(RequestOptionsKeyName);

    /// <summary>
    ///     Gets or sets the clock that gives the time when a response was received, from which a delay of its retry hint (e.g., of its
    ///     <c>Retry-After</c> header) counts.
    /// </summary>
    /// <value>
    ///     The clock, or <see langword="null" /> (the default) for the <see cref="System.TimeProvider" /> of the service provider of a client
    ///     with <c>AddMapleResult</c>, or else <see cref="System.TimeProvider.System" />.
    /// </value>
    /// <remarks>
    ///     <para>
    ///         On every 4xx and 5xx, the first of the headers <c>retry-after-ms</c>, <c>x-ms-retry-after-ms</c> and <c>Retry-After</c> that can
    ///         be parsed becomes the retry hint of the error, a <c>RetryAfter</c> of <i>Maple.Result.Extensions.Resilience.Abstractions</i>. A delay (e.g.,
    ///         <c>Retry-After: 120</c> or <c>retry-after-ms: 1500</c>) counts from the moment the response was received (<i>RFC 9110</i>,
    ///         section 10.2.3), so the hint stores that moment plus the delay too. A date (e.g.,
    ///         <c>Retry-After: Wed, 21 Oct 2026 07:28:00 GMT</c>) minus the <c>Date</c> header of the response counts from the same
    ///         moment, so that a difference of the clock of the server and this clock does not change the wait; without a <c>Date</c>,
    ///         or with an <c>Age</c> (a response from a cache), the date is stored as it is and needs no clock.
    ///     </para>
    ///     <para>
    ///         The handler of <c>AddMapleResult</c> (see <see cref="Microsoft.Extensions.DependencyInjection.MapleResultHttpClientBuilderExtensions" />)
    ///         reads the clock when the response arrives. Without it, the method that maps the response reads the clock once, before the
    ///         content is read, so the time of reading the body is not added to the wait.
    ///     </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">If the value is set on a read-only instance.</exception>
    public TimeProvider? TimeProvider
    {
        get;
        set
        {
            EnsureMutable();

            field = value;
        }
    }

    /// <summary>
    ///     Returns the category that a status code of an error response is read as by default.
    /// </summary>
    /// <param name="statusCode">The status code of the response.</param>
    /// <returns>The category.</returns>
    /// <remarks>
    ///     <para>
    ///         400, 413, 414 and 431 are <see cref="ErrorCategory.Validation" />; 401 is <see cref="ErrorCategory.Unauthenticated" />; 403 is
    ///         <see cref="ErrorCategory.PermissionDenied" />; 404 and 410 are <see cref="ErrorCategory.NotFound" />; 408 and 504 are
    ///         <see cref="ErrorCategory.Timeout" />; 409, 412 and 423 are <see cref="ErrorCategory.Conflict" />; 429 is
    ///         <see cref="ErrorCategory.LimitExceeded" />; 501 is <see cref="ErrorCategory.NotImplemented" />; 502 and 503 are
    ///         <see cref="ErrorCategory.Unavailable" />; 500, any other 5xx code and any code outside 100–599 are
    ///         <see cref="ErrorCategory.Critical" />; 422 and any other 1xx, 2xx, 3xx or 4xx code are <see cref="ErrorCategory.Failure" />.
    ///     </para>
    ///     <para>
    ///         This is the mapping of the problem details format of Maple.Result (see
    ///         <see href="https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#category-and-status" />). A server
    ///         error is never read as <see cref="ErrorCategory.Failure" />, which is an expected error. A code outside 100–599 is invalid,
    ///         and a client processes it as a 5xx (<i>RFC 9110</i>, section 15): implementations use 600–999 for statuses that are not
    ///         HTTP ones, e.g., the errors of a library.
    ///     </para>
    /// </remarks>
    public static ErrorCategory GetDefaultCategory(HttpStatusCode statusCode)
    {
        var code = (int)statusCode;

        return code switch
        {
            400 or 413 or 414 or 431 => ErrorCategory.Validation,
            401 => ErrorCategory.Unauthenticated,
            403 => ErrorCategory.PermissionDenied,
            404 or 410 => ErrorCategory.NotFound,
            408 or 504 => ErrorCategory.Timeout,
            409 or 412 or 423 => ErrorCategory.Conflict,
            429 => ErrorCategory.LimitExceeded,
            501 => ErrorCategory.NotImplemented,
            502 or 503 => ErrorCategory.Unavailable,
            // Any other 5xx code, and an invalid code (outside 100–599), which a client processes as a 5xx (RFC 9110, section 15).
            < 100 or >= 500 => ErrorCategory.Critical,
            _ => ErrorCategory.Failure
        };
    }

    /// <summary>
    ///     Makes the instance read-only, so that it can be shared safely; calling it again does nothing.
    /// </summary>
    /// <remarks>
    ///     The <see cref="ExtensionsFromBody" />, the <see cref="JsonSerializerOptions" />, the <see cref="MetadataFromBody" />, the
    ///     <see cref="MetadataFromHeaders" />, the <see cref="RateLimitResets" /> and the <see cref="RateLimitResetStatusCodes" /> become
    ///     read-only too. A method of <see cref="HttpResponseMessageExtensions" /> calls this for the options that it uses.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    ///     If the <see cref="JsonSerializerOptions" /> have no <see cref="System.Text.Json.JsonSerializerOptions.TypeInfoResolver" /> and
    ///     reflection-based serialization is disabled (e.g., in a Native AOT application).
    /// </exception>
    public void MakeReadOnly()
    {
        if (_isReadOnly)
            return;

        MakeJsonSerializerOptionsReadOnly(JsonSerializerOptions);
        ExtensionsFromBody.MakeReadOnly();
        MetadataFromBody.MakeReadOnly();
        MetadataFromHeaders.MakeReadOnly();
        RateLimitResets.MakeReadOnly();
        RateLimitResetStatusCodes.MakeReadOnly();
        _isReadOnly = true;
    }

    #region internal methods

    /// <summary>
    ///     Returns new options that can be changed, with the settings and the entries of these options; the collections are new
    ///     instances, and the <see cref="JsonSerializerOptions" />, the functions and the <see cref="TimeProvider" /> are shared.
    /// </summary>
    internal MapleResultHttpClientOptions Copy()
    {
        var copy = new MapleResultHttpClientOptions
        {
            ConfigureError = ConfigureError,
            ErrorKeyNamingPolicy = ErrorKeyNamingPolicy,
            IncludeExceptionMessage = IncludeExceptionMessage,
            JsonSerializerOptions = JsonSerializerOptions,
            MapBaseUri = MapBaseUri,
            MapStatus = MapStatus,
            MapSuccessProblemDetailsAsError = MapSuccessProblemDetailsAsError,
            MaxErrorContentSize = MaxErrorContentSize,
            MaxErrorPointersLength = MaxErrorPointersLength,
            MaxErrorTextLength = MaxErrorTextLength,
            MaxHeaderMetadataLength = MaxHeaderMetadataLength,
            TimeProvider = TimeProvider
        };

        copy.ExtensionsFromBody.CopyFrom(ExtensionsFromBody);
        copy.MetadataFromBody.CopyFrom(MetadataFromBody);
        copy.MetadataFromHeaders.CopyFrom(MetadataFromHeaders);
        copy.RateLimitResets.CopyFrom(RateLimitResets);
        copy.RateLimitResetStatusCodes.CopyFrom(RateLimitResetStatusCodes);

        return copy;
    }

    /// <summary>
    ///     Returns the base URI of a relative reference in the body of the response: the <paramref name="requestUri" /> without its user
    ///     information and its query, or the URI that <see cref="MapBaseUri" /> chooses for it.
    /// </summary>
    /// <param name="requestUri">The URI of the request, which is absolute.</param>
    /// <returns>The base URI, or <see langword="null" /> if <see cref="MapBaseUri" /> returns none.</returns>
    /// <exception cref="InvalidOperationException">If <see cref="MapBaseUri" /> returns a relative URI.</exception>
    internal Uri? GetBaseUri(Uri requestUri)
    {
        // Both can hold credentials (e.g., an API key), and the error is logged and sent on. The reference #x would keep the two, and any
        // other one the user information. Uri.GetComponents throws for a Uri that is not canonicalized; UriBuilder does not.
        var baseUriBuilder = new UriBuilder(requestUri)
        {
            UserName = string.Empty,
            Password = string.Empty,
            Query = string.Empty
        };

        var baseUri = baseUriBuilder.Uri;
        if (MapBaseUri is null)
            return baseUri;

        var mappedUri = MapBaseUri(baseUri);
        if (mappedUri is { IsAbsoluteUri: false })
        {
            throw new InvalidOperationException(
                $"The function ‘{nameof(MapBaseUri)}’ of the options returned a relative URI; it has to return an absolute URI, or null.");
        }

        return mappedUri;
    }

    /// <summary>
    ///     Returns the category of the <paramref name="statusCode" />: the one that <see cref="MapStatus" /> chooses, or the one of
    ///     <see cref="GetDefaultCategory" />.
    /// </summary>
    /// <exception cref="InvalidOperationException">If <see cref="MapStatus" /> returns a value that is not a defined category.</exception>
    internal ErrorCategory GetCategory(HttpStatusCode statusCode)
    {
        if (MapStatus?.Invoke(statusCode) is not { } category)
            return GetDefaultCategory(statusCode);

        if (!Enum.IsDefined(category))
        {
            var code = (int)statusCode;

            throw new InvalidOperationException(
                $"The function ‘{nameof(MapStatus)}’ of the options returned ‘{category}’ for the status code {code}, "
                + "which is not a defined error category.");
        }

        return category;
    }

    /// <summary>
    ///     Returns the options of a call for a request without a response, read-only: the <paramref name="options" /> argument; without
    ///     one, the options of the request that the handler of <c>AddMapleResult</c> remembered for the <paramref name="exception" /> or one
    ///     of its inner exceptions; without those, <see cref="Default" />.
    /// </summary>
    internal static MapleResultHttpClientOptions Resolve(Exception exception, MapleResultHttpClientOptions? options)
    {
        options ??= ExceptionOptions.Find(exception) ?? Default;
        options.MakeReadOnly();

        return options;
    }

    /// <summary>
    ///     Returns the options of a call, read-only: the <paramref name="options" /> argument; without one, the instance stored on the
    ///     request of the <paramref name="response" /> under <see cref="RequestOptionsKey" />; without that, <see cref="Default" />.
    /// </summary>
    internal static MapleResultHttpClientOptions Resolve(HttpResponseMessage response, MapleResultHttpClientOptions? options)
    {
        if (options is null)
            options = GetRequestOptions(response) ?? Default;

        options.MakeReadOnly();

        return options;
    }

    #endregion

    #region helper methods

    private static MapleResultHttpClientOptions CreateDefault()
    {
        var options = new MapleResultHttpClientOptions();
        options.MakeReadOnly();

        return options;
    }

    private void EnsureMutable()
    {
        if (_isReadOnly)
            throw new InvalidOperationException(ReadOnlyMessage);
    }

    private static MapleResultHttpClientOptions? GetRequestOptions(HttpResponseMessage response)
    {
        var request = response.RequestMessage;
        if (request is null)
            return null;

        return request.Options.TryGetValue(RequestOptionsKey, out var options)
            ? options
            : null;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode", Justification = ReflectionJustification)]
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = ReflectionJustification)]
    private static JsonSerializerOptions GetWebJsonSerializerOptions()
    {
        // The shared instance has the reflection-based resolver where reflection is enabled, and an empty one elsewhere.
        return JsonSerializerOptions.Web;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode", Justification = ReflectionJustification)]
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = ReflectionJustification)]
    private static void MakeJsonSerializerOptionsReadOnly(JsonSerializerOptions jsonSerializerOptions)
    {
        if (jsonSerializerOptions.IsReadOnly)
            return;

        // As the JsonSerializer does on first use: options without a resolver get the reflection-based one where reflection is enabled.
        // Elsewhere they are rejected, with an exception that asks for a resolver.
        jsonSerializerOptions.MakeReadOnly(JsonSerializer.IsReflectionEnabledByDefault);
    }

    #endregion
}
