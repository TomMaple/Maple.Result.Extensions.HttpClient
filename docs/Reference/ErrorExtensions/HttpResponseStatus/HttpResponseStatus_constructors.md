# HttpResponseStatus Constructor
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/HttpResponseStatus.cs#L39" target="_blank">HttpResponseStatus.cs</a>

Initializes a new instance of the [HttpResponseStatus](HttpResponseStatus.md) record.

```csharp
public sealed record HttpResponseStatus(HttpStatusCode StatusCode, HttpStatusCode? ProblemStatusCode) : IErrorExtension<HttpResponseStatus>;
```

### Parameters
#### `StatusCode` [HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)
The status code of the response as it was received.

#### `ProblemStatusCode` [Nullable](https://learn.microsoft.com/dotnet/api/system.nullable-1)&lt;[HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)&gt;
The `status` member of problem details of a response with a success status code; otherwise, `null`.


## Remarks
The package creates the item itself. Application code creates one for an error of its own that should look like one of this package, e.g., in a test.

## See Also
* [HttpResponseStatus](HttpResponseStatus.md)
