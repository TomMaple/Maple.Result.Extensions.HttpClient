# HttpErrorContext.ProblemStatusCode Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorContext.cs#L132" target="_blank">HttpErrorContext.cs</a>

Gets the `status` member of problem details of a response with a success status code, which [MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapSuccessProblemDetailsAsError.md) maps to an error.

```csharp
public HttpStatusCode? ProblemStatusCode { get; }
```

### Property Value
[Nullable](https://learn.microsoft.com/dotnet/api/system.nullable-1)&lt;[HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)&gt;

The status code that the body states, when it is a whole number from 100 to 599; otherwise, and for an error response, `null`.

## Remarks
[StatusCode](HttpErrorContext_StatusCode.md) is still the success status code that was received. The error stores this one in its [HttpResponseStatus](../ErrorExtensions/HttpResponseStatus/HttpResponseStatus.md) item; when it is an error code (400 to 599), it gives [DefaultCategory](HttpErrorContext_DefaultCategory.md) and [DefaultTitle](HttpErrorContext_DefaultTitle.md), and the headers of the retry hint are read as on an error response.

## Examples
```csharp
var options = new MapleResultHttpClientOptions
{
    ConfigureError = (context, builder) =>
    {
        if (context.Response.IsSuccessStatusCode
            && context.ProblemStatusCode is null)
        {
            builder.WithDetail("The service reported a problem without a status.");
        }
    }
};
```

## See Also
* [HttpErrorContext](HttpErrorContext.md)
* [MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapSuccessProblemDetailsAsError.md)
* [Problem details of a success](../../guides/mapping-responses.md#problem-details-of-a-success)
