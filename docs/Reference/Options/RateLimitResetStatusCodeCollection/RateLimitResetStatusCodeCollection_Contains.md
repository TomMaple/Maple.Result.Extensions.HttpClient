# RateLimitResetStatusCodeCollection.Contains(HttpStatusCode) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitResetStatusCodeCollection.cs#L108" target="_blank">RateLimitResetStatusCodeCollection.cs</a>

Returns whether the collection has the status code.

```csharp
public bool Contains(HttpStatusCode statusCode);
```

### Parameters
#### `statusCode` [HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)
The status code.

### Returns
#### [Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)
`true` if the resets are read on the status code.

## See Also
* [RateLimitResetStatusCodeCollection](RateLimitResetStatusCodeCollection.md)
