# HttpResponseMessageExtensions.ToResultFromJsonOrDefaultAsync Methods
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>

Maps the response to a [Result&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md) whose value may be absent: the content read as `T` for a success status code, or the default value of `T` when the response has none; otherwise an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) with the category of the status code.

## Overloads
| Name | Description |
| ---- | ----------- |
| [ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonordefaultasynct-terrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T?>`; a function changes the error of the status code with the body. |
| [ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonordefaultasynct-terrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T?>`; a function returns the error for the body. |
| [ToResultFromJsonOrDefaultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonordefaultasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T?>`, reading a problem details body into the error. |

## Remarks
**A value that may be absent.** The overloads are those of [ToResultFromJsonAsync](HttpResponseMessageExtensions_ToResultFromJsonAsync.md), and they read a response the same way, except for a response without a value. `ToResultFromJsonAsync<T>` returns the error [HttpClientErrors.InvalidSuccessContent](../HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md) for it, as a successful result always has a value; `ToResultFromJsonOrDefaultAsync<T>` returns a success with the default value of `T`. A response without a value is:

* a 204 (No Content) or a 205 (Reset Content), whose content is not read (*RFC 9110*, sections 15.3.5 and 15.3.6);
* content without bytes: `Content-Length: 0`, or streamed content (e.g., chunked) that ends at once;
* the *JSON* value `null`.

Content that is not a `T` is still the error `InvalidSuccessContent`, e.g., only white space or the HTML page of a proxy: something was sent, and it is not a value.

**Value types.** An absent value is the default value of `T`, as with `FirstOrDefault` of LINQ. For a value type, that default is not `null`: for an `int`, it is `0`, so a 204 and a body of `0` give the same result. Read an `int?` to tell them apart. The *JSON* value `null` cannot be read as an `int` at all, so it is the error `InvalidSuccessContent` for an `int`, and `null` for an `int?`.

**Error responses** are mapped as by `ToResultAsync`, also a 404: a 404 of a proxy or of a wrong URL is not an absent value. To read a 404 as “none”, see [An absent value](../../guides/mapping-responses.md#an-absent-value). Problem details of a success are an error too (see [MapSuccessProblemDetailsAsError](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapSuccessProblemDetailsAsError.md)).

**Threads.** The functions of the caller may run on a thread-pool thread, without the `SynchronizationContext` of the caller; see [HttpResponseMessageExtensions](HttpResponseMessageExtensions.md#remarks).


## ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L508" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result<T>` whose value may be absent: the content read as `T` for a success status code, or the default value of `T` when the response has none; the error of an error response is the error of the status code, changed by a function that gets the body read as `TError`.

```csharp
public static Task<Result<T?>> ToResultFromJsonOrDefaultAsync<T, TError>(this HttpResponseMessage response, Action<TError?, HttpErrorContext, ErrorBuilder> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response. A value type gives its default value for an absent value (e.g., `0` for an `int`), the same as for a body of `0`; read a nullable value type (e.g., `int?`) to get `null` instead.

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
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with a successful result that has the value, or the default value of `T` for a response without one, or with a failed result for any other status code and for content that is not a value.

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
The value is read as [ToResultFromJsonOrDefaultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonordefaultasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) describes, and the error is mapped as [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultAsync.md#toresultasyncterrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) describes.

### Examples
```csharp
var result = await response.ToResultFromJsonOrDefaultAsync<Order, ApiError>(
    (body, context, builder) => builder.WithDetail(Truncate(body?.Message)),
    cancellationToken: cancellationToken);
```

`Truncate` keeps a text of the body within a length, and turns a blank one into `null`; see [Long texts](../../guides/custom-error-bodies.md#long-texts).


## ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L544" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result<T>` whose value may be absent: the content read as `T` for a success status code, or the default value of `T` when the response has none; the error of an error response is the one that a function returns for the body read as `TError`.

```csharp
public static Task<Result<T?>> ToResultFromJsonOrDefaultAsync<T, TError>(this HttpResponseMessage response, Func<TError?, HttpErrorContext, Error> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response. A value type gives its default value for an absent value (e.g., `0` for an `int`), the same as for a body of `0`; read a nullable value type (e.g., `int?`) to get `null` instead.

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
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with a successful result that has the value, or the default value of `T` for a response without one, or with a failed result for any other status code and for content that is not a value.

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
The value is read as [ToResultFromJsonOrDefaultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonordefaultasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) describes, and the error is mapped as [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultAsync.md#toresultasyncterrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) describes.

### Examples
```csharp
var result = await response.ToResultFromJsonOrDefaultAsync<Order, ApiError>(
    (body, context) => ErrorBuilder.Failure(ErrorUri.None, context.DefaultTitle)
        .WithCategory(context.DefaultCategory)
        .WithDetail(Truncate(body?.Message))
        .Build(),
    cancellationToken: cancellationToken);
```


## ToResultFromJsonOrDefaultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L475" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result<T>` whose value may be absent: the content read as `T` for a success status code, or the default value of `T` when the response has none; otherwise the error of the status code.

```csharp
public static Task<Result<T?>> ToResultFromJsonOrDefaultAsync<T>(this HttpResponseMessage response, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response. A value type gives its default value for an absent value (e.g., `0` for an `int`), the same as for a body of `0`; read a nullable value type (e.g., `int?`) to get `null` instead.

### Parameters
#### `response` [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)
The response to map; it is not disposed.

#### `options` [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with a successful result that has the value, or the default value of `T` for a response without one (`null` for a reference type or a nullable value type), or with a failed result for any other status code and for content that is not a value.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `response` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
[MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md) returns a value that is not a defined `ErrorCategory`, [MapBaseUri](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapBaseUri.md) returns a relative *URI*, or the options cannot be made read-only (see [MakeReadOnly()](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

#### [NotSupportedException](https://learn.microsoft.com/dotnet/api/system.notsupportedexception)
The [JsonSerializerOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md) have no metadata of `T` (e.g., a source-generated context that does not name the type); this is not turned into an error.

#### [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception)
The `cancellationToken` is canceled; a cancellation is never turned into an error.

#### [ObjectDisposedException](https://learn.microsoft.com/dotnet/api/system.objectdisposedexception)
The content of the `response` has to be read and was disposed.

### Remarks
The content is read as [ToResultFromJsonAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultFromJsonAsync.md#toresultfromjsonasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) describes, and a response without a value is a success with the default value of `T`: a 204 (No Content) or a 205 (Reset Content), whose content is not read (*RFC 9110*, sections 15.3.5 and 15.3.6); content without bytes (`Content-Length: 0`, or streamed content that ends at once); and the *JSON* value `null`. Content that is not a `T` (e.g., only white space, or the HTML page of a proxy) is still the error [HttpClientErrors.InvalidSuccessContent](../HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md).

An absent value is the default value of `T`, as with `FirstOrDefault` of LINQ. For a value type, that default is not `null`: for an `int`, it is `0`, so a 204 and a body of `0` give the same result. Read an `int?` to tell them apart. The *JSON* value `null` cannot be read as an `int` at all, so it is the error [HttpClientErrors.InvalidSuccessContent](../HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md) for an `int`, and `null` for an `int?`.

Any other status code gives the error that [ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultAsync.md#toresultasynchttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) describes, also a 404: a 404 of a proxy or of a wrong URL is not an absent value. Problem details of a success are an error too (see [MapSuccessProblemDetailsAsError](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapSuccessProblemDetailsAsError.md)).

### Examples
```csharp
// GET /orders/42/shipment: 200 with the shipment, or 204 when the order has not shipped yet.
using var response = await httpClient.GetAsync($"orders/{id}/shipment", cancellationToken);
var result = await response.ToResultFromJsonOrDefaultAsync<Shipment>(cancellationToken: cancellationToken);

if (result.TryGetValue(out var shipment, out var error))
    Console.WriteLine(shipment is null ? "Not shipped yet" : $"Shipped on {shipment.Date}");
else
    Console.WriteLine($"{error.Category}: {error.Title}");
```

## See Also
* [HttpResponseMessageExtensions.ToResultAsync](HttpResponseMessageExtensions_ToResultAsync.md)
* [HttpResponseMessageTaskExtensions.ToResultFromJsonOrDefaultAsync](../HttpResponseMessageTaskExtensions/HttpResponseMessageTaskExtensions_ToResultFromJsonOrDefaultAsync.md)
* [An absent value](../../guides/mapping-responses.md#an-absent-value)
