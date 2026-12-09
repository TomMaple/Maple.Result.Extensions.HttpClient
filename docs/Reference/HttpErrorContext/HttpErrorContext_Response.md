# HttpErrorContext.Response Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorContext.cs#L141" target="_blank">HttpErrorContext.cs</a>

Gets the response: its status code, headers, content headers and request.

```csharp
public HttpResponseMessage Response { get; }
```

### Property Value
[HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage)

## Remarks
The body is in [Content](HttpErrorContext_Content.md); it has been read already.

## See Also
* [HttpErrorContext](HttpErrorContext.md)
