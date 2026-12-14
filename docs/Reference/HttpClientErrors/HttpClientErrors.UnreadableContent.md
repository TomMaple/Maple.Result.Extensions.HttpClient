# HttpClientErrors.UnreadableContent Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs" target="_blank">HttpClientErrors.cs</a>

The status code and the headers of the response arrived, but reading its content failed (e.g., the connection was dropped).

```csharp
public static class HttpClientErrors.UnreadableContent
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HttpClientErrors.UnreadableContent

## Remarks
The error has the category `Unavailable`: the failure is transient. Every method that maps a response returns it when an [IOException](https://learn.microsoft.com/dotnet/api/system.io.ioexception) or an [HttpRequestException](https://learn.microsoft.com/dotnet/api/system.net.http.httprequestexception) is thrown while the content is read, for a success status code and for an error status code; a `mapError` function is not called then. The full name of the type of the exception is in the metadata under [HttpErrorMetadataKeys.ExceptionType](../HttpErrorMetadataKeys.md), and the name of its [HttpRequestError](https://learn.microsoft.com/dotnet/api/system.net.http.httprequesterror) (other than `Unknown`) under [HttpMetadataKeys.HttpRequestError](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Http/HttpMetadataKeys.md) of the core.

The detail is a fixed text for that `HttpRequestError`, e.g., “The response ended before it was complete.” for `ResponseEnded` or “The response is not valid HTTP.” for `InvalidResponse`; an exception without one has no detail. The message of the exception is not the detail, as it can name the host and the port: it is stored under [HttpErrorMetadataKeys.ExceptionMessage](../HttpErrorMetadataKeys.md) only with [IncludeExceptionMessage](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md).

On an error status code, the error has the retry hint of the headers (e.g., `Retry-After`) too, as any error mapped from that status code.

## Properties
| Name | Value | Description |
| ---- | ----- | ----------- |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs#L267" target="_blank">Uri</a> | `tag:mapledev.engineer,2026-03-03:errors:result/http-client/unreadable-content` | The type of the error, an [ErrorUri](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorUri/ErrorUri.md). |

## Fields
| Name | Value | Description |
| ---- | ----- | ----------- |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs#L272" target="_blank">Title</a> | `"The HTTP response content could not be read."` | The title of the error, a `String` constant. |

## Examples
```csharp
if (error.TypeUri == HttpClientErrors.UnreadableContent.Uri
    && error.TryGetMetadata<string>(HttpMetadataKeys.HttpRequestError, out var requestError))
{
    logger.LogWarning("The body of the response was cut off: {HttpRequestError}.", requestError);
}
```

## See Also
* [HttpClientErrors](HttpClientErrors.md)
* [HttpClientErrors.InvalidSuccessContent](HttpClientErrors.InvalidSuccessContent.md)
* [The errors of this package](../../guides/mapping-responses.md#the-errors-of-this-package)
