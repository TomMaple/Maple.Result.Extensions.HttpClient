# Requests Without a Response

How a request that fails before there is a response (no connection, a name that cannot be resolved, the timeout of the client) becomes a failed result too: call the method on the task of the request instead of on its response.

## Contents
* [The call](#the-call)
* [The response is disposed](#the-response-is-disposed)
* [RequestFailed](#requestfailed)
* [Did the request reach the server?](#did-the-request-reach-the-server)
* [A status code without a response](#a-status-code-without-a-response)
* [RequestTimedOut](#requesttimedout)
* [A connection that drops inside the body](#a-connection-that-drops-inside-the-body)
* [A compressed body that is corrupt](#a-compressed-body-that-is-corrupt)
* [What propagates](#what-propagates)
* [The options](#the-options)
* [The message of the exception](#the-message-of-the-exception)
* [In a browser](#in-a-browser)

## The call
The overloads of `ToResultAsync`, `ToResultFromJsonAsync` and `ToResultFromJsonOrDefaultAsync` ([An absent value](mapping-responses.md#an-absent-value)) exist for `Task<HttpResponseMessage>` too, with the same arguments:

```csharp
var result = await httpClient.GetAsync($"orders/{id}", cancellationToken)
    .ToResultFromJsonAsync<Order>(cancellationToken: cancellationToken);
```

A response is mapped as [Mapping Responses](mapping-responses.md) and [Custom Error Bodies](custom-error-bodies.md) describe; a failure without a response becomes [RequestFailed](#requestfailed) or [RequestTimedOut](#requesttimedout).

The two ways to write the call both compile, and differ:

| Call | A failure without a response | The response |
| --- | --- | --- |
| `await httpClient.GetAsync(…).ToResultAsync()` | A failed result | Disposed by the method |
| `(await httpClient.GetAsync(…)).ToResultAsync()`, or `using var response = await …;` then `response.ToResultAsync()` | The exception of `HttpClient` | Disposed by the caller |

The `cancellationToken` of the method cancels the reading of the content only: pass the token to the request too, as above.

## The response is disposed
The caller never gets the response, so the method disposes it in every case: after a success, after an error, and when the reading of the content or a `mapError` function throws. `HttpErrorContext.Response` is valid only inside `mapError` and `ConfigureError`; read what an error needs from it there (e.g., a header), not later.

## RequestFailed
An `HttpRequestException` becomes the error `HttpClientErrors.RequestFailed`, of the category `Unavailable`, as *Microsoft.Extensions.Http.Resilience* treats every `HttpRequestException` as transient. Its detail is a fixed text for the `HttpRequestError` of the exception, which is stored as the `HttpRequestFailure` item; the type of the exception is in the `ExceptionInfo` item. There is no `HttpResponseStatus`.

| `HttpRequestError` | Detail | Retryable |
| --- | --- | --- |
| `NameResolutionError` | The name of the host could not be resolved. | yes |
| `ConnectionError` | A connection to the server could not be established. | yes |
| `SecureConnectionError` | A secure connection to the server could not be established. | yes |
| `ProxyTunnelError` | A tunnel through the proxy could not be established. | yes |
| `ResponseEnded` | The response ended before it was complete. | yes |
| `InvalidResponse` | The response is not valid HTTP. | yes |
| `HttpProtocolError` | An HTTP/2 or HTTP/3 protocol error occurred. | yes |
| `UserAuthenticationError` | The authentication failed. | yes |
| `ConfigurationLimitExceeded` | The response exceeded a limit that is configured for the client. | no |
| `VersionNegotiationError` | The requested version of HTTP could not be negotiated. | no |
| `ExtendedConnectNotSupported` | The server does not support the extended CONNECT method. | no |
| `Unknown` | none, and no `HttpRequestFailure` item | yes |

.NET reports the three that are not retryable only for a cause that the same request meets again: a header or a body over a limit of the client (e.g., `MaxResponseContentBufferSize`, see [The limit of HttpClient](mapping-responses.md#the-limit-of-httpclient)), a version of HTTP that the server refuses, and an extended CONNECT that the server does not announce. They have the item [`Retryable(false)`](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/Retryable/Retryable.md) of the Resilience abstractions, so `IsRetryable` is `false` and a retry pipeline that reads it does not repeat them. `UserAuthenticationError` stays retryable: .NET also reports it when the connection closes during an authentication.

```csharp
if (result.TryGetError(out var error)
    && error.TypeUri == HttpClientErrors.RequestFailed.Uri)
{
    error.TryGet<HttpRequestFailure>(out var failure);
    logger.LogWarning("No response from the order service ({HttpRequestError}): {Detail}", failure?.RequestError, error.Detail);
}
```

## Did the request reach the server?
Four values of `HttpRequestError` mean that the request was not sent: `NameResolutionError`, `ConnectionError`, `SecureConnectionError` and `ProxyTunnelError`. A `POST` that failed with one of them is safe to repeat. After the others (`ResponseEnded`, `HttpProtocolError`, a timeout), the server may have processed the request.

`SocketsHttpHandler` already sends a request again by itself when the server closed a pooled connection before it answered and no content of the request was sent, so a retry of the caller is not the first one in that case.

## A status code without a response
`EnsureSuccessStatusCode` throws an `HttpRequestException` with the status code and `HttpRequestError.Unknown`. When a handler calls it (or a wrapper of the client), the task fails although the server answered: this becomes the error of that status code, as for a response without content. It has the category of the status code (with `MapStatus`), the type `about:blank`, the phrase of the status code as the title, and the items `HttpResponseStatus` and `ExceptionInfo`. There are no headers, so there is no retry hint.

A status code next to another `HttpRequestError` is not one of a response: 407 with `ProxyTunnelError` comes from a proxy, and 401 with `UserAuthenticationError` from an authentication. The error stays `RequestFailed`, without an `HttpResponseStatus`.

## RequestTimedOut
The timeout of the client becomes the error `HttpClientErrors.RequestTimedOut`, of the category `Timeout`, with no detail. It is recognised as `HttpClient` documents it: an `OperationCanceledException` whose inner exception is a `TimeoutException`. This covers `HttpClient.Timeout` and `SocketsHttpHandler.ConnectTimeout`. The token of `ToResultAsync` does not change it: a request that timed out stays a timeout.

With `HttpCompletionOption.ResponseHeadersRead`, the timeout of `HttpClient` ends when the headers arrive. A body that is slow afterwards is read by the method, with its `cancellationToken`.

## A connection that drops inside the body
When the connection drops after the headers, two errors are possible:

* `RequestFailed`, when `HttpClient` buffers the body (the default, `HttpCompletionOption.ResponseContentRead`): the task fails, so there is no response.
* `UnreadableContent`, when the package reads the body (`ResponseHeadersRead`): the response is there, and its content cannot be read. This error has an `HttpResponseStatus`.

Both are `Unavailable` with an `HttpRequestFailure` of `ResponseEnded`, so a retry pipeline treats them alike.

## A compressed body that is corrupt
With `AutomaticDecompression`, the handler decompresses the body while it is read. For a body that is not in the format that its `Content-Encoding` names, .NET throws an exception that is not an `HttpRequestException`, so what happens depends on who reads the body:

| | `HttpClient` buffers it (the default) | The package reads it (`ResponseHeadersRead`) |
| --- | --- | --- |
| *gzip*, *deflate* | `InvalidDataException` propagates | `UnreadableContent` |
| *Brotli* | `InvalidOperationException` propagates | `UnreadableContent` |

The exceptions that propagate can also be a mistake in the calling code (e.g., an `InvalidOperationException` for a request message that was already sent), and their type does not tell the two apart. For a server that sends such bodies, use `ResponseHeadersRead`: the `ExceptionInfo` item of the error has the type `System.IO.InvalidDataException` for each of the formats.

## What propagates
Only the two failures above become an error. Everything else propagates as it is, the same instance with its stack trace:

* every other `OperationCanceledException`: the cancellation of the caller, `CancelPendingRequests`, a canceled task;
* `InvalidOperationException` (e.g., a request message that was already sent), `ObjectDisposedException`, `NotSupportedException`;
* an exception of the content of the request that .NET does not wrap;
* the rejections of a resilience pipeline, e.g., `BrokenCircuitException` or `RateLimiterRejectedException` of Polly. A way to map them is investigated in [TomMaple/Maple.Result.Extensions.Resilience#33](https://github.com/TomMaple/Maple.Result.Extensions.Resilience/issues/33);
* any other type.

## The options
Without a response, the options are, in this order:

1. the `options` argument;
2. the options of the request, which the handler of `AddMapleResult` remembers for an exception that passes through it, also when `HttpClient` or another handler wraps it (e.g., in the exception of a timeout);
3. `MapleResultHttpClientOptions.Default`.

This is the same order as with a response, so an error with a response and one without get the options of the same client. The options set `IncludeExceptionMessage` and, for [a status code](#a-status-code-without-a-response), `MapStatus`. `ConfigureError` does not run, as it needs the response.

The handler of `AddMapleResult` is where the last call of the client adds it among its handlers ([Options and Dependency Injection](options-and-dependency-injection.md#for-a-client-addmapleresult)). The exception of a handler that runs before it (one added before `AddMapleResult`) does not pass through it, and its error has the `options` argument or `Default`:

```csharp
services.AddHttpClient<OrdersClient>()
    .AddHttpMessageHandler<RateLimitingHandler>()   // before: its exception gets Default
    .AddMapleResult(options => options.IncludeExceptionMessage = true)
    .AddStandardResilienceHandler();                // after: the last exception passes AddMapleResult
```

## The message of the exception
The detail is a fixed text, because the message of an exception can name the host and the port (“No such host is known. (orders.internal:443)”). With `IncludeExceptionMessage`, the message is stored as the `Message` of the `ExceptionInfo` item, e.g., the value of a timeout (“The request was canceled due to the configured HttpClient.Timeout of 100 seconds elapsing.”). Only the message of the mapped exception is stored: for a TLS failure that is “The SSL connection could not be established, see inner exception.”, and the cause is in an inner exception, which is not stored.

The item is an internal one, so an API that passes the error on does not write it into its problem details. It is in the logs that write the items of an error, and in an error that is sent to another .NET process with a serializer of the family: `error.Without<ExceptionInfo>()` removes it.

## In a browser
In Blazor WebAssembly, the browser does not tell .NET why a request failed: every failure is `HttpRequestError.Unknown`, so `RequestFailed` has no detail there.

## See Also
* [Mapping Responses](mapping-responses.md)
* [Options and Dependency Injection](options-and-dependency-injection.md)
* [Retry Hint](retry-hint.md)
* [HttpResponseMessageTaskExtensions](../Reference/HttpResponseMessageTaskExtensions/HttpResponseMessageTaskExtensions.md)
* [HttpClientErrors](../Reference/HttpClientErrors/HttpClientErrors.md)
