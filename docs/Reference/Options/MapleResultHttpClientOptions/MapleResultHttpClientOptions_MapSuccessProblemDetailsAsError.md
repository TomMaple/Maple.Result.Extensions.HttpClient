# MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L262" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets or sets a value that tells whether a response with a success status code and a problem details body (`application/problem+json`) is an error.

```csharp
public bool MapSuccessProblemDetailsAsError { get; set; }
```

### Property Value
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

`true` (the default) to map such a response to an error; `false` to read it as a success.

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The value is set on a read-only instance.

## Remarks
A server that sends problem details states that the body is a problem, whatever the status code says. Every method maps such a response as an error response, with the `mapError` function of the caller when there is one. Set it to `false` to let the status code alone decide: a `200` with problem details is then a success, and `ToResultFromJsonAsync<T>` reads its body as the value, which usually gives an empty value or [HttpClientErrors.InvalidSuccessContent](../../HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md). Only the media type decides, exactly `application/problem+json` (its case and its parameters ignored): never `application/json` or another `+json` type, which are those of a normal success, and never the members of the body. The body is read up to [MaxErrorContentSize](MapleResultHttpClientOptions_MaxErrorContentSize.md).

The `status` member of the body plays the part of the status code of an error response, when it is an error code (400 to 599): it gives the category (with [MapStatus](MapleResultHttpClientOptions_MapStatus.md)), the title of an error without one, and decides whether the retry hint is read ([RetryAfterStatusCodes](MapleResultHttpClientOptions_RetryAfterStatusCodes.md)), from the `Retry-After` header and from the body. Without such a status, or when the body cannot be read as a *JSON* object or is longer than the limit, the error has the category `Failure`, the title “The response reports a problem.” and no retry hint.

The [HttpResponseStatus](../../ErrorExtensions/HttpResponseStatus/HttpResponseStatus.md) item of the error has the success status code that was received ([StatusCode](../../ErrorExtensions/HttpResponseStatus/HttpResponseStatus_StatusCode.md)), and as [ProblemStatusCode](../../ErrorExtensions/HttpResponseStatus/HttpResponseStatus_ProblemStatusCode.md) the `status` member when it is a status code (100 to 599). The [HttpErrorContext](../../HttpErrorContext/HttpErrorContext.md) has both ([StatusCode](../../HttpErrorContext/HttpErrorContext_StatusCode.md), [ProblemStatusCode](../../HttpErrorContext/HttpErrorContext_ProblemStatusCode.md)). An error response is not affected: its status code decides.

## Examples
```csharp
// By default: HTTP/1.1 200 OK, Content-Type: application/problem+json, {"title":"Out of stock","status":409}
var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: cancellationToken);
// result.Error: Conflict, “Out of stock”; its HttpResponseStatus has the status codes 200 and 409

// This service returns a problem document as the value of a successful preview, so its client reads it as a success.
services.AddHttpClient<ValidationPreviewClient>()
    .AddMapleResult(options => options.MapSuccessProblemDetailsAsError = false);
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [HttpErrorContext.ProblemStatusCode](../../HttpErrorContext/HttpErrorContext_ProblemStatusCode.md)
* [Problem details of a success](../../../guides/mapping-responses.md#problem-details-of-a-success)
