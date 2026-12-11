# HttpClientErrors.RequestTimedOut Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs" target="_blank">HttpClientErrors.cs</a>

The request ended without a response, with the timeout of the client (`HttpClient.Timeout`, or `SocketsHttpHandler.ConnectTimeout`).

```csharp
public static class HttpClientErrors.RequestTimedOut
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HttpClientErrors.RequestTimedOut

## Remarks
A `ToResultAsync` method on the task of a request ([HttpResponseMessageTaskExtensions](../HttpResponseMessageTaskExtensions/HttpResponseMessageTaskExtensions.md)) returns it when the task fails with an [OperationCanceledException](https://learn.microsoft.com/dotnet/api/system.operationcanceledexception) whose inner exception is a [TimeoutException](https://learn.microsoft.com/dotnet/api/system.timeoutexception), as `HttpClient` documents its timeout. Any other cancellation (e.g., of the token of the caller) propagates.

The error has the category `Timeout` and no detail. The full name of the type of the exception is under [HttpErrorMetadataKeys.ExceptionType](../HttpErrorMetadataKeys.md), and its message (which has the value of the timeout, e.g., “The request was canceled due to the configured HttpClient.Timeout of 100 seconds elapsing.”) under [HttpErrorMetadataKeys.ExceptionMessage](../HttpErrorMetadataKeys.md) only with [IncludeExceptionMessage](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md).

With [HttpCompletionOption.ResponseHeadersRead](https://learn.microsoft.com/dotnet/api/system.net.http.httpcompletionoption), the timeout of `HttpClient` ends when the headers arrive: a body that is slow afterwards is not this error.

## Properties
| Name | Value | Description |
| ---- | ----- | ----------- |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs#L229" target="_blank">Uri</a> | `tag:mapledev.engineer,2026-03-03:errors:result/http-client/request-timed-out` | The type of the error, an [ErrorUri](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorUri/ErrorUri.md). |

## Fields
| Name | Value | Description |
| ---- | ----- | ----------- |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs#L234" target="_blank">Title</a> | `"The HTTP request timed out."` | The title of the error, a `String` constant. |

## Examples
```csharp
if (error.TypeUri == HttpClientErrors.RequestTimedOut.Uri)
{
    // the server did not answer in time: the request may still have been processed
}
```

## See Also
* [HttpClientErrors](HttpClientErrors.md)
* [HttpClientErrors.RequestFailed](HttpClientErrors.RequestFailed.md)
* [Requests without a response](../../guides/requests-without-a-response.md)
