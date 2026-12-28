# HeaderMetadataCollection.GetEnumerator() Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/HeaderMetadataCollection.cs#L126" target="_blank">HeaderMetadataCollection.cs</a>

Returns an enumerator of the entries, in the order in which they were added: the key of the metadata and the names of its headers.

```csharp
public IEnumerator<KeyValuePair<string, IReadOnlyList<string>>> GetEnumerator();
```

### Returns
#### [IEnumerator](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerator-1)&lt;[KeyValuePair](https://learn.microsoft.com/dotnet/api/system.collections.generic.keyvaluepair-2)&lt;[String](https://learn.microsoft.com/dotnet/api/system.string), [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist-1)&lt;[String](https://learn.microsoft.com/dotnet/api/system.string)&gt;&gt;&gt;
The enumerator.

### Implements
[IEnumerable&lt;T&gt;.GetEnumerator()](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable-1.getenumerator)

## Remarks
The names of an entry are read-only. The collection does not change once its options are read-only; until then, it must not be changed while it is enumerated.

## See Also
* [HeaderMetadataCollection](HeaderMetadataCollection.md)
