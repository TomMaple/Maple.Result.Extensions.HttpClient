# HttpResponseStatus.ProblemStatusCode Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/HttpResponseStatus.cs#L57" target="_blank">HttpResponseStatus.cs</a>

Gets the `status` member of problem details of a response with a success status code.

```csharp
public HttpStatusCode? ProblemStatusCode { get; }
```

### Property Value
[Nullable](https://learn.microsoft.com/dotnet/api/system.nullable-1)&lt;[HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)&gt;

The code (100 to 599) of the body that [MapSuccessProblemDetailsAsError](../../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapSuccessProblemDetailsAsError.md) maps to an error; otherwise, `null`. An error response has none: its status code decides, and the member is advisory (*RFC 9457*, section 3.1.2).

## See Also
* [HttpResponseStatus](HttpResponseStatus.md)
