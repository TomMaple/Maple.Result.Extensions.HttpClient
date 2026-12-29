# RateLimitResetStatusCodeCollection.Clear() Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitResetStatusCodeCollection.cs#L105" target="_blank">RateLimitResetStatusCodeCollection.cs</a>

Removes every status code, also those that a new collection starts with, so that no reset is read.

```csharp
public void Clear();
```

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the collection are read-only.

## Remarks
`Retry-After` and the hint of the body do not depend on the collection: they are still read.

## See Also
* [RateLimitResetStatusCodeCollection](RateLimitResetStatusCodeCollection.md)
* [Remove(HttpStatusCode)](RateLimitResetStatusCodeCollection_Remove.md)
* [The defaults of every client](../../../guides/options-and-dependency-injection.md#the-defaults-of-every-client)
