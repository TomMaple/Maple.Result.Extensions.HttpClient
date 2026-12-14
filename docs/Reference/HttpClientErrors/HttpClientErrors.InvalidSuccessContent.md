# HttpClientErrors.InvalidSuccessContent Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs" target="_blank">HttpClientErrors.cs</a>

The response has a success status code, but its content is not a value of the expected type (it is empty, the *JSON* value `null`, or cannot be deserialized).

```csharp
public static class HttpClientErrors.InvalidSuccessContent
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HttpClientErrors.InvalidSuccessContent

## Remarks
The error has the category `Critical`: the server broke the contract of its API, or the expected type is wrong; neither is an expected error that a retry or the client of a service could fix (`Failure`, written as a 422). A `ToResultFromJsonAsync<T>` method returns it, as a successful result always has a value. A [ToResultFromJsonOrDefaultAsync&lt;T&gt;](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultFromJsonOrDefaultAsync.md) method reads a response without content and the *JSON* value `null` as a success with the default value of `T`, and returns it only for content that is not a `T`.

Its detail is a fixed text for each case: “The response has no content.”, “The content of the response is the JSON value ‘null’.”, or, for content that cannot be deserialized, “The content is not valid JSON for the expected type (line 1, byte 21).”, with the position where the reading stopped, counted from 1 (*System.Text.Json* counts from 0), or without a position when the exception has none.

When the content could not be deserialized, the full name of the type of the exception is in the metadata, under [HttpErrorMetadataKeys.ExceptionType](../HttpErrorMetadataKeys.md). Its message is not the detail, as it names the expected type and can repeat a part of the content: it is stored under [HttpErrorMetadataKeys.ExceptionMessage](../HttpErrorMetadataKeys.md) only with [IncludeExceptionMessage](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md).

## Properties
| Name | Value | Description |
| ---- | ----- | ----------- |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs#L75" target="_blank">Uri</a> | `tag:mapledev.engineer,2026-03-03:errors:result/http-client/invalid-success-content` | The type of the error, an [ErrorUri](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorUri/ErrorUri.md). |

## Fields
| Name | Value | Description |
| ---- | ----- | ----------- |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs#L80" target="_blank">Title</a> | `"The HTTP response content could not be deserialized."` | The title of the error, a `String` constant. |

## See Also
* [HttpClientErrors](HttpClientErrors.md)
* [HttpClientErrors.UnreadableContent](HttpClientErrors.UnreadableContent.md)
* [A successful response](../../guides/mapping-responses.md#a-successful-response)
