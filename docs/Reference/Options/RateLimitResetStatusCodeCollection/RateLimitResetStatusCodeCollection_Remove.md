# RateLimitResetStatusCodeCollection.Remove(HttpStatusCode) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitResetStatusCodeCollection.cs#L143" target="_blank">RateLimitResetStatusCodeCollection.cs</a>

Removes a status code, which can also be one that a new collection starts with (e.g., 502).

```csharp
public bool Remove(HttpStatusCode statusCode);
```

### Parameters
#### `statusCode` [HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)
The status code.

### Returns
#### [Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)
`true` if the status code was removed; `false` if the collection does not have it.

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the collection are read-only.

## Remarks
Only the resets depend on the collection: `Retry-After` is still read on the status code.

## Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.RateLimitResetStatusCodes.Remove(HttpStatusCode.BadGateway);
```

## See Also
* [RateLimitResetStatusCodeCollection](RateLimitResetStatusCodeCollection.md)
* [Clear()](RateLimitResetStatusCodeCollection_Clear.md)
* [The defaults of every client](../../../guides/options-and-dependency-injection.md#the-defaults-of-every-client)
