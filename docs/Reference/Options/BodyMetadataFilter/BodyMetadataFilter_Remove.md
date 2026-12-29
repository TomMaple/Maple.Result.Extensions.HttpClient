# BodyMetadataFilter.Remove(String) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/BodyMetadataFilter.cs#L177" target="_blank">BodyMetadataFilter.cs</a>

Removes the name of a member, whether it was added with a type, without one, or both.

```csharp
public bool Remove(string memberName);
```

### Parameters
#### `memberName` [String](https://learn.microsoft.com/dotnet/api/system.string)
The name of the member, e.g., `orderId`; it ignores the case.

### Returns
#### [Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)
`true` if the name was removed; `false` if it was not added.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
`memberName` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the filter are read-only.

## Remarks
A function has no name, so only [Clear()](BodyMetadataFilter_Clear.md) removes it: a member that a function accepts is still kept.

## Examples
A client that does not keep a member of the defaults:

```csharp
services
    .AddHttpClient("orders")
    .AddMapleResult(options =>
    {
        options.MetadataFromBody.Remove("orderId");
    });
```

## See Also
* [BodyMetadataFilter](BodyMetadataFilter.md)
* [Clear()](BodyMetadataFilter_Clear.md)
* [The defaults of every client](../../../guides/options-and-dependency-injection.md#the-defaults-of-every-client)
