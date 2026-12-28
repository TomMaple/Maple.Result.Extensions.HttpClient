# HttpResponseStatus Record
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/HttpResponseStatus.cs" target="_blank">HttpResponseStatus.cs</a>

The status code of the HTTP response that an error was mapped from.

```csharp
public sealed record HttpResponseStatus : IErrorExtension<HttpResponseStatus>
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HttpResponseStatus<br>
Implements [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtensionT/IErrorExtensionT.md)&lt;HttpResponseStatus&gt;, [IEquatable](https://learn.microsoft.com/dotnet/api/system.iequatable-1)&lt;HttpResponseStatus&gt;

## Remarks
This is an extension item (see [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtension/IErrorExtension.md)) that every error mapped from a response has, whatever its body or a `mapError` function says. [TryGetHttpStatusCode(Error, HttpStatusCode)](../ErrorHttpExtensions/ErrorHttpExtensions_TryGetHttpStatusCode.md) reads only the status code.

The error of an `HttpRequestException` with a status code and no other cause (e.g., of `EnsureSuccessStatusCode` in a handler) has it too; an error of a request that ended without a response has none.

It is an internal item: it describes the call of this client, so a service that passes the error on does not write it into its response. To send it on purpose, add it as metadata in [ConfigureError](../../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md).

## Constructors
| Name | Description |
| ---- | ----------- |
| [HttpResponseStatus(HttpStatusCode, Nullable&lt;HttpStatusCode&gt;)](HttpResponseStatus_constructors.md) | Creates the item. |

## Properties
| Name | Description |
| ---- | ----------- |
| [ProblemStatusCode](HttpResponseStatus_ProblemStatusCode.md) | Gets the `status` member of problem details of a response with a success status code. |
| [StatusCode](HttpResponseStatus_StatusCode.md) | Gets the status code of the response as it was received. |

## Methods
| Name | Description |
| ---- | ----------- |
| [TryRead(String, HttpResponseStatus)](HttpResponseStatus_TryRead.md) | Reads an item from its written text. |
| [Write()](HttpResponseStatus_Write.md) | Writes the item as a text. |

## Examples
```csharp
if (error.TryGet<HttpResponseStatus>(out var responseStatus)
    && responseStatus.ProblemStatusCode is { } problemStatusCode)
{
    logger.LogWarning(
        "The service answered with {StatusCode} and the problem {ProblemStatusCode}.",
        (int)responseStatus.StatusCode,
        (int)problemStatusCode);
}
```

## See Also
* [ErrorHttpExtensions](../ErrorHttpExtensions/ErrorHttpExtensions.md)
* [The extension items](../../../guides/mapping-responses.md#the-extension-items)
