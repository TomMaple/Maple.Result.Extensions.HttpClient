# RetryAfterStatusCodeCollection.Add(HttpStatusCode) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RetryAfterStatusCodeCollection.cs#L91" target="_blank">RetryAfterStatusCodeCollection.cs</a>

Adds a status code; a code that is in the collection already is kept once.

```csharp
public void Add(HttpStatusCode statusCode);
```

### Parameters
#### `statusCode` [HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)
The status code, 400 or greater.

### Exceptions
#### [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)
`statusCode` is below 400: a success has no retry hint, and on a 3xx `Retry-After` times a redirect (*RFC 9110*, section 10.2.3).

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the collection are read-only.

## Remarks
A code that is not defined in `HttpStatusCode` (e.g., `(HttpStatusCode)499`) can be added too. A hint makes any error retryable, so add a code only for a server that sends a hint on it on purpose; see [Why not on every status code?](../../../guides/retry-hint.md#why-not-on-every-status-code).

## Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.RetryAfterStatusCodes.Add(HttpStatusCode.Conflict);
```

## See Also
* [RetryAfterStatusCodeCollection](RetryAfterStatusCodeCollection.md)
* [Retry hint](../../../guides/retry-hint.md#more-status-codes)
