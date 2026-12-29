# HeaderMetadataCollection.Clear() Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/HeaderMetadataCollection.cs#L125" target="_blank">HeaderMetadataCollection.cs</a>

Removes every entry, so that no header is stored.

```csharp
public void Clear();
```

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the collection are read-only.

## See Also
* [HeaderMetadataCollection](HeaderMetadataCollection.md)
* [Remove(String)](HeaderMetadataCollection_Remove.md)
* [The defaults of every client](../../../guides/options-and-dependency-injection.md#the-defaults-of-every-client)
