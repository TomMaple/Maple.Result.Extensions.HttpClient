# HttpResponseMessageExtensions Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageExtensions.cs" target="_blank">HttpResponseMessageExtensions.cs</a>

Extension methods that map an [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage) to a [Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md) or a [Result&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md).

```csharp
public static class HttpResponseMessageExtensions
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HttpResponseMessageExtensions

## Remarks
A response with a success status code is a successful result; any other status code is a failed result whose [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) has the category of the status code (see [GetDefaultCategory(HttpStatusCode)](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_GetDefaultCategory.md)). The methods without a `mapError` function read a problem details body (*RFC 9457*) into the error; the others give the body to the function.

The methods map a response that the caller already has: they do not send a request, and they do not dispose the response. Only a failure of the content becomes an error: content that cannot be read ([HttpClientErrors.UnreadableContent](../HttpClientErrors/HttpClientErrors.UnreadableContent.md)), and content of a successful response that is not a value ([HttpClientErrors.InvalidSuccessContent](../HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md)). A cancellation always stays an [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception). To map a failure before there is a response (e.g., no connection, or the timeout of the client) too, call the method on the task of the request ([HttpResponseMessageTaskExtensions](../HttpResponseMessageTaskExtensions/HttpResponseMessageTaskExtensions.md)).

The content is read to its end. The body of an error response is buffered, so the caller can read it again afterwards. The value of a success is read as *JSON* from the stream of the content, which is disposed: content that was buffered (the default of `HttpClient`) can still be read, and content of a request sent with [HttpCompletionOption.ResponseHeadersRead](https://learn.microsoft.com/dotnet/api/system.net.http.httpcompletionoption) cannot.

The content is read without the captured [SynchronizationContext](https://learn.microsoft.com/dotnet/api/system.threading.synchronizationcontext) (`ConfigureAwait(false)`), so the functions of the caller (a `mapError` function, [MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md), [MapBaseUri](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapBaseUri.md) and [ConfigureError](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md)) may run on a thread-pool thread, also in an application with a user interface (e.g., WPF, Windows Forms, .NET MAUI or Blazor Server). They only build the error: they do not access the elements of a user interface or other state bound to the context. [ResultConfiguration.ContinueOnCapturedContext](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultConfiguration/ResultConfiguration_ContinueOnCapturedContext.md) does not change this, as it is the default of the delegates of the asynchronous extension methods of *Maple.Result* (e.g., `ThenAsync` or `MatchAsync`). The code after the `await` of a method of this class continues on the context of the caller.

The members are declared in a C# 14 extension block (`extension(HttpResponseMessage response)`). They compile to the static extension methods shown on their pages, which every C# version and other .NET languages can call.

## Methods
| Name | Description |
| ---- | ----------- |
| [ToResultAsync(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultAsync.md#toresultasynchttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`, reading a problem details body into the error. |
| [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultAsync.md#toresultasyncterrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`; a function changes the error of the status code with the body. |
| [ToResultAsync&lt;TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultAsync.md#toresultasyncterrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`; a function returns the error for the body. |
| [ToResultFromJsonAsync&lt;T, TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultFromJsonAsync.md#toresultfromjsonasynct-terrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`; a function changes the error of the status code with the body. |
| [ToResultFromJsonAsync&lt;T, TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultFromJsonAsync.md#toresultfromjsonasynct-terrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`; a function returns the error for the body. |
| [ToResultFromJsonAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultFromJsonAsync.md#toresultfromjsonasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`, reading a problem details body into the error. |
| [ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(HttpResponseMessage, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultFromJsonOrDefaultAsync.md#toresultfromjsonordefaultasynct-terrorhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T?>` whose value may be absent; a function changes the error of the status code with the body. |
| [ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(HttpResponseMessage, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultFromJsonOrDefaultAsync.md#toresultfromjsonordefaultasynct-terrorhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T?>` whose value may be absent; a function returns the error for the body. |
| [ToResultFromJsonOrDefaultAsync&lt;T&gt;(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageExtensions_ToResultFromJsonOrDefaultAsync.md#toresultfromjsonordefaultasyncthttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T?>` whose value may be absent (a 204, no content or the *JSON* value `null` is a success with the default value of `T`), reading a problem details body into the error. |

## See Also
* [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
* [HttpErrorContext](../HttpErrorContext/HttpErrorContext.md)
* [Mapping responses](../../guides/mapping-responses.md)
* [Custom error bodies](../../guides/custom-error-bodies.md)
