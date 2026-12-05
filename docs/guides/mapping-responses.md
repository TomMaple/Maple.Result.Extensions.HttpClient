# Mapping Responses

How `ToResultAsync` turns an `HttpResponseMessage` into a `Result` or a `Result<T>`: the value of a successful response, the error of an error response, the problem details body (*RFC 9457*) that it reads, and what every error gets from the response. The rules follow *Reading problem details* of the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#reading-problem-details) of the core, so an error written by `Maple.Result.Extensions.AspNetCore` comes back equal.

## Contents
* [The methods](#the-methods)
* [A successful response](#a-successful-response)
* [An error response](#an-error-response)
* [The category of a status code](#the-category-of-a-status-code)
* [Problem details](#problem-details)
* [The errors of ASP.NET Core](#the-errors-of-aspnet-core)
* [What every error gets](#what-every-error-gets)
* [Headers of the response](#headers-of-the-response)
* [The errors of this package](#the-errors-of-this-package)
* [Exceptions](#exceptions)
* [The response and its content](#the-response-and-its-content)

## The methods
`ToResultAsync` is an extension method of `HttpResponseMessage`, in the namespace `Maple.Results.Extensions.HttpClient`. It maps a response that you already have: it does not send a request, and it does not dispose the response.

| Call | Success status code | Other status code |
| --- | --- | --- |
| `ToResultAsync()` | `Result.Success()` | the error of the status code, read from a problem details body |
| `ToResultAsync<T>()` | the content read as `T` | the same |
| `ToResultAsync<TError>(mapError)` | `Result.Success()` | the error that `mapError` builds from the body read as `TError` |
| `ToResultAsync<T, TError>(mapError)` | the content read as `T` | the same |

Every overload takes optional `MapleResultHttpClientOptions` and a `CancellationToken`; see [Options and Dependency Injection](options-and-dependency-injection.md). The `mapError` functions are described in [Custom Error Bodies](custom-error-bodies.md).

```csharp
using Maple.Results;
using Maple.Results.Extensions.HttpClient;

using var response = await httpClient.GetAsync($"orders/{id}", cancellationToken);
var result = await response.ToResultAsync<Order>(cancellationToken: cancellationToken);

if (result.TryGetValue(out var order, out var error))
    Console.WriteLine($"Order {order.Id}");
else
    Console.WriteLine($"{error.Category}: {error.Title}");
```

## A successful response
A status code from 200 to 299 is a success.

* `ToResultAsync()` returns `Result.Success()` and does not read the content.
* `ToResultAsync<T>()` reads the content as *JSON* with `MapleResultHttpClientOptions.JsonSerializerOptions` (`JsonSerializerOptions.Web` by default), whatever its media type. Only when `T` is `string` and the media type is a text one (`text/*`), the content is the value as it is.

A successful result always has a value. When the response has no content, or its content is the *JSON* value `null` or cannot be read as a `T`, the result is the error [`InvalidSuccessContent`](#the-errors-of-this-package) of the category `Critical`.

## An error response
Any other status code (1xx, 3xx, 4xx, 5xx, and an invalid code outside 100–599) is an error. Before its body is read, the error of the status code is:

* **Category:** the one of the status code; see [The category of a status code](#the-category-of-a-status-code).
* **Type:** `about:blank` (`ErrorUri.None`).
* **Title:** the phrase of the status code, e.g., “Not Found” for 404, from *RFC 9110* and the HTTP status code registry. A status code that is not registered has “Unknown Error”. The reason phrase of the response is never used: HTTP/2 and HTTP/3 have none, and a server can send any text.

The overloads without a `mapError` function then read a problem details body into this error; the others pass the body to the function.

## The category of a status code
The status code of the response decides the category; the `status` member of a problem details body is not read (it is advisory, *RFC 9457*, section 3.1.2).

| Status code | `ErrorCategory` |
| --- | --- |
| 400, 413, 414, 431 | `Validation` |
| 401 | `Unauthenticated` |
| 403 | `PermissionDenied` |
| 404, 410 | `NotFound` |
| 408, 504 | `Timeout` |
| 409, 412, 423 | `Conflict` |
| 429 | `LimitExceeded` |
| 501 | `NotImplemented` |
| 502, 503 | `Unavailable` |
| 500, any other 5xx, and an invalid code (0–99, 600–999) | `Critical` |
| 422 and any other 1xx, 2xx, 3xx or 4xx | `Failure` |

This is the mapping of the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#category-and-status) of the core, and `MapleResultHttpClientOptions.GetDefaultCategory(statusCode)` returns it. A server error is never `Failure`, which is an expected error. A code outside 100–599 is invalid, and a client processes it as a 5xx (*RFC 9110*, section 15): implementations use 600–999 for statuses that are not HTTP ones, e.g., the errors of a library.

To read some status codes differently, set `MapStatus`. It names only the codes that it changes; for the others it returns `null`, and the default mapping decides:

```csharp
var options = new MapleResultHttpClientOptions
{
    // This API answers 404 for a search without matches, which is not an error of the caller.
    MapStatus = statusCode => statusCode == HttpStatusCode.NotFound
        ? ErrorCategory.Failure
        : null
};
```

`MapStatus` is not called for a success status code, and a value that is not a defined category throws an `InvalidOperationException`.

## Problem details
The overloads without a `mapError` function read the body as problem details when its media type is `application/json` or has the `+json` suffix (e.g., `application/problem+json`), or when the response has no `Content-Type` and the body is a *JSON* object. Any other body (e.g., the HTML page of a proxy) is not read, and it is never used as the title.

```http
HTTP/1.1 403 Forbidden
Content-Type: application/problem+json

{
  "type": "https://example.com/probs/out-of-credit",
  "title": "You do not have enough credit.",
  "status": 403,
  "detail": "Your current balance is 30, but that costs 50.",
  "instance": "/account/12345/msgs/abc",
  "balance": 30
}
```

This response gives an error of the category `PermissionDenied` (from 403), with the type, title, detail and instance of the body, and the metadata `balance` (30) and `httpStatusCode` (403).

Each member replaces a part of the error of the status code; a member that is missing, blank or of the wrong type leaves that part as it is:

| Member | Read as |
| --- | --- |
| `type`, `instance` | An `ErrorUri` (`ErrorUri.TryParse`). A relative reference that does not start with `/` (e.g., `out-of-credit`) is resolved against the *URI* of the request (*RFC 3986*, section 5). A missing or invalid `type` is `about:blank`, and a missing or invalid `instance` is none. |
| `title`, `detail` | As sent. A missing or blank `title` keeps the phrase of the status code. |
| `status` | Not read: the status code of the response decides the category. |
| `errors` | The error details: the array of *RFC 9457* (items with `pointer`, `detail` and `detailTemplated`), or the object of ASP.NET Core ([below](#the-errors-of-aspnet-core)). An item without a detail is dropped, and an invalid pointer is dropped from its item (*RFC 6901*, section 7). |
| `detailTemplated` | A `TemplatedMessage` from `templateId` and `params`. A template that the core rejects (e.g., a blank `templateId`) is dropped as a whole. |
| Any other member | A metadata entry under its own name (e.g., `traceId`). |

The value of a metadata entry is a plain .NET value: a `string`, a `bool`, `null`, a number, an `object?[]` for an array, or a `Dictionary<string, object?>` for an object. A whole number is an `int`, else a `long`, else a `decimal`; a number with a fraction or an exponent is a `decimal`, or a `double` where a decimal would lose it. Read a value with `error.TryGetMetadata<T>(key, out var value)`.

A key that the core rejects (e.g., `Title`, a reserved member in another case, or a blank key) is dropped, and of two keys that differ only in case, the last one is kept. A body that is not a *JSON* object, or that is not valid *JSON*, leaves the error of the status code: reading problem details never throws.

## The errors of ASP.NET Core
`ValidationProblemDetails` of ASP.NET Core writes `errors` as an object, with the names of the .NET properties as the keys:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Email": [ "The Email field is required." ],
    "Items[0].Quantity": [ "The field Quantity must be between 1 and 100." ]
  }
}
```

Each message is an error detail, and each key becomes a *JSON Pointer*, segment by segment: `Email` is `/Email`, and `Items[0].Quantity` is `/Items/0/Quantity`. The paths of the binding errors of *System.Text.Json* are read too (`$.items[0].name` is `/items/0/name`), and `$` or an empty key is the whole input (`""`). A single message instead of an array is read as well.

The keys keep their case by default. `MapleResultHttpClientOptions.ErrorKeyNamingPolicy` changes each name, never an index, e.g., to match the names of the *JSON* input:

```csharp
var options = new MapleResultHttpClientOptions { ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase };
// "Items[0].Quantity" → "/items/0/quantity"
```

The pointers of the `errors` array of *RFC 9457* are pointers already: they are never changed.

## What every error gets
After the body was mapped (by the problem details reader or by a `mapError` function), every error gets the entries about the response. They replace entries of the same keys, so a body cannot change them:

| Metadata key | Value | Read with |
| --- | --- | --- |
| `httpStatusCode` (`HttpErrorMetadataKeys.HttpStatusCode`) | The status code of the response, an `int` (e.g., `404`). | `error.TryGetHttpStatusCode(out var statusCode)` |
| `retryAfterSeconds`, `retryAfterDate` | The retry hint of a `Retry-After` header on 408, 413, 429, 502, 503 and 504. | `error.TryGetRetryAfter(out var retryAfter)` |
| The keys of `MetadataFromHeaders` | The headers of the response that the options name, each a `string`; none by default. | `error.TryGetMetadata<string>(key, out var value)` |

The retry hint is described in [Retry Hint](retry-hint.md), and the headers that the options name in [Headers of the response](#headers-of-the-response); [Response Headers](response-headers.md) lists the headers that are read by default. Then `MapleResultHttpClientOptions.ConfigureError` runs, last, so what it sets is kept. It runs for every error that `ToResultAsync` returns, also for the errors of this package.

Nothing about the request is stored: not its method, not its *URI* and none of its headers. An application that wants the method next to the error adds it in `ConfigureError`:

```csharp
var options = new MapleResultHttpClientOptions
{
    ConfigureError = (context, builder) =>
    {
        var method = context.Response.RequestMessage?.Method;
        if (method is not null)
            builder.WithMetadata("httpMethod", method.Method);
    }
};
```

`IsRetryable` describes the error, not the operation: whether a request is safe to repeat is for the caller to know. With the method in the metadata, a caller can check both:

```csharp
// The idempotent methods of RFC 9110, section 9.2.2; a POST is repeated only when the service says that it can be.
var isIdempotent = error.TryGetMetadata<string>("httpMethod", out var method)
                   && method is "GET" or "HEAD" or "OPTIONS" or "TRACE" or "PUT" or "DELETE";

if (error.IsRetryable() && isIdempotent)
{
    // repeat the request
}
```

The request of a response is the last one that was sent: after a redirect of 301, 302 or 303, `HttpClient` has changed a `POST` to a `GET`.

## Headers of the response
The package reads a few headers on its own, e.g., `Retry-After` for the retry hint; [Response Headers](response-headers.md) lists them, with their metadata keys and when they are added. Any other header of the response is stored only when the options name it. An entry of `MapleResultHttpClientOptions.MetadataFromHeaders` has the key of the metadata and the names of one or more headers:

```csharp
var options = new MapleResultHttpClientOptions();
options.MetadataFromHeaders.Add("requestId", "X-Request-ID", "Request-Id");
options.MetadataFromHeaders.Add("correlationId", "X-Correlation-ID", "Correlation-ID");
```

Each entry names a metadata key and the headers to read its value from, in this order:

* **`requestId`:** the value of the `X-Request-ID` header or, when that one is missing or empty, of the `Request-Id` header. It is the identifier that the server gave this single request.
* **`correlationId`:** the value of the `X-Correlation-ID` header or, when that one is missing or empty, of the `Correlation-ID` header. It is the identifier that all the calls of one operation share, passed on from service to service.

When the response has none of the headers of an entry, the error gets no metadata under that key.

Add the names that your services or a vendor use (e.g., `x-ms-request-id`, `x-amzn-RequestId`, `CF-Ray`). An identifier that your service sent or [forwarded](options-and-dependency-injection.md#forwarding-headers) is on the error only when the server returns it in a header of its response: the headers of the request are not read.

The error then has the value, e.g., for a log:

```csharp
if (error.TryGetMetadata<string>("requestId", out var requestId))
    logger.LogWarning("The order service failed (request {RequestId}).", requestId);
```

For a client of `IHttpClientFactory`, add the entries in `AddMapleResult`:

```csharp
services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options => options.MetadataFromHeaders.Add("requestId", "X-Request-ID", "Request-Id"));
```

| Rule | What it means |
| --- | --- |
| Which header | The first name of the entry, in its order, that has a value. A name ignores the case. It is looked up in the headers of the response and then in the headers of its content (where .NET keeps, e.g., `Allow` and `Content-Language`). Trailers and the headers of the request are not read. |
| The value is text | A `string`, never a number or a `bool`. The lines of a header that was sent several times are joined with a comma and a space (*RFC 9110*, section 5.3). |
| The value is not trusted | Control characters are removed, white space at both ends is trimmed, and the text is cut to `MaxHeaderMetadataLength` characters (1024 by default). A header without a value after that counts as missing. |
| The header wins over the body | An entry replaces a member of the body with the same key, in any case. A header that is missing leaves the member of the body as it is. `ConfigureError` runs afterwards. |
| On every error | Also on the errors of this package, as `httpStatusCode`. |

`Add` checks an entry when the application starts, not when a response is mapped. It throws an `ArgumentException` for:

* **A header with credentials:** `Authorization`, `Proxy-Authorization`, `Cookie`, `Set-Cookie`, `Authentication-Info` and `Proxy-Authentication-Info`, in any case. The metadata of an error is logged, and it is written into problem details that other services read.
* **A name that is not a field name,** e.g., one with a space or a colon.
* **A key that is reserved:** a member of problem details (e.g., `title`), `httpStatusCode`, `exceptionType`, `exceptionMessage`, `httpRequestError`, and the keys of the retry hint.
* **A key that another entry has,** in any case: name all its headers in one entry.

A header whose value has to be parsed, or that matters only for some status codes, is read in `ConfigureError`, with `context.Response.Headers`.

## The errors of this package
Two failures on the side of the client have errors of their own, in `HttpClientErrors`. Their types are *tag* URIs (*RFC 4151*) and a contract: they never change. Compare the type to recognise them:

```csharp
if (error.TypeUri == HttpClientErrors.UnreadableContent.Uri)
{
    // the connection dropped while the body was read: retry
}
```

| Error | When | Category | Metadata |
| --- | --- | --- | --- |
| `InvalidSuccessContent`: “The HTTP response content could not be deserialized.” | A success status code, but the content is empty, the *JSON* value `null`, or not a `T`. | `Critical` | `exceptionType` when deserialization threw |
| `UnreadableContent`: “The HTTP response content could not be read.” | The status code and the headers arrived, but reading the content failed (e.g., `HttpIOException` with `ResponseEnded` when the connection drops), for any status code. | `Unavailable` (transient) | `exceptionType`, and `httpRequestError` (e.g., `ResponseEnded`) |

**`InvalidSuccessContent` is `Critical`,** not `Failure`: a 2xx whose content is not a `T` means that the server broke the contract of its API, or that `T` is wrong. Neither is an expected error that the caller could fix, and a service that passes the error on answers with a 500, not with a 422 that blames its own client. It is not retryable in either category; compare the type to tell it from other errors.

**The detail is a fixed text** for each case, never the message of the exception:

| Case | Detail |
| --- | --- |
| No content | “The response has no content.” |
| The *JSON* value `null` | “The content of the response is the JSON value ‘null’.” |
| Content that is not a `T` | “The content is not valid JSON for the expected type (line 1, byte 21).”: the position where the reading stopped, counted from 1 |
| `UnreadableContent` | A text for its `HttpRequestError`, e.g., “The response ended before it was complete.” for `ResponseEnded`; none when the exception has no `HttpRequestError` |

The message of a `JsonException` names your .NET type (“…could not be converted to Acme.Internal.OrderDto…”) and can repeat a part of the content, and the message of an exception of `HttpClient` can name the host and the port. The detail travels: into the logs, and into the problem details of a service that passes the error on. To see the message while you debug, set `MapleResultHttpClientOptions.IncludeExceptionMessage`: the errors of this package then store it under `exceptionMessage`, which travels with the metadata in the same way.

## Exceptions
Only a failure of the content becomes an error (see [The errors of this package](#the-errors-of-this-package)). These are not caught:

* `ArgumentNullException`: the response or a `mapError` function is `null`.
* `OperationCanceledException`: the `cancellationToken` was canceled; a cancellation is never turned into an error.
* `ObjectDisposedException`: the content has to be read and was disposed.
* `NotSupportedException`: the `JsonSerializerOptions` have no metadata of a type that has to be read (e.g., a source-generated context that does not name it); see [Native AOT](../../README.md#native-aot).
* `InvalidOperationException`: a `mapError` function returned `null`, `MapStatus` returned a value that is not a category, or the `JsonSerializerOptions` have no resolver where reflection-based serialization is disabled.
* An exception of a `mapError` function, of `MapStatus`, of `ConfigureError` or of the naming policy.

A failure before there is a response (e.g., no connection, a timeout of `HttpClient`) stays the exception of `HttpClient`: `ToResultAsync` is called only once the response is there.

## The response and its content
The content is read to its end once. The body of an error response and a value read as text are buffered, so the caller can read them again afterwards. A value read as *JSON* is read from the stream of the content, which is disposed: content that was buffered (the default of `HttpClient`) can still be read, and content of a request sent with `HttpCompletionOption.ResponseHeadersRead` cannot. Inside a `mapError` function or `ConfigureError`, use `HttpErrorContext.Content` instead of reading the content again.

The content is read in the character set that its `Content-Type` names, and as *UTF-8* when it names none or one that the runtime does not know (e.g., `windows-1252` without its encoding provider): `HttpContent.ReadAsStringAsync` would throw for it, which would turn the error page of a proxy into an exception.
