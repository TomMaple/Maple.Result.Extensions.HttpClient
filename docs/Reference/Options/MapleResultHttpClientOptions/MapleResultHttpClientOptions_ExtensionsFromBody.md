# MapleResultHttpClientOptions.ExtensionsFromBody Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L137" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets the members of a problem details body that are read as extension items of its error, e.g., a `QuotaDetails` of the application from the member `quota`.

```csharp
public BodyExtensionRegistry ExtensionsFromBody { get; }
```

### Property Value
[BodyExtensionRegistry](../BodyExtensionRegistry/BodyExtensionRegistry.md)

The types of the items, each with the name of its member. Empty by default.

## Remarks
An item that is read here is typed while the response is mapped, so [ConfigureError](MapleResultHttpClientOptions_ConfigureError.md) and code that enumerates [Error.Extensions](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_Extensions.md) find it. A public item can also be left to [MetadataFromBody](MapleResultHttpClientOptions_MetadataFromBody.md), by its name: the core then reads it when the code asks for it ([Error.TryGet&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGet.md)). [BodyExtensionRegistry](../BodyExtensionRegistry/BodyExtensionRegistry.md#remarks) has the rules.

The registry becomes read-only together with this instance: [Add](../BodyExtensionRegistry/BodyExtensionRegistry_Add.md), [Clear()](../BodyExtensionRegistry/BodyExtensionRegistry_Clear.md) and [Remove(String)](../BodyExtensionRegistry/BodyExtensionRegistry_Remove.md) then throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception). The registry of [Default](MapleResultHttpClientOptions_Default.md) cannot be changed.

## Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.ExtensionsFromBody.Add<QuotaDetails>();

var result = await response.ToResultAsync(options, cancellationToken);
if (result.TryGetError(out var error)
    && error.TryGet<QuotaDetails>(out var quota))
{
    Console.WriteLine($"{quota.Remaining} of {quota.Limit} left");
}
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [BodyExtensionRegistry](../BodyExtensionRegistry/BodyExtensionRegistry.md)
* [Members as extension items](../../../guides/mapping-responses.md#members-as-extension-items)
