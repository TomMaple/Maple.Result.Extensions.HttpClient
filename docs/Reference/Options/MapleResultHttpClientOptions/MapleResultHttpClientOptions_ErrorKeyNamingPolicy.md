# MapleResultHttpClientOptions.ErrorKeyNamingPolicy Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L112" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets or sets the naming policy that changes the names in the keys of the `errors` object of ASP.NET Core (`ValidationProblemDetails`) when they are turned into JSON Pointers, e.g., [JsonNamingPolicy.CamelCase](https://learn.microsoft.com/dotnet/api/system.text.json.jsonnamingpolicy.camelcase).

```csharp
public JsonNamingPolicy? ErrorKeyNamingPolicy { get; set; }
```

### Property Value
[JsonNamingPolicy](https://learn.microsoft.com/dotnet/api/system.text.json.jsonnamingpolicy)

The policy, or `null` (the default) to keep the case of the keys.

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The value is set on a read-only instance.

## Remarks
ASP.NET Core writes the errors of a model as an object whose keys are the names of the .NET properties (e.g., `Items[0].Name`), not the names of the JSON input. Each key becomes a pointer segment by segment (`/Items/0/Name`); the policy is applied to each name, never to an index, so camel case gives `/items/0/name`. The keys of the binding errors of *System.Text.Json* (e.g., `$.items[0].name`) are read the same way.

The pointers of the `errors` array of *RFC 9457* are pointers already: they are never changed. An exception that the policy throws is not caught.

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [The errors of ASP.NET Core](../../../guides/mapping-responses.md#the-errors-of-aspnet-core)
