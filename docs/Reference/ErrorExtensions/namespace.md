# Maple.Results.Extensions.HttpClient.ErrorExtensions Namespace
Provides the extension items that this package stores in an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md): the status code of the response, the kind of a failed request, and the exception.

```csharp
using Maple.Results.Extensions.HttpClient.ErrorExtensions;
```

## Classes
| Name | Description |
| ---- | ----------- |
| [ErrorHttpExtensions](ErrorHttpExtensions/ErrorHttpExtensions.md) | Extension methods of [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) that read what this package stores about the HTTP response of an error. |
| [ExceptionInfo](ExceptionInfo/ExceptionInfo.md) | The exception that an error of this package was created from. |
| [HttpRequestFailure](HttpRequestFailure/HttpRequestFailure.md) | The kind of failure that .NET reports for a request without a response, or for content that could not be read. |
| [HttpResponseStatus](HttpResponseStatus/HttpResponseStatus.md) | The status code of the HTTP response that an error was mapped from. |

## See Also
* [Maple.Results.Extensions.HttpClient namespace](../namespace.md)
* [The extension items](../../guides/mapping-responses.md#the-extension-items)
