# BodyMetadataFilter.Clear() Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/BodyMetadataFilter.cs#L158" target="_blank">BodyMetadataFilter.cs</a>

Removes every entry: the names, the types and the functions.

```csharp
public void Clear();
```

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the filter are read-only.

## Remarks
`traceId` is not an entry: it is still kept.

## See Also
* [BodyMetadataFilter](BodyMetadataFilter.md)
* [Remove(String)](BodyMetadataFilter_Remove.md)
* [The defaults of every client](../../../guides/options-and-dependency-injection.md#the-defaults-of-every-client)
