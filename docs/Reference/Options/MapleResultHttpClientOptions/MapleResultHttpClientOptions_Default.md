# MapleResultHttpClientOptions.Default Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L92" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets the read-only instance with the default settings, used by a call that has no options of its own.

```csharp
public static MapleResultHttpClientOptions Default { get; }
```

### Property Value
[MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)

The instance; its setters throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception).

## Remarks
A method that maps a response uses it when it has no `options` argument and the request of the response has no options under [RequestOptionsKey](MapleResultHttpClientOptions_RequestOptionsKey.md). Its [JsonSerializerOptions](MapleResultHttpClientOptions_JsonSerializerOptions.md) are [JsonSerializerOptions.Web](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions.web), which a trimmed or Native AOT application cannot use for its own types: set options with a source-generated resolver there.

To change a setting, create a new instance.

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [MakeReadOnly()](MapleResultHttpClientOptions_MakeReadOnly.md)
