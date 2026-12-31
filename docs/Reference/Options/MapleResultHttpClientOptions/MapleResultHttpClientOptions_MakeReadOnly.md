# MapleResultHttpClientOptions.MakeReadOnly() Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L621" target="_blank">MapleResultHttpClientOptions.cs</a>

Makes the instance read-only, so that it can be shared safely; calling it again does nothing.

```csharp
public void MakeReadOnly();
```

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The [JsonSerializerOptions](MapleResultHttpClientOptions_JsonSerializerOptions.md) have no [TypeInfoResolver](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions.typeinforesolver) and reflection-based serialization is disabled (e.g., in a Native AOT application).

## Remarks
The [ExtensionsFromBody](MapleResultHttpClientOptions_ExtensionsFromBody.md), the [JsonSerializerOptions](MapleResultHttpClientOptions_JsonSerializerOptions.md), the [MetadataFromBody](MapleResultHttpClientOptions_MetadataFromBody.md), the [MetadataFromHeaders](MapleResultHttpClientOptions_MetadataFromHeaders.md), the [RateLimitResets](MapleResultHttpClientOptions_RateLimitResets.md) and the [RateLimitResetStatusCodes](MapleResultHttpClientOptions_RateLimitResetStatusCodes.md) become read-only too. A method that maps a response calls this for the options that it uses, and `AddMapleResult` for the options of a client. Call it to fail at startup rather than at the first response, or to share an instance that nothing changes any more.

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [Read-only once used](../../../guides/options-and-dependency-injection.md#read-only-once-used)
