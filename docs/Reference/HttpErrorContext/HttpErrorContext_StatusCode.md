# HttpErrorContext.StatusCode Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorContext.cs#L150" target="_blank">HttpErrorContext.cs</a>

Gets the status code of the response.

```csharp
public HttpStatusCode StatusCode { get; }
```

### Property Value
[HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)

## Remarks
It is read from [Response](HttpErrorContext_Response.md): `Response.StatusCode`.

For problem details of a success, it is the success status code that was received; the status that the body states is [ProblemStatusCode](HttpErrorContext_ProblemStatusCode.md).

## See Also
* [HttpErrorContext](HttpErrorContext.md)
