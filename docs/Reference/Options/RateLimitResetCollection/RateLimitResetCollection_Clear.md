# RateLimitResetCollection.Clear() Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitResetCollection.cs#L117" target="_blank">RateLimitResetCollection.cs</a>

Removes every entry, so that no reset is read.

```csharp
public void Clear();
```

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the collection are read-only.

## Remarks
`Retry-After` and the hint of the body are still read.

## See Also
* [RateLimitResetCollection](RateLimitResetCollection.md)
* [Remove(String)](RateLimitResetCollection_Remove.md)
* [The defaults of every client](../../../guides/options-and-dependency-injection.md#the-defaults-of-every-client)
