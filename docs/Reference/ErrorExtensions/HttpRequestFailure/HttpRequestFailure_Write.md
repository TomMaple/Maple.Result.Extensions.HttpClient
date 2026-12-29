# HttpRequestFailure.Write() Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/HttpRequestFailure.cs#L71" target="_blank">HttpRequestFailure.cs</a>

Writes the item as a text: the name of its [RequestError](HttpRequestFailure_RequestError.md), e.g., `NameResolutionError`.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public string Write();
```

### Returns
[String](https://learn.microsoft.com/dotnet/api/system.string)

The text, which [TryRead(String, HttpRequestFailure)](HttpRequestFailure_TryRead.md) reads back.

## Remarks
It is the method of [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtension/IErrorExtension.md) that a serializer calls to write the item for another .NET process, and that the equality of an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) compares. The text is not written into a response.

A value of the enum without a name is written as its number.

## See Also
* [HttpRequestFailure](HttpRequestFailure.md)
* [TryRead(String, HttpRequestFailure)](HttpRequestFailure_TryRead.md)
