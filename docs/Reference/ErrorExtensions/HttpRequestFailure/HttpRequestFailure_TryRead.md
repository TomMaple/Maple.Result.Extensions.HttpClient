# HttpRequestFailure.TryRead(String, HttpRequestFailure) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/HttpRequestFailure.cs#L51" target="_blank">HttpRequestFailure.cs</a>

Reads an item from the text that [Write()](HttpRequestFailure_Write.md) returned.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public static bool TryRead(string? value, out HttpRequestFailure? item);
```

### Parameters
#### `value` [String](https://learn.microsoft.com/dotnet/api/system.string)
The written text: the name of the kind of failure, with its case.

#### `item` [HttpRequestFailure](HttpRequestFailure.md)
When this method returns, the item; `null` if the `value` cannot be read.

### Returns
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

`true` if the item was read; otherwise, `false`. This method never throws.

## Remarks
It is the method of [IErrorExtension&lt;TSelf&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtensionT/IErrorExtensionT.md) that [Error.TryGet&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGet.md) calls for an item that another .NET process wrote. Application code rarely calls it.

Any other text is not read, e.g., a name in another case or with white space around it.

## See Also
* [HttpRequestFailure](HttpRequestFailure.md)
* [Write()](HttpRequestFailure_Write.md)
