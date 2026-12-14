# HttpResponseMessageExtensions.ToResultAsync Methods
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>

Maps the response to a [Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md) or a [Result&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md): a success for a success status code, otherwise an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) with the category of the status code.

## Overloads
| Name | Description |
| ---- | ----------- |
| [ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](#toresultasynchttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`: a success for a success status code, otherwise the error of the status code, read from a problem details body (*RFC 9457*) when the response has one. |
| [ToResultAsync&lt;T, TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasynct-terrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`: the content read as `T` for a success status code; the error of an error response is the error of the status code, changed by a function that gets the body read as `TError`. |
| [ToResultAsync&lt;T, TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasynct-terrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`: the content read as `T` for a success status code; the error of an error response is the one that a function returns for the body read as `TError`. |
| [ToResultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](#toresultasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`: the content read as `T` for a success status code, otherwise the error of the status code. |
| [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasyncterrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`; the error of an error response is the error of the status code, changed by a function that gets the body read as `TError`. |
| [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasyncterrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`; the error of an error response is the one that a function returns for the body read as `TError`. |

## Remarks
The overloads differ in two ways:

| Result | Error body: problem details | A function that changes the builder | A function that returns the error |
| --- | --- | --- | --- |
| `Result` | `ToResultAsync()` | `ToResultAsync<TError>(Action<…>)` | `ToResultAsync<TError>(Func<…>)` |
| `Result<T>` | `ToResultAsync<T>()` | `ToResultAsync<T, TError>(Action<…>)` | `ToResultAsync<T, TError>(Func<…>)` |

**The options.** The `options` argument, when it is not `null`; otherwise the instance stored on the request of the response under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md) (which `AddMapleResult` sets for a client of `IHttpClientFactory`); otherwise [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance that is used becomes read-only.

**The error of a status code** has the category that [MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) or [GetDefaultCategory(HttpStatusCode)](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_GetDefaultCategory.md) gives, the type `about:blank` ([ErrorUri.None](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorUri/ErrorUri_None.md)) and the phrase of the status code as its title (e.g., “Not Found”; never the reason phrase of the response). The overloads without a function read a problem details body into it, as [Mapping responses](../../guides/mapping-responses.md#problem-details) describes; a body that is not problem details is not read, and is never used as the title.

**What every error gets.** After the body was mapped, the status code of the response is stored in the metadata ([HttpMetadataKeys.HttpStatusCode](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Http/HttpMetadataKeys.md) of the core, read with [TryGetHttpStatusCode(Error, HttpStatusCode)](../ErrorHttpExtensions/ErrorHttpExtensions_TryGetHttpStatusCode.md)). On the status codes of [RetryAfterStatusCodes](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RetryAfterStatusCodes.md) (408, 413, 429, 502, 503 and 504 by default), the first of the headers `retry-after-ms`, `x-ms-retry-after-ms` (a delay in milliseconds) and `Retry-After` that can be parsed becomes the retry hint of the error, in the format of *Maple.Result.Extensions.Resilience.Abstractions* (read with [TryGetRetryAfter](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/ErrorResilienceExtensions/ErrorResilienceExtensions_TryGetRetryAfter.md)): a delay (e.g., `120`) is stored in seconds, with its fraction (e.g., `1.5` for `retry-after-ms: 1500`), with when the wait ends, counted from when the response was received (see [TimeProvider](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_TimeProvider.md)), and a date as it is. Both replace the entries of their keys that the body or the function stored. On any other status code the headers add nothing, as a hint makes an error retryable (see [Retry hint](../../guides/retry-hint.md#why-not-on-every-status-code)). [ConfigureError](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md) runs last, for every error.

**The value of a `Result<T>`.** The content of a response with a success status code is read as *JSON* with [JsonSerializerOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md), whatever its media type. Only when `T` is `String` and the media type is a text one (`text/*`), the content is the value as it is. A successful result always has a value: a response without content, the *JSON* value `null` and content that cannot be read as a `T` give the error [HttpClientErrors.InvalidSuccessContent](../HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md); when the content could not be deserialized, the type of the exception is in its metadata ([HttpErrorMetadataKeys.ExceptionType](../HttpErrorMetadataKeys.md)). [ToResultOrDefaultAsync](HttpResponseMessageExtensions_ToResultOrDefaultAsync.md) reads a response without a value as a success with the default value of `T`.

**What stays an exception.** Only a failure of the content becomes an error: content that cannot be read is [HttpClientErrors.UnreadableContent](../HttpClientErrors/HttpClientErrors.UnreadableContent.md), of the category `Unavailable` (a function of the caller is not called then), and content of a successful response that is not a value is [HttpClientErrors.InvalidSuccessContent](../HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md). A cancellation, a disposed response, missing metadata of a type in the *JSON* options, a category of `MapStatus` that is not defined, options that cannot be made read-only, and an exception of a function of the caller are thrown.

**Threads.** The functions of the caller may run on a thread-pool thread, without the `SynchronizationContext` of the caller; see [HttpResponseMessageExtensions](HttpResponseMessageExtensions.md#remarks).


## ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L180" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result`: a success for a success status code, otherwise the error of the status code, read from a problem details body (*RFC 9457*) when the response has one.

```csharp
public static Task<Result> ToResultAsync(this HttpResponseMessage response, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Parameters
#### `response` [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)
The response to map; it is not disposed.

#### `options` [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md)&gt;
A task with a successful result for a success status code (the content is not read), or with a failed result for any other status code.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `response` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
[MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only (see [MakeReadOnly()](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The `cancellationToken` is canceled; a cancellation is never turned into an error.

#### [ObjectDisposedException](https://learn.microsoft.com/dotnet/api/system.objectdisposedexception)
The content of the `response` has to be read and was disposed.

### Remarks
The body is read when its media type is `application/json` or has the `+json` suffix (e.g., `application/problem+json`), or when the response has no `Content-Type` and the body is a *JSON* object. Its members are read as follows:

| Member | Read as |
| --- | --- |
| `type`, `instance` | [ErrorUri.TryParse](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorUri/ErrorUri_TryParse.md); a relative reference that does not start with `/` (e.g., `out-of-credit`) is resolved against the *URI* of the request (*RFC 3986*, section 5). A missing or invalid `type` is `about:blank`, and a missing or invalid `instance` is none. |
| `title`, `detail` | As sent, cut to [MaxErrorTextLength](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorTextLength.md); a missing or blank title keeps the phrase of the status code. |
| `status` | Not read: the status code of the response decides the category (the member is advisory, *RFC 9457*, section 3.1.2). |
| `errors` | The array of *RFC 9457* (an item without a detail is dropped, and an invalid pointer is dropped from its item), or the object of `ValidationProblemDetails` of ASP.NET Core, whose keys become *JSON Pointers* (`Items[0].Name` is `/Items/0/Name`; see [ErrorKeyNamingPolicy](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ErrorKeyNamingPolicy.md)). |
| `detailTemplated` | Its `templateId` and `params`; a template that [TemplatedMessage](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/TemplatedMessage/TemplatedMessage.md) rejects is dropped as a whole. |
| Any other member | An entry of the metadata under its own name, only for `traceId`, for the retry hint (`retryable`, `retryAfterSeconds`, `retryAfterDate`) on the status codes of [RetryAfterStatusCodes](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RetryAfterStatusCodes.md), and for a member that [MetadataFromBody](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MetadataFromBody.md) accepts; the keys of [HttpErrorMetadataKeys](../HttpErrorMetadataKeys.md) are never read from a body. The value is a plain one: a `String`, a `Boolean`, `null`, an `Int32`, an `Int64`, a `Decimal` or a `Double`, an `Object` array, or a `Dictionary<String, Object>`. A key that the core rejects (e.g., `Title`) is dropped, and of two keys that differ only in case the last one is kept. |

Every text that becomes a part of the error (the `title`, the `detail`, the details of `errors`, the parameters of a template and the texts in the metadata) is cut to [MaxErrorTextLength](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorTextLength.md) characters, 2048 by default. A body over [MaxErrorContentSize](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorContentSize.md) bytes (1 MiB by default) is not read: the error is the one of the status code.

A body that is not a *JSON* object and a member of the wrong type do not throw: the error of the status code, or that part of it, stays. To read an error body in another format, use an overload with a `mapError` function. The rules are those of *Reading problem details* in the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#reading-problem-details) of *Maple.Result*.

### Examples
```csharp
using var response = await httpClient.DeleteAsync($"orders/{id}", cancellationToken);
var result = await response.ToResultAsync(cancellationToken: cancellationToken);
```


## ToResultAsync&lt;T, TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L314" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result<T>`: the content read as `T` for a success status code; the error of an error response is the error of the status code, changed by a function that gets the body read as `TError`.

```csharp
public static Task<Result<T>> ToResultAsync<T, TError>(this HttpResponseMessage response, Action<TError?, HttpErrorContext, ErrorBuilder> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response.

#### `TError`
The type of the body of an error response.

### Parameters
#### `response` [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)
The response to map; it is not disposed.

#### `mapError` [Action](https://learn.microsoft.com/dotnet/api/system.action-3)&lt;TError, [HttpErrorContext](../HttpErrorContext/HttpErrorContext.md), [ErrorBuilder](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder.md)&gt;
The function that changes the error. It gets the body, the context of the response, and a builder that has the error of the status code: its category, the type `about:blank` and its phrase as the title.

#### `options` [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with a successful result that has the value for a success status code, or with a failed result for any other status code and for content that is not a value.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `response` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
[MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only (see [MakeReadOnly()](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

#### [NotSupportedException](https://learn.microsoft.com/dotnet/api/system.notsupportedexception)
The [JsonSerializerOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md) have no metadata of a type that has to be read (e.g., a source-generated context that does not name the type); this is not turned into an error.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The `cancellationToken` is canceled; a cancellation is never turned into an error.

#### [ObjectDisposedException](https://learn.microsoft.com/dotnet/api/system.objectdisposedexception)
The content of the `response` has to be read and was disposed.

### Remarks
The value is read as [ToResultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](#toresultasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) describes, and the error is mapped as [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasyncterrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) describes.

### Examples
```csharp
var result = await response.ToResultAsync<Order, ApiError>(
    (body, context, builder) =>
    {
        if (body is null)
            return;

        builder
            .WithDetail(Truncate(body.Message))
            .WithMetadata("code", Truncate(body.Code));
    },
    cancellationToken: cancellationToken);
```

`Truncate` keeps a text of the body within a length, and turns a blank one into `null`; see [Long texts](../../guides/custom-error-bodies.md#long-texts).


## ToResultAsync&lt;T, TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L412" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result<T>`: the content read as `T` for a success status code; the error of an error response is the one that a function returns for the body read as `TError`.

```csharp
public static Task<Result<T>> ToResultAsync<T, TError>(this HttpResponseMessage response, Func<TError?, HttpErrorContext, Error> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response.

#### `TError`
The type of the body of an error response.

### Parameters
#### `response` [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)
The response to map; it is not disposed.

#### `mapError` [Func](https://learn.microsoft.com/dotnet/api/system.func-3)&lt;TError, [HttpErrorContext](../HttpErrorContext/HttpErrorContext.md), [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md)&gt;
The function that returns the error. It gets the body and the context of the response, which has the category and the title of the status code ([DefaultCategory](../HttpErrorContext/HttpErrorContext_DefaultCategory.md), [DefaultTitle](../HttpErrorContext/HttpErrorContext_DefaultTitle.md)).

#### `options` [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with a successful result that has the value for a success status code, or with a failed result for any other status code and for content that is not a value.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `response` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The `mapError` function returns `null`, [MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only (see [MakeReadOnly()](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

#### [NotSupportedException](https://learn.microsoft.com/dotnet/api/system.notsupportedexception)
The [JsonSerializerOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md) have no metadata of a type that has to be read (e.g., a source-generated context that does not name the type); this is not turned into an error.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The `cancellationToken` is canceled; a cancellation is never turned into an error.

#### [ObjectDisposedException](https://learn.microsoft.com/dotnet/api/system.objectdisposedexception)
The content of the `response` has to be read and was disposed.

### Remarks
The value is read as [ToResultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](#toresultasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) describes, and the error is mapped as [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasyncterrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) describes.

### Examples
```csharp
private static readonly ErrorUri OrderLocked = ErrorUri.Tag("tag:example.com,2026:errors:shop/orders/locked");

var result = await response.ToResultAsync<Order, ApiError>(
    (body, context) => body?.Code == "order.locked"
        ? Error.Conflict(OrderLocked, "The order is locked.", Truncate(body.Message))
        : ErrorBuilder.Failure(ErrorUri.None, context.DefaultTitle)
            .WithCategory(context.DefaultCategory)
            .WithDetail(Truncate(body?.Message))
            .Build(),
    cancellationToken: cancellationToken);
```

`Truncate` keeps a text of the body within a length, and turns a blank one into `null`; see [Long texts](../../guides/custom-error-bodies.md#long-texts).


## ToResultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L222" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result<T>`: the content read as `T` for a success status code, otherwise the error of the status code.

```csharp
public static Task<Result<T>> ToResultAsync<T>(this HttpResponseMessage response, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response.

### Parameters
#### `response` [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)
The response to map; it is not disposed.

#### `options` [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with a successful result that has the value for a success status code, or with a failed result for any other status code and for content that is not a value.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `response` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
[MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only (see [MakeReadOnly()](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

#### [NotSupportedException](https://learn.microsoft.com/dotnet/api/system.notsupportedexception)
The [JsonSerializerOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md) have no metadata of `T` (e.g., a source-generated context that does not name the type); this is not turned into an error.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The `cancellationToken` is canceled; a cancellation is never turned into an error.

#### [ObjectDisposedException](https://learn.microsoft.com/dotnet/api/system.objectdisposedexception)
The content of the `response` has to be read and was disposed.

### Remarks
The content of a response with a success status code is read as *JSON* with [JsonSerializerOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md), whatever its media type. Only when `T` is `String` and the media type is a text one (`text/*`), the content is the value as it is.

A successful result always has a value. When the response has no content, or its content is the *JSON* value `null` or cannot be read as a `T`, the result is the error [HttpClientErrors.InvalidSuccessContent](../HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md) of the category `Critical`; when the content could not be deserialized, its detail has the position where the reading stopped, and the type of the exception is in its metadata ([HttpErrorMetadataKeys.ExceptionType](../HttpErrorMetadataKeys.md)). When the content cannot be read at all, it is the error [HttpClientErrors.UnreadableContent](../HttpClientErrors/HttpClientErrors.UnreadableContent.md). A response without content is a 204 (No Content) or a 205 (Reset Content), whose content is not read, or one whose content has no bytes. To read such a response as a success without a value, call [ToResultOrDefaultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultOrDefaultAsync.md#toresultordefaultasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken).

Any other status code gives the error that [ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](#toresultasynchttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) describes.

### Examples
```csharp
using var response = await httpClient.GetAsync($"orders/{id}", cancellationToken);
var result = await response.ToResultAsync<Order>(cancellationToken: cancellationToken);

if (result.TryGetValue(out var order, out var error))
    Console.WriteLine($"Order {order.Id}");
else
    Console.WriteLine($"{error.Category}: {error.Title}");
```


## ToResultAsync&lt;TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L285" target="_blank">HttpResponseMessageExtensions.cs</a>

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

#### `options` [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md)&gt;
A task with a successful result for a success status code (the content is not read), or with a failed result for any other status code.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `response` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
[MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only (see [MakeReadOnly()](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

#### [NotSupportedException](https://learn.microsoft.com/dotnet/api/system.notsupportedexception)
The [JsonSerializerOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md) have no metadata of a type that has to be read (e.g., a source-generated context that does not name the type); this is not turned into an error.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The `cancellationToken` is canceled; a cancellation is never turned into an error.

#### [ObjectDisposedException](https://learn.microsoft.com/dotnet/api/system.objectdisposedexception)
The content of the `response` has to be read and was disposed.

### Remarks
The body is read as *JSON* with [JsonSerializerOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md). A body that is empty or not a `TError` is not an error by itself: the function gets `null` (the default value of a value type) and can read the text in [HttpErrorContext.Content](../HttpErrorContext/HttpErrorContext_Content.md).

After the function, the status code of the response is stored in the metadata ([HttpMetadataKeys.HttpStatusCode](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Http/HttpMetadataKeys.md)), and the retry hint of the headers (e.g., `Retry-After`) on the status codes of [RetryAfterStatusCodes](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RetryAfterStatusCodes.md) (as for the overload without a function); they replace what the function stored under those keys. Then [ConfigureError](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md) runs.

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
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L384" target="_blank">HttpResponseMessageExtensions.cs</a>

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

#### `options` [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md)&gt;
A task with a successful result for a success status code (the content is not read), or with a failed result for any other status code.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `response` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The `mapError` function returns `null`, [MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only (see [MakeReadOnly()](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

#### [NotSupportedException](https://learn.microsoft.com/dotnet/api/system.notsupportedexception)
The [JsonSerializerOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md) have no metadata of a type that has to be read (e.g., a source-generated context that does not name the type); this is not turned into an error.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The `cancellationToken` is canceled; a cancellation is never turned into an error.

#### [ObjectDisposedException](https://learn.microsoft.com/dotnet/api/system.objectdisposedexception)
The content of the `response` has to be read and was disposed.

### Remarks
The body is read as *JSON* with [JsonSerializerOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md). A body that is empty or not a `TError` is not an error by itself: the function gets `null` (the default value of a value type) and can read the text in [HttpErrorContext.Content](../HttpErrorContext/HttpErrorContext_Content.md).

The result has a copy of the returned error with the status code of the response in its metadata ([HttpMetadataKeys.HttpStatusCode](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Http/HttpMetadataKeys.md)) and the retry hint of the headers (e.g., `Retry-After`) on the status codes of [RetryAfterStatusCodes](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RetryAfterStatusCodes.md) (as for the overload without a function), which replace entries of those keys, changed by [ConfigureError](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md). The category is the one of the returned error.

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
* [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
* [HttpErrorContext](../HttpErrorContext/HttpErrorContext.md)
* [Mapping responses](../../guides/mapping-responses.md)
* [Custom error bodies](../../guides/custom-error-bodies.md)
