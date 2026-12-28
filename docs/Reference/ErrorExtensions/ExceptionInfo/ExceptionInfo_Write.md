# ExceptionInfo.Write() Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/ExceptionInfo.cs#L91" target="_blank">ExceptionInfo.cs</a>

Writes the item as a text: a JSON object, e.g., `{"typeName":"System.Text.Json.JsonException"}`.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public string Write();
```

### Returns
[String](https://learn.microsoft.com/dotnet/api/system.string)

The text, which [TryRead(String, ExceptionInfo)](ExceptionInfo_TryRead.md) reads back.

## Remarks
It is the method of [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtension/IErrorExtension.md) that a serializer calls to write the item for another .NET process, and that the equality of an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) compares. The text is not written into a response.

With a [Message](ExceptionInfo_Message.md), the object has a second member, `message`. The names are a contract and never change.

## See Also
* [ExceptionInfo](ExceptionInfo.md)
* [TryRead(String, ExceptionInfo)](ExceptionInfo_TryRead.md)
