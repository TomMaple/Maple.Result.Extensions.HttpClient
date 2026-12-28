# HttpRequestFailure Record
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/HttpRequestFailure.cs" target="_blank">HttpRequestFailure.cs</a>

The kind of failure that .NET reports for a request without a response, or for content that could not be read.

```csharp
public sealed record HttpRequestFailure : IErrorExtension<HttpRequestFailure>
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HttpRequestFailure<br>
Implements [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtensionT/IErrorExtensionT.md)&lt;HttpRequestFailure&gt;, [IEquatable](https://learn.microsoft.com/dotnet/api/system.iequatable-1)&lt;HttpRequestFailure&gt;

## Remarks
This is an extension item (see [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtension/IErrorExtension.md)) of the errors [HttpClientErrors.RequestFailed](../../HttpClientErrors/HttpClientErrors.RequestFailed.md) and [HttpClientErrors.UnreadableContent](../../HttpClientErrors/HttpClientErrors.UnreadableContent.md). An error has none when .NET gives no kind (`HttpRequestError.Unknown`).

It is an internal item: it describes the call of this client, so a service that passes the error on does not write it into its response. To send it on purpose, add it as metadata in [ConfigureError](../../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md).

## Constructors
| Name | Description |
| ---- | ----------- |
| [HttpRequestFailure(HttpRequestError)](HttpRequestFailure_constructors.md) | Creates the item. |

## Properties
| Name | Description |
| ---- | ----------- |
| [RequestError](HttpRequestFailure_RequestError.md) | Gets the kind of failure. |

## Methods
| Name | Description |
| ---- | ----------- |
| [TryRead(String, HttpRequestFailure)](HttpRequestFailure_TryRead.md) | Reads an item from its written text. |
| [Write()](HttpRequestFailure_Write.md) | Writes the item as a text. |

## Examples
```csharp
if (error.TryGet<HttpRequestFailure>(out var failure)
    && failure.RequestError == HttpRequestError.NameResolutionError)
{
    logger.LogError("The host of the order service is not known; check its address in the settings.");
}
```

## See Also
* [HttpClientErrors](../../HttpClientErrors/HttpClientErrors.md)
* [Requests without a response](../../../guides/requests-without-a-response.md)
* [The extension items](../../../guides/mapping-responses.md#the-extension-items)
