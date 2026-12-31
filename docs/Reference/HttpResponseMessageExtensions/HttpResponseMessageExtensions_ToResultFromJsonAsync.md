# HttpResponseMessageExtensions.ToResultFromJsonAsync Methods
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>

Maps the response to a [Result&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md): the content read from *JSON* as a `T` for a success status code, otherwise an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) with the category of the status code.

## Overloads
| Name | Description |
| ---- | ----------- |
| [ToResultFromJsonAsync&lt;T, TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonasynct-terrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`: the content read as `T` for a success status code; the error of an error response is the error of the status code, changed by a function that gets the body read as `TError`. |
| [ToResultFromJsonAsync&lt;T, TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonasynct-terrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`: the content read as `T` for a success status code; the error of an error response is the one that a function returns for the body read as `TError`. |
| [ToResultFromJsonAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`: the content read as `T` for a success status code, otherwise the error of the status code. |

## Remarks
**The value.** The content of a response with a success status code is read as *JSON* with [JsonSerializerOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md), whatever its media type (e.g., `text/plain`), and whatever `T` is: a `String` is a *JSON* string (e.g., `"abc"`), and text that is not *JSON* is not a value. A *JSON* text may be any value, so `42` alone is an `int`. A successful result always has a value: a response without content, the *JSON* value `null` and content that cannot be read as a `T` give the error [HttpClientErrors.InvalidSuccessContent](../HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md); when the content could not be deserialized, the type of the exception is in its [ExceptionInfo](../ErrorExtensions/ExceptionInfo/ExceptionInfo.md) item. [ToResultFromJsonOrDefaultAsync](HttpResponseMessageExtensions_ToResultFromJsonOrDefaultAsync.md) reads a response without a value as a success with the default value of `T`. To read content that is not *JSON* (e.g., plain text), map the response with [ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultAsync.md#toresultasynchttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken), and read the content of a success yourself.

**An error response** is mapped as by [ToResultAsync](HttpResponseMessageExtensions_ToResultAsync.md#remarks), with the same options: the error of the status code, a problem details body or the `mapError` function of the caller, the status code, the retry hint and [ConfigureError](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md). A cancellation, a disposed response, missing metadata of a type in the *JSON* options, and an exception of a function of the caller are thrown.

**Threads.** The functions of the caller may run on a thread-pool thread, without the `SynchronizationContext` of the caller; see [HttpResponseMessageExtensions](HttpResponseMessageExtensions.md#remarks).


## ToResultFromJsonAsync&lt;T, TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L324" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result<T>`: the content read as `T` for a success status code; the error of an error response is the error of the status code, changed by a function that gets the body read as `TError`.

```csharp
public static Task<Result<T>> ToResultFromJsonAsync<T, TError>(this HttpResponseMessage response, Action<TError?, HttpErrorContext, ErrorBuilder> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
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

#### `options` [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with a successful result that has the value for a success status code, or with a failed result for any other status code and for content that is not a value.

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
The value is read as [ToResultFromJsonAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) describes, and the error is mapped as [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultAsync.md#toresultasyncterrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) describes.

### Examples
```csharp
var result = await response.ToResultFromJsonAsync<Order, ApiError>(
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


## ToResultFromJsonAsync&lt;T, TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L423" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result<T>`: the content read as `T` for a success status code; the error of an error response is the one that a function returns for the body read as `TError`.

```csharp
public static Task<Result<T>> ToResultFromJsonAsync<T, TError>(this HttpResponseMessage response, Func<TError?, HttpErrorContext, Error> mapError, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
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

#### `options` [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with a successful result that has the value for a success status code, or with a failed result for any other status code and for content that is not a value.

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
The value is read as [ToResultFromJsonAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](#toresultfromjsonasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) describes, and the error is mapped as [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultAsync.md#toresultasyncterrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) describes.

### Examples
```csharp
private static readonly ErrorUri OrderLocked = ErrorUri.Tag("tag:example.com,2026:errors:shop/orders/locked");

var result = await response.ToResultFromJsonAsync<Order, ApiError>(
    (body, context) => body?.Code == "order.locked"
        ? Error.Conflict(OrderLocked, "The order is locked.", Truncate(body.Message))
        : ErrorBuilder.Failure(ErrorUri.None, context.DefaultTitle)
            .WithCategory(context.DefaultCategory)
            .WithDetail(Truncate(body?.Message))
            .Build(),
    cancellationToken: cancellationToken);
```

`Truncate` keeps a text of the body within a length, and turns a blank one into `null`; see [Long texts](../../guides/custom-error-bodies.md#long-texts).


## ToResultFromJsonAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs#L230" target="_blank">HttpResponseMessageExtensions.cs</a>

Maps the response to a `Result<T>`: the content read as `T` for a success status code, otherwise the error of the status code.

```csharp
public static Task<Result<T>> ToResultFromJsonAsync<T>(this HttpResponseMessage response, MapleResultHttpClientOptions? options = null, CancellationToken cancellationToken = default);
```

### Type Parameters
#### `T`
The type of the value of a successful response.

### Parameters
#### `response` [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)
The response to map; it is not disposed.

#### `options` [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
The settings of the mapping; when `null`, the instance stored on the request of the response under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), or else [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). The instance becomes read-only.

#### `cancellationToken` [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken)
The token that cancels the reading of the content.

### Returns
#### [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1)&lt;[Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md)&lt;T&gt;&gt;
A task with a successful result that has the value for a success status code, or with a failed result for any other status code and for content that is not a value.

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
The content of a response with a success status code is read as *JSON* with [JsonSerializerOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md), whatever its media type (e.g., `text/plain`), and whatever `T` is: a `String` is a *JSON* string (e.g., `"abc"`), and text that is not *JSON* is not a value. A *JSON* text may be any value, so `42` alone is an `int`.

A successful result always has a value. When the response has no content, or its content is the *JSON* value `null` or cannot be read as a `T`, the result is the error [HttpClientErrors.InvalidSuccessContent](../HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md) of the category `Critical`; when the content could not be deserialized, its detail has the position where the reading stopped, and the type of the exception is in its [ExceptionInfo](../ErrorExtensions/ExceptionInfo/ExceptionInfo.md) item. When the content cannot be read at all, it is the error [HttpClientErrors.UnreadableContent](../HttpClientErrors/HttpClientErrors.UnreadableContent.md). A response without content is a 204 (No Content) or a 205 (Reset Content), whose content is not read, or one whose content has no bytes. To read such a response as a success without a value, call [ToResultFromJsonOrDefaultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultFromJsonOrDefaultAsync.md#toresultfromjsonordefaultasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken).

Any other status code gives the error that [ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultAsync.md#toresultasynchttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) describes.

### Examples
```csharp
using var response = await httpClient.GetAsync($"orders/{id}", cancellationToken);
var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: cancellationToken);

if (result.TryGetValue(out var order, out var error))
    Console.WriteLine($"Order {order.Id}");
else
    Console.WriteLine($"{error.Category}: {error.Title}");
```


## See Also
* [HttpResponseMessageExtensions](HttpResponseMessageExtensions.md)
* [HttpResponseMessageExtensions.ToResultAsync](HttpResponseMessageExtensions_ToResultAsync.md)
* [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
* [HttpErrorContext](../HttpErrorContext/HttpErrorContext.md)
* [Mapping responses](../../guides/mapping-responses.md)
* [Custom error bodies](../../guides/custom-error-bodies.md)
