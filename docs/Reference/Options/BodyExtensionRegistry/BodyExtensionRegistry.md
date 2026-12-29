# BodyExtensionRegistry Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/BodyExtensionRegistry.cs" target="_blank">BodyExtensionRegistry.cs</a>

The members of a problem details body that are read as extension items of the error (see [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtension/IErrorExtension.md)).

```csharp
public sealed class BodyExtensionRegistry
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → BodyExtensionRegistry

## Remarks
It is the [ExtensionsFromBody](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ExtensionsFromBody.md) of the options and is empty by default. A member that is read as an item is in no other place of the error: [MetadataFromBody](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MetadataFromBody.md) is not asked about it.

The names ignore the case. A value that cannot be read as the item (e.g., another service sends a text instead of an object) stays among the [raw members](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorExtensionCollection/ErrorExtensionCollection_RawMembers.md) of the error, and nothing throws. The texts of a value are cut to [MaxErrorTextLength](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorTextLength.md) before it is read.

The retry hint (`retryAfter` and `retryable`) is read by the package itself; adding its items changes nothing.

An instance is created by its options, and it becomes read-only together with them; after that, the methods that change it throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception).

## Methods
| Name | Description |
| ---- | ----------- |
| [Add&lt;T&gt;()](BodyExtensionRegistry_Add.md#addt) | Adds a public item, which is read from the member that has its name, with its own method. |
| [Add&lt;T&gt;(String, Func&lt;JsonElement, T&gt;)](BodyExtensionRegistry_Add.md#addtstring-funcjsonelement-t) | Adds an item that a function creates from a member. |
| [Add&lt;T&gt;(String)](BodyExtensionRegistry_Add.md#addtstring) | Adds an item that is deserialized from a member. |
| [Clear()](BodyExtensionRegistry_Clear.md) | Removes every item, so that no member is read as one. |
| [Remove(String)](BodyExtensionRegistry_Remove.md) | Removes the item of a member, which is then read as any other member. |

## Examples
```csharp
services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options => options.ExtensionsFromBody.Add<QuotaDetails>());
```

```csharp
if (error.TryGet<QuotaDetails>(out var quota))
{
    Console.WriteLine($"{quota.Remaining} of {quota.Limit} left");
}
```

## See Also
* [MapleResultHttpClientOptions.ExtensionsFromBody](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ExtensionsFromBody.md)
* [BodyMetadataFilter](../BodyMetadataFilter/BodyMetadataFilter.md)
* [Members as extension items](../../../guides/mapping-responses.md#members-as-extension-items)
