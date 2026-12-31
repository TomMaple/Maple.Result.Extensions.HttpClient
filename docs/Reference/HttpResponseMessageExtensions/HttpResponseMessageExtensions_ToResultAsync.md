# HttpResponseMessageExtensions.ToResultAsync Methods
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>

Maps the response to a [Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md): a success for a success status code, otherwise an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) with the category of the status code.

## Overloads
| Name | Description |
| ---- | ----------- |
| [ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](#toresultasynchttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`: a success for a success status code, otherwise the error of the status code, read from a problem details body (*RFC 9457*) when the response has one. |
| [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasyncterrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`; the error of an error response is the error of the status code, changed by a function that gets the body read as `TError`. |
| [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasyncterrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`; the error of an error response is the one that a function returns for the body read as `TError`. |

## Remarks
The overloads differ in how they read the body of an error response, and the methods with a value are [ToResultFromJsonAsync](HttpResponseMessageExtensions_ToResultFromJsonAsync.md):

| Result | Error body: problem details | A function that changes the builder | A function that returns the error |
| --- | --- | --- | --- |
| `Result` | `ToResultAsync()` | `ToResultAsync<TError>(Action<…>)` | `ToResultAsync<TError>(Func<…>)` |
| `Result<T>` | `ToResultFromJsonAsync<T>()` | `ToResultFromJsonAsync<T, TError>(Action<…>)` | `ToResultFromJsonAsync<T, TError>(Func<…>)` |

**The options.** The `options` argument, when it is not `null`; otherwise the instance stored on the request of the response under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md) (which `AddMapleResult` sets for a client of `IHttpClientFactory`); otherwise [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance that is used becomes read-only.

**The error of a status code** has the category that [MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) or [GetDefaultCategory(HttpStatusCode)](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_GetDefaultCategory.md) gives, the type `about:blank` ([ErrorUri.None](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorUri/ErrorUri_None.md)) and the phrase of the status code as its title (e.g., “Not Found”; never the reason phrase of the response). The overloads without a function read a problem details body into it, as [Mapping responses](../../guides/mapping-responses.md#problem-details) describes; a body that is not problem details is not read, and is never used as the title.

**What every error gets.** After the body was mapped, the status code of the response is stored as the [HttpResponseStatus](../ErrorExtensions/HttpResponseStatus/HttpResponseStatus.md) item (read with [TryGetHttpStatusCode(Error, HttpStatusCode)](../ErrorExtensions/ErrorHttpExtensions/ErrorHttpExtensions_TryGetHttpStatusCode.md)). On every 4xx and 5xx, the first of the headers `retry-after-ms`, `x-ms-retry-after-ms` (a delay in milliseconds) and `Retry-After` that can be parsed becomes the retry hint of the error, the [RetryAfter](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/RetryAfter/RetryAfter.md) item of *Maple.Result.Extensions.Resilience.Abstractions*: a delay (e.g., `120`) is stored with its fraction of a second (e.g., 1.5 seconds for `retry-after-ms: 1500`), with when the wait ends, counted from when the response was received (see [TimeProvider](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_TimeProvider.md)), and a date on the clock of this machine: the date minus the `Date` header of the response, counted from the same moment. Both items replace those that the body or the function gave, but not a `retryable` that says no. A hint makes an error of any category retryable (see [Retry hint](../../guides/retry-hint.md#why-on-every-error-status-code)). On a 3xx the headers add nothing, as `Retry-After` times a redirect there. The resets of [RateLimitResets](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RateLimitResets.md) are read only on the [RateLimitResetStatusCodes](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RateLimitResetStatusCodes.md). [ConfigureError](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md) runs last, for every error.

**What stays an exception.** Only a failure of the content becomes an error: content that cannot be read is [HttpClientErrors.UnreadableContent](../HttpClientErrors/HttpClientErrors.UnreadableContent.md), of the category `Unavailable` (a function of the caller is not called then), and content of a successful response that is not a value (for the methods with a value) is [HttpClientErrors.InvalidSuccessContent](../HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md). A cancellation, a disposed response, missing metadata of a type in the *JSON* options, a category of `MapStatus` that is not defined, options that cannot be made read-only, and an exception of a function of the caller are thrown.

**Threads.** The functions of the caller may run on a thread-pool thread, without the `SynchronizationContext` of the caller; see [HttpResponseMessageExtensions](HttpResponseMessageExtensions.md#remarks).


## ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L187" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result`: a success for a success status code, otherwise the error of the status code, read from a problem details body (*RFC 9457*) when the response has one.

```csharp
public static Task<Result> ToResultAsync(this HttpResponseMessage response, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Parameters
#### `response` [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)
The response to map; it is not disposed.

#### `options` [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md)&gt;
A task with a successful result for a success status code (the content is not read), or with a failed result for any other status code.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `response` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
[MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, [MapBaseUri](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapBaseUri.md) returns a relative *URI*, or the options cannot be made read-only (see [MakeReadOnly()](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The `cancellationToken` is canceled; a cancellation is never turned into an error.

#### [ObjectDisposedException](https://learn.microsoft.com/dotnet/api/system.objectdisposedexception)
The content of the `response` has to be read and was disposed.

### Remarks
The body is read when its media type is `application/json` or has the `+json` suffix (e.g., `application/problem+json`), or when the response has no `Content-Type` and the body is a *JSON* object. Its members are read as follows:

| Member | Read as |
| --- | --- |
| `type`, `instance` | [ErrorUri.TryParse](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorUri/ErrorUri_TryParse.md); a relative reference that does not start with `/` (e.g., `out-of-credit`) is resolved against the *URI* of the request (*RFC 3986*, section 5), without its username, password and query, or against the one that [MapBaseUri](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapBaseUri.md) chooses. A missing or invalid `type` is `about:blank`, and a missing or invalid `instance` is `null`. An `instance` of `about:blank` is `null` too, as `about:blank` has a meaning only as a type. |
| `title`, `detail` | As sent, cut to [MaxErrorTextLength](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorTextLength.md); a missing or blank title keeps the phrase of the status code. |
| `status` | Not read: the status code of the response decides the category (the member is advisory, *RFC 9457*, section 3.1.2). |
| `errors` | The array of *RFC 9457* (an item without a detail is dropped, and an invalid pointer is dropped from its item), or the object of `ValidationProblemDetails` of ASP.NET Core, whose keys become *JSON Pointers* (`Items[0].Name` is `/Items/0/Name`; see [ErrorKeyNamingPolicy](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_ErrorKeyNamingPolicy.md)). |
| `detailTemplated` | Its `templateId` and `params`; a template that [TemplatedMessage](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/TemplatedMessage/TemplatedMessage.md) rejects is dropped as a whole. |
| Any other member | Dropped, apart from these: `traceId`, always kept; the retry hint, read on every status code, `retryAfter` as the [RetryAfter](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/RetryAfter/RetryAfter.md) item and `retryable` as the [Retryable](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/Retryable/Retryable.md) item; a member that [ExtensionsFromBody](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_ExtensionsFromBody.md) names, as an item of its type; and a member that [MetadataFromBody](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MetadataFromBody.md) accepts, as metadata under its own name. A name that is a standard member in another case (e.g., `Title`), is blank or has white space at an end is dropped, and of two names that differ only in case the last one is read. |

Every text that becomes a part of the error (the `title`, the `detail`, the details of `errors`, the parameters of a template and the texts in the other members that are kept) is cut to [MaxErrorTextLength](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorTextLength.md) characters, 2048 by default. The pointers of the error details are not cut: a detail whose pointer would exceed the total length of [MaxErrorPointersLength](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorPointersLength.md) (1 048 576 characters by default) is kept without it. A body over [MaxErrorContentSize](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorContentSize.md) bytes (1 MiB by default) is not read: the error is the one of the status code.

A body that is not a *JSON* object and a member of the wrong type do not throw: the error of the status code, or that part of it, stays. To read an error body in another format, use an overload with a `mapError` function. The rules are those of *Reading problem details* in the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#reading-problem-details) of *Maple.Result*.

### Examples
```csharp
using var response = await httpClient.DeleteAsync($"orders/{id}", cancellationToken);
var result = await response.ToResultAsync(cancellationToken: cancellationToken);
```


## ToResultAsync&lt;TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L293" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result`; the error of an error response is the error of the status code, changed by a function that gets the body read as `TError`.

```csharp
public static Task<Result> ToResultAsync<TError>(this HttpResponseMessage response, Action<TError?, HttpErrorContext, ErrorBuilder> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `TError`
The type of the body of an error response.

### Parameters
#### `response` [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)
The response to map; it is not disposed.

#### `mapError` [Action](https://learn.microsoft.com/dotnet/api/system.action-3)&lt;TError, [HttpErrorContext](../HttpErrorContext/HttpErrorContext.md), [ErrorBuilder](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder.md)&gt;
The function that changes the error. It gets the body, the context of the response, and a builder that has the error of the status code: its category, the type `about:blank` and its phrase as the title.

#### `options` [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md)&gt;
A task with a successful result for a success status code (the content is not read), or with a failed result for any other status code.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `response` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
[MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only (see [MakeReadOnly()](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

#### [NotSupportedException](https://learn.microsoft.com/dotnet/api/system.notsupportedexception)
The [JsonSerializerOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md) have no metadata of a type that has to be read (e.g., a source-generated context that does not name the type); this is not turned into an error.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The `cancellationToken` is canceled; a cancellation is never turned into an error.

#### [ObjectDisposedException](https://learn.microsoft.com/dotnet/api/system.objectdisposedexception)
The content of the `response` has to be read and was disposed.

### Remarks
The body is read as *JSON* with [JsonSerializerOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md). A body that is empty or not a `TError` is not an error by itself: the function gets `null` (the default value of a value type) and can read the text in [HttpErrorContext.Content](../HttpErrorContext/HttpErrorContext_Content.md).

After the function, the status code of the response is stored as the [HttpResponseStatus](../ErrorExtensions/HttpResponseStatus/HttpResponseStatus.md) item, and the retry hint of the headers (e.g., `Retry-After`) as for the overload without a function; they replace items of the same types that the function set. Then [ConfigureError](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md) runs.

An exception that the function throws is not caught. The function is not called for a success status code, nor when the content cannot be read: the result is the error [HttpClientErrors.UnreadableContent](../HttpClientErrors/HttpClientErrors.UnreadableContent.md) then.

### Examples
```csharp
var result = await response.ToResultAsync<ApiError>(
    (body, context, builder) =>
    {
        if (body is not null)
            builder.WithDetail(Truncate(body.Message));
        else if (Truncate(context.Content) is { } content)
            builder.WithMetadata("body", content);
    },
    cancellationToken: cancellationToken);
```

`Truncate` keeps a text of the body within a length, and turns a blank one into `null`; see [Long texts](../../guides/custom-error-bodies.md#long-texts).


## ToResultAsync&lt;TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L393" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result`; the error of an error response is the one that a function returns for the body read as `TError`.

```csharp
public static Task<Result> ToResultAsync<TError>(this HttpResponseMessage response, Func<TError?, HttpErrorContext, Error> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `TError`
The type of the body of an error response.

### Parameters
#### `response` [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)
The response to map; it is not disposed.

#### `mapError` [Func](https://learn.microsoft.com/dotnet/api/system.func-3)&lt;TError, [HttpErrorContext](../HttpErrorContext/HttpErrorContext.md), [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md)&gt;
The function that returns the error. It gets the body and the context of the response, which has the category and the title of the status code ([DefaultCategory](../HttpErrorContext/HttpErrorContext_DefaultCategory.md), [DefaultTitle](../HttpErrorContext/HttpErrorContext_DefaultTitle.md)).

#### `options` [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md)&gt;
A task with a successful result for a success status code (the content is not read), or with a failed result for any other status code.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `response` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The `mapError` function returns `null`, [MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only (see [MakeReadOnly()](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

#### [NotSupportedException](https://learn.microsoft.com/dotnet/api/system.notsupportedexception)
The [JsonSerializerOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md) have no metadata of a type that has to be read (e.g., a source-generated context that does not name the type); this is not turned into an error.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The `cancellationToken` is canceled; a cancellation is never turned into an error.

#### [ObjectDisposedException](https://learn.microsoft.com/dotnet/api/system.objectdisposedexception)
The content of the `response` has to be read and was disposed.

### Remarks
The body is read as *JSON* with [JsonSerializerOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md). A body that is empty or not a `TError` is not an error by itself: the function gets `null` (the default value of a value type) and can read the text in [HttpErrorContext.Content](../HttpErrorContext/HttpErrorContext_Content.md).

The result has a copy of the returned error with the status code of the response as its [HttpResponseStatus](../ErrorExtensions/HttpResponseStatus/HttpResponseStatus.md) item and the retry hint of the headers (e.g., `Retry-After`) as for the overload without a function, which replace its items of the same types, changed by [ConfigureError](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md). The category is the one of the returned error.

An exception that the function throws is not caught. The function is not called for a success status code, nor when the content cannot be read: the result is the error [HttpClientErrors.UnreadableContent](../HttpClientErrors/HttpClientErrors.UnreadableContent.md) then.

### Examples
```csharp
var result = await response.ToResultAsync<ApiError>(
    (body, context) => Error.Failure(ErrorUri.None, context.DefaultTitle, Truncate(body?.Message)),
    cancellationToken: cancellationToken);
```

`Truncate` keeps a text of the body within a length, and turns a blank one into `null`; see [Long texts](../../guides/custom-error-bodies.md#long-texts).


## See Also
* [HttpResponseMessageExtensions](HttpResponseMessageExtensions.md)
* [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
* [HttpErrorContext](../HttpErrorContext/HttpErrorContext.md)
* [Mapping responses](../../guides/mapping-responses.md)
* [Custom error bodies](../../guides/custom-error-bodies.md)
