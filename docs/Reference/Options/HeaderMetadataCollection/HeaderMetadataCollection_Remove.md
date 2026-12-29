# HeaderMetadataCollection.Remove(String) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/HeaderMetadataCollection.cs#L155" target="_blank">HeaderMetadataCollection.cs</a>

Removes the entry with the key, e.g., to add it again with other headers; it is the last entry then.

```csharp
public bool Remove(string key);
```

### Parameters
#### `key` [String](https://learn.microsoft.com/dotnet/api/system.string)
The key of the metadata, e.g., `requestId`; it ignores the case.

### Returns
#### [Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)
`true` if the entry was removed; `false` if no entry has the key.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
`key` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the collection are read-only.

## Examples
A client whose service sends the identifier of the request in another header than the one of the defaults:

```csharp
services
    .AddHttpClient("orders")
    .AddMapleResult(options =>
    {
        options.MetadataFromHeaders.Remove("requestId");
        options.MetadataFromHeaders.Add("requestId", "x-ms-request-id");
    });
```

## See Also
* [HeaderMetadataCollection](HeaderMetadataCollection.md)
* [Clear()](HeaderMetadataCollection_Clear.md)
* [The defaults of every client](../../../guides/options-and-dependency-injection.md#the-defaults-of-every-client)
