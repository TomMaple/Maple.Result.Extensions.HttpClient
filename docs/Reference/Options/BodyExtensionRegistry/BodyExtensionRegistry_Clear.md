# BodyExtensionRegistry.Clear() Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/BodyExtensionRegistry.cs#L151" target="_blank">BodyExtensionRegistry.cs</a>

Removes every item, so that no member is read as one.

```csharp
public void Clear();
```

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the registry are read-only.

## See Also
* [BodyExtensionRegistry](BodyExtensionRegistry.md)
* [Remove(String)](BodyExtensionRegistry_Remove.md)
* [The defaults of every client](../../../guides/options-and-dependency-injection.md#the-defaults-of-every-client)
