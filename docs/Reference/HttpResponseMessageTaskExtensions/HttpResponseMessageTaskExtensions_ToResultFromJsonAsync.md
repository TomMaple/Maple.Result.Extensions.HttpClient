# HttpResponseMessageTaskExtensions.ToResultFromJsonAsync Methods
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>

Maps the task of a request to a [Result&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md): its response as the overloads for a response do, and a failure without a response.

## Overloads
| Name | Description |
| ---- | ----------- |
| [ToResultFromJsonAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonasynct-terrortaskhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`; a function changes the error of the status code with the body. A failure without a response becomes an error too. |
| [ToResultFromJsonAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonasynct-terrortaskhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`; a function returns the error for the body. A failure without a response becomes an error too. |
| [ToResultFromJsonAsync&lt;T&gt;(Task&lt;HttpResponseMessage&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonasyncttaskhttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`, reading a problem details body into the error; a failure without a response becomes an error too. |

## Remarks
**A response** is mapped as by the same overload of [HttpResponseMessageExtensions.ToResultFromJsonAsync](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultFromJsonAsync.md): the content of a success is read as *JSON*, whatever its media type. It is then disposed in every case, as by [ToResultAsync](HttpResponseMessageTaskExtensions_ToResultAsync.md#remarks).

**A failure without a response** is mapped as by [ToResultAsync](HttpResponseMessageTaskExtensions_ToResultAsync.md#remarks): e.g., an `HttpRequestException` becomes the error [HttpClientErrors.RequestFailed](../HttpClientErrors/HttpClientErrors.RequestFailed.md), and the timeout of the client [HttpClientErrors.RequestTimedOut](../HttpClientErrors/HttpClientErrors.RequestTimedOut.md).

**Threads.** The task and the content are awaited without the captured `SynchronizationContext` (`ConfigureAwait(false)`), as for a response.


## ToResultFromJsonAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs#L252" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Maps the response that the task of a request gives to a `Result<T>`, with a function that changes the error of an error response; a request that fails without a response becomes a failed result too.

```csharp
public static Task<Result<T>> ToResultFromJsonAsync<T, TError>(this Task<HttpResponseMessage> responseTask, Action<TError?, HttpErrorContext, ErrorBuilder> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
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

#### `options` [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, those of the request (stored under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), e.g., by `AddMapleResult`), or else [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content; it does not cancel the request.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with the value of a successful response, or with a failed result for any other status code, content that is not a value, and a request that failed without a response.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `responseTask` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The task gives `null`, [MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The request was canceled other than by the timeout of the client, or the `cancellationToken` is canceled.

### Remarks
A response is mapped as by [ToResultFromJsonAsync&lt;T, TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultFromJsonAsync.md#toresultfromjsonasynct-terrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken), and then disposed. A failure without a response is mapped as [Remarks](#remarks) describes, without the function.

### Examples
```csharp
var result = await httpClient.GetAsync($"orders/{id}", cancellationToken)
    .ToResultFromJsonAsync<Order, ApiError>(
        (body, context, builder) => builder.WithDetail(body?.Message),
        cancellationToken: cancellationToken);
```

## ToResultFromJsonAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs#L347" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Maps the response that the task of a request gives to a `Result<T>`, with a function that returns the error of an error response; a request that fails without a response becomes a failed result too.

```csharp
public static Task<Result<T>> ToResultFromJsonAsync<T, TError>(this Task<HttpResponseMessage> responseTask, Func<TError?, HttpErrorContext, Error> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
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

#### `options` [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, those of the request (stored under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), e.g., by `AddMapleResult`), or else [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content; it does not cancel the request.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with the value of a successful response, or with a failed result for any other status code, content that is not a value, and a request that failed without a response.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `responseTask` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The task gives `null`, [MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The request was canceled other than by the timeout of the client, or the `cancellationToken` is canceled.

### Remarks
A response is mapped as by [ToResultFromJsonAsync&lt;T, TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultFromJsonAsync.md#toresultfromjsonasynct-terrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken), and then disposed. A failure without a response is mapped as [Remarks](#remarks) describes, without the function.

### Examples
```csharp
var result = await httpClient.GetAsync($"orders/{id}", cancellationToken)
    .ToResultFromJsonAsync<Order, ApiError>(
        (body, context) => Error.NotFound(ErrorUri.None, body?.Message ?? context.DefaultTitle),
        cancellationToken: cancellationToken);
```

## ToResultFromJsonAsync&lt;T&gt;(Task&lt;HttpResponseMessage&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs#L161" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Maps the response that the task of a request gives to a `Result<T>`, as the overload for a response does; a request that fails without a response (e.g., no connection, or the timeout of the client) becomes a failed result too.

```csharp
public static Task<Result<T>> ToResultFromJsonAsync<T>(this Task<HttpResponseMessage> responseTask, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response.

### Parameters
#### `responseTask` [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)&gt;
The task of the request, e.g., of `HttpClient.GetAsync`; its response is disposed.

#### `options` [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, those of the request (stored under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), e.g., by `AddMapleResult`), or else [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content; it does not cancel the request.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with the value of a successful response, or with a failed result for any other status code, content that is not a value, and a request that failed without a response.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `responseTask` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The task gives `null`, [MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, [MapBaseUri](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapBaseUri.md) returns a relative *URI*, or the options cannot be made read-only.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The request was canceled other than by the timeout of the client, or the `cancellationToken` is canceled.

### Remarks
A response is mapped as by [ToResultFromJsonAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultFromJsonAsync.md#toresultfromjsonasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken), and then disposed. A failure without a response is mapped as [Remarks](#remarks) describes.

### Examples
```csharp
var result = await httpClient.GetAsync($"orders/{id}", cancellationToken)
    .ToResultFromJsonAsync<Order>(cancellationToken: cancellationToken);

if (result.TryGetError(out var error)
    && error.TypeUri == HttpClientErrors.RequestFailed.Uri)
{
    Console.WriteLine($"No response: {error.Detail}");
}
```

## See Also
* [HttpResponseMessageTaskExtensions](HttpResponseMessageTaskExtensions.md)
* [HttpResponseMessageTaskExtensions.ToResultAsync](HttpResponseMessageTaskExtensions_ToResultAsync.md)
* [HttpResponseMessageExtensions.ToResultFromJsonAsync](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultFromJsonAsync.md)
* [HttpClientErrors](../HttpClientErrors/HttpClientErrors.md)
* [Requests without a response](../../guides/requests-without-a-response.md)
