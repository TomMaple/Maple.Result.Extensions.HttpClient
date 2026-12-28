# HttpRequestFailure.RequestError Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/HttpRequestFailure.cs#L39" target="_blank">HttpRequestFailure.cs</a>

Gets the kind of failure.

```csharp
public HttpRequestError RequestError { get; }
```

### Property Value
[HttpRequestError](https://learn.microsoft.com/dotnet/api/system.net.http.httprequesterror)

The kind, e.g., `NameResolutionError` or `ResponseEnded`.

## See Also
* [HttpRequestFailure](HttpRequestFailure.md)
