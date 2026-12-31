# HttpResponseMessageTaskExtensions.ToResultFromJsonOrDefaultAsync Methods
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>

Maps the task of a request to a [Result&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md) whose value may be absent: its response as the overloads for a response do, and a failure without a response.

## Overloads
| Name | Description |
| ---- | ----------- |
| [ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonordefaultasynct-terrortaskhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T?>`; a function changes the error of the status code with the body. A failure without a response becomes an error too. |
| [ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonordefaultasynct-terrortaskhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T?>`; a function returns the error for the body. A failure without a response becomes an error too. |
| [ToResultFromJsonOrDefaultAsync&lt;T&gt;(Task&lt;HttpResponseMessage&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonordefaultasyncttaskhttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T?>`, reading a problem details body into the error; a failure without a response becomes an error too. |

## Remarks
**A response** is mapped as by the same overload of [HttpResponseMessageExtensions.ToResultFromJsonOrDefaultAsync](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultFromJsonOrDefaultAsync.md): a response without a value (a 204, a 205, content without bytes, or the *JSON* value `null`) is a success with the default value of `T`. It is then disposed in every case, as by [ToResultAsync](HttpResponseMessageTaskExtensions_ToResultAsync.md#remarks).

**A failure without a response** is mapped as by [ToResultAsync](HttpResponseMessageTaskExtensions_ToResultAsync.md#remarks): e.g., an `HttpRequestException` becomes the error [HttpClientErrors.RequestFailed](../HttpClientErrors/HttpClientErrors.RequestFailed.md), and the timeout of the client [HttpClientErrors.RequestTimedOut](../HttpClientErrors/HttpClientErrors.RequestTimedOut.md). It is never an absent value.


## ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs#L446" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Maps the response that the task of a request gives to a `Result<T>` whose value may be absent, with a function that changes the error of an error response; a request that fails without a response becomes a failed result too.

```csharp
public static Task<Result<T?>> ToResultFromJsonOrDefaultAsync<T, TError>(this Task<HttpResponseMessage> responseTask, Action<TError?, HttpErrorContext, ErrorBuilder> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response. A value type gives its default value for an absent value (e.g., `0` for an `int`), the same as for a body of `0`; read a nullable value type (e.g., `int?`) to get `null` instead.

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
A task with the value of a successful response, or the default value of `T` for a response without one, or with a failed result for any other status code, content that is not a value, and a request that failed without a response.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `responseTask` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The task gives `null`, [MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The request was canceled other than by the timeout of the client, or the `cancellationToken` is canceled.

### Remarks
A response is mapped as by [ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultFromJsonOrDefaultAsync.md#toresultfromjsonordefaultasynct-terrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken), and then disposed. A failure without a response is mapped as [Remarks](#remarks) describes, without the function.

### Examples
```csharp
var result = await httpClient.GetAsync($"orders/{id}/shipment", cancellationToken)
    .ToResultFromJsonOrDefaultAsync<Shipment, ApiError>(
        (body, context, builder) => builder.WithDetail(Truncate(body?.Message)),
        cancellationToken: cancellationToken);
```

`Truncate` keeps a text of the body within a length, and turns a blank one into `null`; see [Long texts](../../guides/custom-error-bodies.md#long-texts).


## ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs#L498" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Maps the response that the task of a request gives to a `Result<T>` whose value may be absent, with a function that returns the error of an error response; a request that fails without a response becomes a failed result too.

```csharp
public static Task<Result<T?>> ToResultFromJsonOrDefaultAsync<T, TError>(this Task<HttpResponseMessage> responseTask, Func<TError?, HttpErrorContext, Error> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response. A value type gives its default value for an absent value (e.g., `0` for an `int`), the same as for a body of `0`; read a nullable value type (e.g., `int?`) to get `null` instead.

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
A task with the value of a successful response, or the default value of `T` for a response without one, or with a failed result for any other status code, content that is not a value, and a request that failed without a response.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `responseTask` or the `mapError` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The task gives `null`, the `mapError` function returns `null`, [MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, or the options cannot be made read-only.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The request was canceled other than by the timeout of the client, or the `cancellationToken` is canceled.

### Remarks
A response is mapped as by [ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultFromJsonOrDefaultAsync.md#toresultfromjsonordefaultasynct-terrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken), and then disposed. A failure without a response is mapped as [Remarks](#remarks) describes, without the function.

### Examples
```csharp
var result = await httpClient.GetAsync($"orders/{id}/shipment", cancellationToken)
    .ToResultFromJsonOrDefaultAsync<Shipment, ApiError>(
        (body, context) => Error.Validation(ErrorUri.None, body?.Message ?? context.DefaultTitle),
        cancellationToken: cancellationToken);
```


## ToResultFromJsonOrDefaultAsync&lt;T&gt;(Task&lt;HttpResponseMessage&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs#L399" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Maps the response that the task of a request gives to a `Result<T>` whose value may be absent, as the overload for a response does; a request that fails without a response (e.g., no connection, or the timeout of the client) becomes a failed result too.

```csharp
public static Task<Result<T?>> ToResultFromJsonOrDefaultAsync<T>(this Task<HttpResponseMessage> responseTask, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response. A value type gives its default value for an absent value (e.g., `0` for an `int`), the same as for a body of `0`; read a nullable value type (e.g., `int?`) to get `null` instead.

### Parameters
#### `responseTask` [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)&gt;
The task of the request, e.g., of `HttpClient.GetAsync`; its response is disposed.

#### `options` [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, those of the request (stored under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), e.g., by `AddMapleResult`), or else [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content; it does not cancel the request.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with the value of a successful response, or the default value of `T` for a response without one, or with a failed result for any other status code, content that is not a value, and a request that failed without a response.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `responseTask` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The task gives `null`, [MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, [MapBaseUri](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapBaseUri.md) returns a relative *URI*, or the options cannot be made read-only.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The request was canceled other than by the timeout of the client, or the `cancellationToken` is canceled.

### Remarks
A response is mapped as by [ToResultFromJsonOrDefaultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultFromJsonOrDefaultAsync.md#toresultfromjsonordefaultasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken), and then disposed. A failure without a response is mapped as [Remarks](#remarks) describes.

### Examples
```csharp
// GET /orders/42/shipment: 200 with the shipment, or 204 when the order has not shipped yet.
var result = await httpClient.GetAsync($"orders/{id}/shipment", cancellationToken)
    .ToResultFromJsonOrDefaultAsync<Shipment>(cancellationToken: cancellationToken);
```
## See Also
* [HttpResponseMessageTaskExtensions](HttpResponseMessageTaskExtensions.md)
* [HttpResponseMessageExtensions.ToResultFromJsonOrDefaultAsync](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultFromJsonOrDefaultAsync.md)
* [HttpResponseMessageTaskExtensions.ToResultAsync](HttpResponseMessageTaskExtensions_ToResultAsync.md)
* [Requests without a response](../../guides/requests-without-a-response.md)
