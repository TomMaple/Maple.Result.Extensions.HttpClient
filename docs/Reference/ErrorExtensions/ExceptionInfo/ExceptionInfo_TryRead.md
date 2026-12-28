# ExceptionInfo.TryRead(String, ExceptionInfo) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/ExceptionInfo.cs#L69" target="_blank">ExceptionInfo.cs</a>

Reads an item from the text that [Write()](ExceptionInfo_Write.md) returned.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public static bool TryRead(string? value, out ExceptionInfo? item);
```

### Parameters
#### `value` [String](https://learn.microsoft.com/dotnet/api/system.string)
The written text: a JSON object with `typeName`, a text, and `message`, a text or `null`, which can be missing.

#### `item` [ExceptionInfo](ExceptionInfo.md)
When this method returns, the item; `null` if the `value` cannot be read.

### Returns
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

`true` if the item was read; otherwise, `false`. This method never throws.

## Remarks
It is the method of [IErrorExtension&lt;TSelf&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtensionT/IErrorExtensionT.md) that [Error.TryGet&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGet.md) calls for an item that another .NET process wrote. Application code rarely calls it.

A member with another name is ignored, so a later version can add one.

A `typeName` or a `message` that is not valid Unicode (e.g., the escape of a lone surrogate, `\ud800`) is not read, so there is no item.

## See Also
* [ExceptionInfo](ExceptionInfo.md)
* [Write()](ExceptionInfo_Write.md)
