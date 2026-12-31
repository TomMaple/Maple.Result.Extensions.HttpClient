# MapleResultHttpClientOptions.JsonSerializerOptions Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L188" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets or sets the options that read the content of a response as *JSON*: the value of a successful result and the body of an error as a type of the caller.

```csharp
public JsonSerializerOptions JsonSerializerOptions { get; set; }
```

### Property Value
[JsonSerializerOptions](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions)

The options; the default is [JsonSerializerOptions.Web](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions.web).

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The value is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The value is set on a read-only instance.

## Remarks
The types are read through [JsonSerializerOptions.GetTypeInfo(Type)](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions.gettypeinfo). Where reflection-based serialization is enabled (the default, except in a trimmed or Native AOT application), any type can be read, and options without a [TypeInfoResolver](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions.typeinforesolver) get the reflection-based one, as the [JsonSerializer](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializer) does.

A trimmed or Native AOT application sets options with a source-generated resolver (a [JsonSerializerContext](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonserializercontext)) that has the types it reads. A type without metadata is reported with a [NotSupportedException](https://learn.microsoft.com/dotnet/api/system.notsupportedexception).

The options become read-only together with this instance.

## Examples
```csharp
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(ApiError))]
internal sealed partial class AppJsonContext : JsonSerializerContext;

services.AddHttpClient<OrdersClient>()
    .AddMapleResult(options => options.JsonSerializerOptions = AppJsonContext.Default.Options);
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [Native AOT](../../../../README.md#native-aot)
