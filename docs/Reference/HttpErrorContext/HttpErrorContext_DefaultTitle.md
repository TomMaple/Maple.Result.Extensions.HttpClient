# HttpErrorContext.DefaultTitle Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorContext.cs#L100" target="_blank">HttpErrorContext.cs</a>

Gets the phrase of the status code of the response (e.g., “Not Found”), the title of an error that has no title of its own.

```csharp
public string DefaultTitle { get; }
```

### Property Value
[String](https://learn.microsoft.com/dotnet/api/system.string)

## Remarks
The phrase is the one of *RFC 9110* and of the HTTP status code registry, not the reason phrase of the response: HTTP/2 and HTTP/3 have none, and a server can send any text. A status code that is not registered has “Unknown Error”.

For problem details of a success ([MapSuccessProblemDetailsAsError](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapSuccessProblemDetailsAsError.md)), it is the phrase of the [ProblemStatusCode](HttpErrorContext_ProblemStatusCode.md) when that is an error code (400 to 599); otherwise, “The response reports a problem.”

## See Also
* [HttpErrorContext](HttpErrorContext.md)
