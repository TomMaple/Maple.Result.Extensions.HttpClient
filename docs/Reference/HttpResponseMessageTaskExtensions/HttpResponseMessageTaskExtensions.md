# HttpResponseMessageTaskExtensions Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpResponseMessageTaskExtensions.cs" target="_blank">HttpResponseMessageTaskExtensions.cs</a>

Extension methods that map the task of a request (e.g., of `HttpClient.GetAsync`) to a [Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md) or a [Result&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md): its response, and a failure without a response.

```csharp
public static class HttpResponseMessageTaskExtensions
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HttpResponseMessageTaskExtensions

## Remarks
The methods await the task. A response is mapped as by the same overload of [HttpResponseMessageExtensions](../HttpResponseMessageExtensions/HttpResponseMessageExtensions.md), and is then disposed in every case.

An [HttpRequestException](https://learn.microsoft.com/dotnet/api/system.net.http.httprequestexception) becomes the error [HttpClientErrors.RequestFailed](../HttpClientErrors/HttpClientErrors.RequestFailed.md) (one with a status code and `HttpRequestError.Unknown`, e.g., of `EnsureSuccessStatusCode`, becomes the error of that status code), and the timeout of the client becomes [HttpClientErrors.RequestTimedOut](../HttpClientErrors/HttpClientErrors.RequestTimedOut.md). Any other exception propagates as it is, also every other cancellation. [ToResultAsync](HttpResponseMessageTaskExtensions_ToResultAsync.md#remarks) has the details, and the options that these errors are created with.

`await task.ToResultAsync()` and `(await task).ToResultAsync()` both compile, and differ: the first one maps a failure without a response and disposes the response; the second one is the overload for a response, which leaves both to the caller.

The members are declared in a C# 14 extension block (`extension(Task<HttpResponseMessage> responseTask)`). They compile to the static extension methods shown on their pages, which every C# version and other .NET languages can call.

## Methods
| Name | Description |
| ---- | ----------- |
| [ToResultAsync(Task&lt;HttpResponseMessage&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageTaskExtensions_ToResultAsync.md#toresultasynctaskhttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`, reading a problem details body into the error; a failure without a response becomes an error too. |
| [ToResultAsync&lt;TError&gt;(Task&lt;HttpResponseMessage&gt;, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageTaskExtensions_ToResultAsync.md#toresultasyncterrortaskhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`; a function changes the error of the status code with the body. A failure without a response becomes an error too. |
| [ToResultAsync&lt;TError&gt;(Task&lt;HttpResponseMessage&gt;, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageTaskExtensions_ToResultAsync.md#toresultasyncterrortaskhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result`; a function returns the error for the body. A failure without a response becomes an error too. |
| [ToResultFromJsonAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageTaskExtensions_ToResultFromJsonAsync.md#toresultfromjsonasynct-terrortaskhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`; a function changes the error of the status code with the body. A failure without a response becomes an error too. |
| [ToResultFromJsonAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageTaskExtensions_ToResultFromJsonAsync.md#toresultfromjsonasynct-terrortaskhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`; a function returns the error for the body. A failure without a response becomes an error too. |
| [ToResultFromJsonAsync&lt;T&gt;(Task&lt;HttpResponseMessage&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageTaskExtensions_ToResultFromJsonAsync.md#toresultfromjsonasyncttaskhttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T>`, reading a problem details body into the error; a failure without a response becomes an error too. |
| [ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Action&lt;TError, HttpErrorContext, ErrorBuilder&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageTaskExtensions_ToResultFromJsonOrDefaultAsync.md#toresultfromjsonordefaultasynct-terrortaskhttpresponsemessage-actionterror-httperrorcontext-errorbuilder-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T?>` whose value may be absent; a function changes the error of the status code with the body. A failure without a response becomes an error too. |
| [ToResultFromJsonOrDefaultAsync&lt;T, TError&gt;(Task&lt;HttpResponseMessage&gt;, Func&lt;TError, HttpErrorContext, Error&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageTaskExtensions_ToResultFromJsonOrDefaultAsync.md#toresultfromjsonordefaultasynct-terrortaskhttpresponsemessage-functerror-httperrorcontext-error-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T?>` whose value may be absent; a function returns the error for the body. A failure without a response becomes an error too. |
| [ToResultFromJsonOrDefaultAsync&lt;T&gt;(Task&lt;HttpResponseMessage&gt;, MapleResultHttpClientOptions, CancellationToken)](HttpResponseMessageTaskExtensions_ToResultFromJsonOrDefaultAsync.md#toresultfromjsonordefaultasyncttaskhttpresponsemessage-mapleresulthttpclientoptions-cancellationtoken) | Maps the response to a `Result<T?>` whose value may be absent, reading a problem details body into the error; a failure without a response becomes an error too. |

## Examples
```csharp
var result = await httpClient.GetAsync($"orders/{id}", cancellationToken)
    .ToResultFromJsonAsync<Order>(cancellationToken: cancellationToken);
```

## See Also
* [HttpResponseMessageExtensions](../HttpResponseMessageExtensions/HttpResponseMessageExtensions.md)
* [HttpClientErrors](../HttpClientErrors/HttpClientErrors.md)
* [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
* [Requests without a response](../../guides/requests-without-a-response.md)
