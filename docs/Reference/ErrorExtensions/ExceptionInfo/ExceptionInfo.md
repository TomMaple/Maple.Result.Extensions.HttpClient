# ExceptionInfo Record
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/ExceptionInfo.cs" target="_blank">ExceptionInfo.cs</a>

The exception that an error of this package was created from.

```csharp
public sealed record ExceptionInfo : IErrorExtension<ExceptionInfo>
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → ExceptionInfo<br>
Implements [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtensionT/IErrorExtensionT.md)&lt;ExceptionInfo&gt;, [IEquatable](https://learn.microsoft.com/dotnet/api/system.iequatable-1)&lt;ExceptionInfo&gt;

## Remarks
This is an extension item (see [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtension/IErrorExtension.md)) of the errors for content that could not be read or deserialized, and for a request without a response (see [HttpClientErrors](../../HttpClientErrors/HttpClientErrors.md)). It has the type of the exception and, only with [IncludeExceptionMessage](../../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md), its message; an error has no exception itself.

It is an internal item: a service that passes the error on does not write it into its response. It is in the logs that write the items of an error, and in an error that a serializer writes for another .NET process.

## Constructors
| Name | Description |
| ---- | ----------- |
| [ExceptionInfo(String, String)](ExceptionInfo_constructors.md) | Creates the item. |

## Properties
| Name | Description |
| ---- | ----------- |
| [Message](ExceptionInfo_Message.md) | Gets the message of the exception. |
| [TypeName](ExceptionInfo_TypeName.md) | Gets the full name of the type of the exception. |

## Methods
| Name | Description |
| ---- | ----------- |
| [TryRead(String, ExceptionInfo)](ExceptionInfo_TryRead.md) | Reads an item from its written text. |
| [Write()](ExceptionInfo_Write.md) | Writes the item as a text. |

## Examples
```csharp
if (error.TryGet<ExceptionInfo>(out var exceptionInfo))
{
    logger.LogWarning("The content could not be read: {ExceptionType}.", exceptionInfo.TypeName);
}
```

## See Also
* [HttpClientErrors](../../HttpClientErrors/HttpClientErrors.md)
* [MapleResultHttpClientOptions.IncludeExceptionMessage](../../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md)
* [The extension items](../../../guides/mapping-responses.md#the-extension-items)
