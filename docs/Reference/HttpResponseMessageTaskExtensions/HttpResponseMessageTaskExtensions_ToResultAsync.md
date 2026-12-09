# HttpResponseMessageTaskExtensions.ToResultAsync Methods
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>

Maps the task of a request to a [Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md) or a [Result&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md): its response as the overloads for a response do, and a failure without a response.

## Overloads
| Name | Description |
| ---- | ----------- |
| [ToResultAsync(Task&lt;HttpResponseMessage&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasynctaskhttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`, reading a problem details body into the error; a failure without a response becomes an error too. |
| [ToResultAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasynct-terrortaskhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`; a function changes the error of the status code with the body. A failure without a response becomes an error too. |
| [ToResultAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasynct-terrortaskhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`; a function returns the error for the body. A failure without a response becomes an error too. |
| [ToResultAsync&lt;T&gt;(Task&lt;HttpResponseMessage&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasyncttaskhttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`, reading a problem details body into the error; a failure without a response becomes an error too. |
| [ToResultAsync&lt;TError&gt;(Task&lt;HttpResponseMessage&gt;, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasyncterrortaskhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`; a function changes the error of the status code with the body. A failure without a response becomes an error too. |
| [ToResultAsync&lt;TError&gt;(Task&lt;HttpResponseMessage&gt;, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultasyncterrortaskhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`; a function returns the error for the body. A failure without a response becomes an error too. |

## Remarks
**A response** is mapped as by the same overload of [HttpResponseMessageExtensions.ToResultAsync](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultAsync.md), and then disposed in every case: after a success, after an error, and when the reading of the content or a `mapError` function throws. The caller never gets the response, so [HttpErrorContext.Response](../HttpErrorContext/HttpErrorContext_Response.md) is valid only inside `mapError` and [ConfigureError](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md).

**A failure without a response:**

| The task ends with | The result |
| --- | --- |
| An [HttpRequestException](https://learn.microsoft.com/dotnet/api/system.net.http.httprequestexception) | The error [HttpClientErrors.RequestFailed](../HttpClientErrors/HttpClientErrors.RequestFailed.md) |
| An `HttpRequestException` with a status code and `HttpRequestError.Unknown` (e.g., of `EnsureSuccessStatusCode` in a handler) | The error of that status code, as for a response without content: its category, the type `about:blank`, the phrase of the status code as the title, and `httpStatusCode` |
| An [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception) whose inner exception is a [TimeoutException](https://learn.microsoft.com/dotnet/api/system.timeoutexception) (the timeout of the client) | The error [HttpClientErrors.RequestTimedOut](../HttpClientErrors/HttpClientErrors.RequestTimedOut.md) |
| Any other exception, or a canceled task | It propagates as it is: another cancellation (e.g., of the token of the request), `InvalidOperationException`, `ObjectDisposedException`, the rejection of a resilience pipeline, and any other type |

These errors store the type of the exception under [HttpErrorMetadataKeys.ExceptionType](../HttpErrorMetadataKeys.md), and its message only with [IncludeExceptionMessage](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md). A `mapError` function and `ConfigureError` do not run for them, as there is no response.

**The options without a response.** The `options` argument; without one, the options of the request, which the handler of `AddMapleResult` remembers for an exception that passes through it (also when another handler or `HttpClient` wraps it); without those, [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The exception of a handler that runs before the handler of `AddMapleResult` (one added before it) does not pass through it. See [Requests without a response](../../guides/requests-without-a-response.md#the-options).

**Threads.** The task and the content are awaited without the captured `SynchronizationContext` (`ConfigureAwait(false)`), as for a response.


## ToResultAsync(Task&lt;HttpResponseMessage&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs#L120" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Maps the response that the task of a request gives to a `Result`, as the overload for a response does; a request that fails without a response (e.g., no connection, or the timeout of the client) becomes a failed result too.

```csharp
public static Task<Result> ToResultAsync(this Task<HttpResponseMessage> responseTask, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Parameters
#### `responseTask` [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)&gt;
The task of the request, e.g., of `HttpClient.GetAsync`; its response is disposed.

#### `options` [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, those of the request (stored under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), e.g., by `AddMapleResult`), or else [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content; it does not cancel the request.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md)&gt;
A task with a successful result for a success status code, or with a failed result for any other status code and for a request that failed without a response.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `responseTask` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The task gives `null`, [MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The request was canceled other than by the timeout of the client, or the `cancellationToken` is canceled.

### Remarks
A response is mapped as by [ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultAsync.md#toresultasynchttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken), and then disposed. A failure without a response is mapped as [Remarks](#remarks) describes.

### Examples
```csharp
var result = await httpClient.DeleteAsync($"orders/{id}", cancellationToken)
    .ToResultAsync(cancellationToken: cancellationToken);
```

## ToResultAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs#L248" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Maps the response that the task of a request gives to a `Result<T>`, with a function that changes the error of an error response; a request that fails without a response becomes a failed result too.

```csharp
public static Task<Result<T>> ToResultAsync<T, TError>(this Task<HttpResponseMessage> responseTask, Action<TError?, HttpErrorContext, ErrorBuilder> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response.

#### `TError`
The type of the body of an error response.

### Parameters
#### `responseTask` [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)&gt;
The task of the request, e.g., of `HttpClient.GetAsync`; its response is disposed.

#### `mapError` [Action](https://learn.microsoft.com/dotnet/api/system.action-3)&lt;TError, [HttpErrorContext](../HttpErrorContext/HttpErrorContext.md), [ErrorBuilder](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder.md)&gt;
The function that changes the error of an error response; it gets the body, the context of the response and a builder with the error of the status code. It is not called for a request without a response.

#### `options` [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, those of the request (stored under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), e.g., by `AddMapleResult`), or else [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content; it does not cancel the request.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with the value of a successful response, or with a failed result for any other status code, content that is not a value, and a request that failed without a response.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `responseTask` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The task gives `null`, [MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The request was canceled other than by the timeout of the client, or the `cancellationToken` is canceled.

### Remarks
A response is mapped as by [ToResultAsync&lt;T, TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultAsync.md#toresultasynct-terrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken), and then disposed. A failure without a response is mapped as [Remarks](#remarks) describes, without the function.

### Examples
```csharp
var result = await httpClient.GetAsync($"orders/{id}", cancellationToken)
    .ToResultAsync<Order, ApiError>(
        (body, context, builder) => builder.WithDetail(body?.Message),
        cancellationToken: cancellationToken);
```

## ToResultAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs#L343" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Maps the response that the task of a request gives to a `Result<T>`, with a function that returns the error of an error response; a request that fails without a response becomes a failed result too.

```csharp
public static Task<Result<T>> ToResultAsync<T, TError>(this Task<HttpResponseMessage> responseTask, Func<TError?, HttpErrorContext, Error> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response.

#### `TError`
The type of the body of an error response.

### Parameters
#### `responseTask` [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)&gt;
The task of the request, e.g., of `HttpClient.GetAsync`; its response is disposed.

#### `mapError` [Func](https://learn.microsoft.com/dotnet/api/system.func-3)&lt;TError, [HttpErrorContext](../HttpErrorContext/HttpErrorContext.md), [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md)&gt;
The function that returns the error of an error response; it gets the body and the context of the response. It is not called for a request without a response.

#### `options` [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, those of the request (stored under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), e.g., by `AddMapleResult`), or else [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content; it does not cancel the request.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with the value of a successful response, or with a failed result for any other status code, content that is not a value, and a request that failed without a response.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `responseTask` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The task gives `null`, [MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The request was canceled other than by the timeout of the client, or the `cancellationToken` is canceled.

### Remarks
A response is mapped as by [ToResultAsync&lt;T, TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultAsync.md#toresultasynct-terrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken), and then disposed. A failure without a response is mapped as [Remarks](#remarks) describes, without the function.

### Examples
```csharp
var result = await httpClient.GetAsync($"orders/{id}", cancellationToken)
    .ToResultAsync<Order, ApiError>(
        (body, context) => Error.NotFound(ErrorUri.None, body?.Message ?? context.DefaultTitle),
        cancellationToken: cancellationToken);
```

## ToResultAsync&lt;T&gt;(Task&lt;HttpResponseMessage&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs#L157" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Maps the response that the task of a request gives to a `Result<T>`, as the overload for a response does; a request that fails without a response (e.g., no connection, or the timeout of the client) becomes a failed result too.

```csharp
public static Task<Result<T>> ToResultAsync<T>(this Task<HttpResponseMessage> responseTask, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response.

### Parameters
#### `responseTask` [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)&gt;
The task of the request, e.g., of `HttpClient.GetAsync`; its response is disposed.

#### `options` [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, those of the request (stored under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), e.g., by `AddMapleResult`), or else [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content; it does not cancel the request.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with the value of a successful response, or with a failed result for any other status code, content that is not a value, and a request that failed without a response.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `responseTask` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The task gives `null`, [MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The request was canceled other than by the timeout of the client, or the `cancellationToken` is canceled.

### Remarks
A response is mapped as by [ToResultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultAsync.md#toresultasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken), and then disposed. A failure without a response is mapped as [Remarks](#remarks) describes.

### Examples
```csharp
var result = await httpClient.GetAsync($"orders/{id}", cancellationToken)
    .ToResultAsync<Order>(cancellationToken: cancellationToken);

if (result.TryGetError(out var error)
    && error.TypeUri == HttpClientErrors.RequestFailed.Uri)
{
    Console.WriteLine($"No response: {error.Detail}");
}
```

## ToResultAsync&lt;TError&gt;(Task&lt;HttpResponseMessage&gt;, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs#L202" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Maps the response that the task of a request gives to a `Result`, with a function that changes the error of an error response; a request that fails without a response becomes a failed result too.

```csharp
public static Task<Result> ToResultAsync<TError>(this Task<HttpResponseMessage> responseTask, Action<TError?, HttpErrorContext, ErrorBuilder> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `TError`
The type of the body of an error response.

### Parameters
#### `responseTask` [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)&gt;
The task of the request, e.g., of `HttpClient.GetAsync`; its response is disposed.

#### `mapError` [Action](https://learn.microsoft.com/dotnet/api/system.action-3)&lt;TError, [HttpErrorContext](../HttpErrorContext/HttpErrorContext.md), [ErrorBuilder](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder.md)&gt;
The function that changes the error of an error response; it gets the body, the context of the response and a builder with the error of the status code. It is not called for a request without a response.

#### `options` [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, those of the request (stored under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), e.g., by `AddMapleResult`), or else [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content; it does not cancel the request.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md)&gt;
A task with a successful result for a success status code, or with a failed result for any other status code and for a request that failed without a response.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `responseTask` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The task gives `null`, [MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The request was canceled other than by the timeout of the client, or the `cancellationToken` is canceled.

### Remarks
A response is mapped as by [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultAsync.md#toresultasyncterrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken), and then disposed. A failure without a response is mapped as [Remarks](#remarks) describes, without the function.

### Examples
```csharp
var result = await httpClient.PostAsJsonAsync("orders", order, cancellationToken)
    .ToResultAsync<ApiError>(
        (body, context, builder) => builder.WithDetail(body?.Message),
        cancellationToken: cancellationToken);
```

## ToResultAsync&lt;TError&gt;(Task&lt;HttpResponseMessage&gt;, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs#L297" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Maps the response that the task of a request gives to a `Result`, with a function that returns the error of an error response; a request that fails without a response becomes a failed result too.

```csharp
public static Task<Result> ToResultAsync<TError>(this Task<HttpResponseMessage> responseTask, Func<TError?, HttpErrorContext, Error> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `TError`
The type of the body of an error response.

### Parameters
#### `responseTask` [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)&gt;
The task of the request, e.g., of `HttpClient.GetAsync`; its response is disposed.

#### `mapError` [Func](https://learn.microsoft.com/dotnet/api/system.func-3)&lt;TError, [HttpErrorContext](../HttpErrorContext/HttpErrorContext.md), [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md)&gt;
The function that returns the error of an error response; it gets the body and the context of the response. It is not called for a request without a response.

#### `options` [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, those of the request (stored under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), e.g., by `AddMapleResult`), or else [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content; it does not cancel the request.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md)&gt;
A task with a successful result for a success status code, or with a failed result for any other status code and for a request that failed without a response.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `responseTask` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The task gives `null`, [MapStatus](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The request was canceled other than by the timeout of the client, or the `cancellationToken` is canceled.

### Remarks
A response is mapped as by [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultAsync.md#toresultasyncterrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken), and then disposed. A failure without a response is mapped as [Remarks](#remarks) describes, without the function.

### Examples
```csharp
var result = await httpClient.PostAsJsonAsync("orders", order, cancellationToken)
    .ToResultAsync<ApiError>(
        (body, context) => Error.Validation(ErrorUri.None, body?.Message ?? context.DefaultTitle),
        cancellationToken: cancellationToken);
```
## See Also
* [HttpResponseMessageTaskExtensions](HttpResponseMessageTaskExtensions.md)
* [HttpResponseMessageExtensions.ToResultAsync](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultAsync.md)
* [HttpClientErrors](../HttpClientErrors/HttpClientErrors.md)
* [Requests without a response](../../guides/requests-without-a-response.md)
