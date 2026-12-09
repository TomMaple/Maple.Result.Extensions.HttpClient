# HttpErrorMetadataKeys Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorMetadataKeys.cs" target="_blank">HttpErrorMetadataKeys.cs</a>

The keys of the [Metadata](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_Metadata.md) entries that this package adds to an error for content that could not be read or deserialized, for a request without a response (see [HttpClientErrors](HttpClientErrors/HttpClientErrors.md)), or for problem details of a response with a success status code (see [MapSuccessProblemDetailsAsError](MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapSuccessProblemDetailsAsError.md)).

```csharp
public static class HttpErrorMetadataKeys
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HttpErrorMetadataKeys

## Remarks
The keys and the types of their values are a contract, so they never change: when an error is written as problem details (*RFC 9457*), each entry is a member of that object, which other services and clients read.

The keys that describe an HTTP call are those of the core, shared by the packages that write and read HTTP: [HttpMetadataKeys](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Http/HttpMetadataKeys.md) (`Maple.Results.Http`) has `httpStatusCode`, on every error mapped from a response, and `httpRequestError`, on [HttpClientErrors.UnreadableContent](HttpClientErrors/HttpClientErrors.UnreadableContent.md) and [HttpClientErrors.RequestFailed](HttpClientErrors/HttpClientErrors.RequestFailed.md). The retry hint of a `Retry-After` header is stored under the keys of [ResilienceMetadataKeys](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/ResilienceMetadataKeys.md) of *Maple.Result.Extensions.Resilience.Abstractions*. [The metadata keys](../guides/mapping-responses.md#the-metadata-keys) lists every key that the package sets.

[Error.TryGetMetadata&lt;T&gt;(String, T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGetMetadata.md) does not convert a value: to read a key directly, use the type of the table. A key is found whatever its case, as every lookup of `Maple.Result` does.

## Fields
| Name | Value | Description |
| ---- | ----- | ----------- |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorMetadataKeys.cs#L38" target="_blank">ExceptionMessage</a> | `"exceptionMessage"` | The message of the exception (a `String`), on an error of [HttpClientErrors](HttpClientErrors/HttpClientErrors.md) when [IncludeExceptionMessage](MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md) is set and the message is not empty. |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorMetadataKeys.cs#L46" target="_blank">ExceptionType</a> | `"exceptionType"` | The full name of the type of the exception (a `String`, e.g., `System.Text.Json.JsonException`), on an error that this package creates for content that could not be read or deserialized, or for a request without a response (see [HttpClientErrors](HttpClientErrors/HttpClientErrors.md) and [HttpResponseMessageTaskExtensions](HttpResponseMessageTaskExtensions/HttpResponseMessageTaskExtensions.md)). |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorMetadataKeys.cs#L64" target="_blank">ProblemStatusCode</a> | `"problemStatusCode"` | The `status` member of a problem details body (an `Int32`) of a response with a success status code, which [MapSuccessProblemDetailsAsError](MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapSuccessProblemDetailsAsError.md) maps to an error. It is stored next to `httpStatusCode`, the success status code that was received, whenever the member is a whole number from 100 to 599; only a code from 400 to 599 gives the category and decides whether the retry hint is read. An error response has none. |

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
* [HttpMetadataKeys](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Http/HttpMetadataKeys.md)
* [The metadata keys](../guides/mapping-responses.md#the-metadata-keys)
