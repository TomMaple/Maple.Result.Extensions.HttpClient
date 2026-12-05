# HttpErrorMetadataKeys Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorMetadataKeys.cs" target="_blank">HttpErrorMetadataKeys.cs</a>

The keys of the [Metadata](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_Metadata.md) entries that this package adds to an error mapped from an HTTP response.

```csharp
public static class HttpErrorMetadataKeys
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HttpErrorMetadataKeys

## Remarks
The keys and the types of their values are a contract, so they never change: when an error is written as problem details (*RFC 9457*), each entry is a member of that object, which other services and clients read.

The entries are added after the body was mapped (by the package or by a `mapError` function), so they replace the entries of the same keys, and before [ConfigureError](MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md), which can change them. The retry hint of a `Retry-After` header is stored under the keys of [ResilienceMetadataKeys](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/ResilienceMetadataKeys.md) of *Maple.Result.Extensions.Resilience.Abstractions*.

[Error.TryGetMetadata&lt;T&gt;(String, T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGetMetadata.md) does not convert a value: to read a key directly, use the type of the table. A key is found whatever its case, as every lookup of `Maple.Result` does.

## Fields
| Name | Value | Description |
| ---- | ----- | ----------- |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorMetadataKeys.cs#L26" target="_blank">ExceptionMessage</a> | `"exceptionMessage"` | The message of the exception (a `String`), on an error of [HttpClientErrors](HttpClientErrors/HttpClientErrors.md) when [IncludeExceptionMessage](MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md) is set and the message is not empty. |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorMetadataKeys.cs#L33" target="_blank">ExceptionType</a> | `"exceptionType"` | The full name of the type of the exception (a `String`, e.g., `System.Text.Json.JsonException`), on an error that this package creates for content that could not be read or deserialized (see [HttpClientErrors](HttpClientErrors/HttpClientErrors.md)). |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorMetadataKeys.cs#L40" target="_blank">HttpRequestError</a> | `"httpRequestError"` | The name of the [HttpRequestError](https://learn.microsoft.com/dotnet/api/system.net.http.httprequesterror) value of the exception (a `String`, e.g., `ResponseEnded`), on the error [HttpClientErrors.UnreadableContent](HttpClientErrors/HttpClientErrors.UnreadableContent.md) when the exception has one other than `Unknown`. |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorMetadataKeys.cs#L46" target="_blank">HttpStatusCode</a> | `"httpStatusCode"` | The status code of the response (an `Int32`, e.g., `404`), on every error mapped from a response. Read it with [TryGetHttpStatusCode(Error, HttpStatusCode)](ErrorHttpExtensions/ErrorHttpExtensions_TryGetHttpStatusCode.md), which accepts more forms of the value. |

## Examples
```csharp
if (error.TryGetMetadata<string>(HttpErrorMetadataKeys.ExceptionType, out var exceptionType))
{
    logger.LogWarning("The content could not be read: {ExceptionType}.", exceptionType);
}
```

## See Also
* [ErrorHttpExtensions](ErrorHttpExtensions/ErrorHttpExtensions.md)
* [HttpClientErrors](HttpClientErrors/HttpClientErrors.md)
* [What every error gets](../guides/mapping-responses.md#what-every-error-gets)
