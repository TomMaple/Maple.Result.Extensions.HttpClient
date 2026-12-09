# HttpErrorContext.RequestUri Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorContext.cs#L135" target="_blank">HttpErrorContext.cs</a>

Gets the *URI* of the request of the response, or `null` when the response has no request or the request has no *URI*.

```csharp
public Uri? RequestUri { get; }
```

### Property Value
[Uri](https://learn.microsoft.com/dotnet/api/system.uri)

The *URI*, or `null`.

## Remarks
It is read from [Response](HttpErrorContext_Response.md) each time: `Response.RequestMessage?.RequestUri`.

## See Also
* [HttpErrorContext](HttpErrorContext.md)
