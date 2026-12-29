# RateLimitResetCollection.GetEnumerator() Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitResetCollection.cs#L128" target="_blank">RateLimitResetCollection.cs</a>

Returns an enumerator of the entries, in the order in which they were added.

```csharp
public IEnumerator<RateLimitReset> GetEnumerator();
```

### Returns
#### [IEnumerator](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerator-1)&lt;[RateLimitReset](../RateLimitReset/RateLimitReset.md)&gt;
The enumerator.

### Implements
[IEnumerable&lt;T&gt;.GetEnumerator()](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable-1.getenumerator)

## Remarks
The collection does not change once its options are read-only; until then, it must not be changed while it is enumerated.

## See Also
* [RateLimitResetCollection](RateLimitResetCollection.md)
