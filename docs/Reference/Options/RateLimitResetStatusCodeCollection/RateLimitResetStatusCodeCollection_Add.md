# RateLimitResetStatusCodeCollection.Add(HttpStatusCode) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitResetStatusCodeCollection.cs#L87" target="_blank">RateLimitResetStatusCodeCollection.cs</a>

Adds a status code; a code that is in the collection already is kept once.

```csharp
public void Add(HttpStatusCode statusCode);
```

### Parameters
#### `statusCode` [HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)
The status code, 400 or greater.

### Exceptions
#### [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)
`statusCode` is below 400: a success and a redirect have no retry hint.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the collection are read-only.

## Remarks
A code that is not defined in `HttpStatusCode` (e.g., `(HttpStatusCode)499`) can be added too. A hint makes any error retryable, so add a code only for an API that answers a used up limit with it; see [The status codes of a reset](../../../guides/retry-hint.md#the-status-codes-of-a-reset).

## Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.RateLimitResetStatusCodes.Add(HttpStatusCode.Forbidden);
```

## See Also
* [RateLimitResetStatusCodeCollection](RateLimitResetStatusCodeCollection.md)
* [Rate limits](../../../guides/retry-hint.md#the-status-codes-of-a-reset)
