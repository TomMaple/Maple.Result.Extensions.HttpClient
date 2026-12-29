# BodyExtensionRegistry.Remove(String) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/BodyExtensionRegistry.cs#L168" target="_blank">BodyExtensionRegistry.cs</a>

Removes the item of a member, which is then read as any other member.

```csharp
public bool Remove(string memberName);
```

### Parameters
#### `memberName` [String](https://learn.microsoft.com/dotnet/api/system.string)
The name of the member, e.g., `plan`; it ignores the case. A public item that was added without a name has the one of its `MemberName`.

### Returns
#### [Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)
`true` if the item was removed; `false` if the member was not read as one.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
`memberName` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the registry are read-only.

## Remarks
Without the item, the member is dropped unless [MetadataFromBody](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MetadataFromBody.md) accepts it.

## Examples
A client that does not read an item of the defaults:

```csharp
services
    .AddHttpClient("orders")
    .AddMapleResult(options =>
    {
        options.ExtensionsFromBody.Remove("plan");
    });
```

## See Also
* [BodyExtensionRegistry](BodyExtensionRegistry.md)
* [Clear()](BodyExtensionRegistry_Clear.md)
* [The defaults of every client](../../../guides/options-and-dependency-injection.md#the-defaults-of-every-client)
