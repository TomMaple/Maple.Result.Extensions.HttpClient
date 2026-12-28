# HttpResponseStatus.Write() Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/HttpResponseStatus.cs#L103" target="_blank">HttpResponseStatus.cs</a>

Writes the item as a text: a JSON object, e.g., `{"statusCode":404}`.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public string Write();
```

### Returns
[String](https://learn.microsoft.com/dotnet/api/system.string)

The text, which [TryRead(String, HttpResponseStatus)](HttpResponseStatus_TryRead.md) reads back.

## Remarks
It is the method of [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtension/IErrorExtension.md) that a serializer calls to write the item for another .NET process, and that the equality of an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) compares. The text is not written into a response.

With a [ProblemStatusCode](HttpResponseStatus_ProblemStatusCode.md), the object has a second member: `{"statusCode":200,"problemStatusCode":409}`. The names are a contract and never change.

## See Also
* [HttpResponseStatus](HttpResponseStatus.md)
* [TryRead(String, HttpResponseStatus)](HttpResponseStatus_TryRead.md)
