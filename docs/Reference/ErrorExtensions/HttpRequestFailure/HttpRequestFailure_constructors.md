# HttpRequestFailure Constructor
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/HttpRequestFailure.cs#L34" target="_blank">HttpRequestFailure.cs</a>

Initializes a new instance of the [HttpRequestFailure](HttpRequestFailure.md) record.

```csharp
public sealed record HttpRequestFailure(HttpRequestError RequestError) : IErrorExtension<HttpRequestFailure>;
```

### Parameters
#### `RequestError` [HttpRequestError](https://learn.microsoft.com/dotnet/api/system.net.http.httprequesterror)
The kind of failure, e.g., `NameResolutionError`.


## Remarks
The package creates the item itself. Application code creates one for an error of its own that should look like one of this package, e.g., in a test.

## See Also
* [HttpRequestFailure](HttpRequestFailure.md)
