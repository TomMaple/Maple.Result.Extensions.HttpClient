# ExceptionInfo.Message Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/ExceptionInfo.cs#L52" target="_blank">ExceptionInfo.cs</a>

Gets the message of the exception.

```csharp
public string? Message { get; }
```

### Property Value
[String](https://learn.microsoft.com/dotnet/api/system.string)

The message, only with [IncludeExceptionMessage](../../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md) and when it is not blank; otherwise, `null`. It is not safe to show: it can name the host, the port or a .NET type, or repeat a part of the content.

## See Also
* [ExceptionInfo](ExceptionInfo.md)
