# HttpResponseStatus.TryRead(String, HttpResponseStatus) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/HttpResponseStatus.cs#L69" target="_blank">HttpResponseStatus.cs</a>

Reads an item from the text that [Write()](HttpResponseStatus_Write.md) returned.

```csharp
public static bool TryRead(string? value, out HttpResponseStatus? item);
```

### Parameters
#### `value` [String](https://learn.microsoft.com/dotnet/api/system.string)
The written text: a JSON object with `statusCode`, a number from 0 to 999, and `problemStatusCode`, such a number or `null`, which can be missing.

#### `item` [HttpResponseStatus](HttpResponseStatus.md)
When this method returns, the item; `null` if the `value` cannot be read.

### Returns
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

`true` if the item was read; otherwise, `false`. This method never throws.

## Remarks
It is the method of [IErrorExtension&lt;TSelf&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtensionT/IErrorExtensionT.md) that [Error.TryGet&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGet.md) calls for an item that another .NET process wrote. Application code rarely calls it.

A member with another name is ignored, so a later version can add one.

JSON with a text or a name that is not valid Unicode (e.g., the escape of a lone surrogate, `\ud800`) is not read.

## See Also
* [HttpResponseStatus](HttpResponseStatus.md)
* [Write()](HttpResponseStatus_Write.md)
