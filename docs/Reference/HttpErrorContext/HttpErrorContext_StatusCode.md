# HttpErrorContext.StatusCode Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorContext.cs#L104" target="_blank">HttpErrorContext.cs</a>

Gets the status code of the response.

```csharp
public HttpStatusCode StatusCode { get; }
```

### Property Value
[HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)

## Remarks
It is read from [Response](HttpErrorContext_Response.md): `Response.StatusCode`.

## See Also
* [HttpErrorContext](HttpErrorContext.md)
