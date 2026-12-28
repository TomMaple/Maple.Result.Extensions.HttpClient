# MapleResultHttpClientBuilderExtensions Class
## Definition
Namespace: [Microsoft.Extensions.DependencyInjection](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/MapleResultHttpClientBuilderExtensions.cs" target="_blank">MapleResultHttpClientBuilderExtensions.cs</a>

Extension methods that give a client of [IHttpClientFactory](https://learn.microsoft.com/dotnet/api/system.net.http.ihttpclientfactory) the [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md) that its responses are mapped with.

```csharp
public static class MapleResultHttpClientBuilderExtensions
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → MapleResultHttpClientBuilderExtensions

## Remarks
The class is in the namespace of the other extension methods of [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder), so that no `using` directive is needed where clients are registered.

A message handler of the client stores the options on each request under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), so a method of [HttpResponseMessageExtensions](../HttpResponseMessageExtensions/HttpResponseMessageExtensions.md) needs no `options` argument for a response of the client. A request that already has options under that key keeps them, so a caller can change the options of one request. An `options` argument of `ToResultAsync` wins over both.

The options of a registration are created once (for each service provider), when the first client is created, and are made read-only. With more than one `AddMapleResult` for a client, the last one wins, also over one in `ConfigureHttpClientDefaults`: its handler replaces the one of an earlier call, so a client has one handler, where the last call adds it. A function that sets the options starts from a copy of the options of the earlier call; the other two overloads replace them as a whole.

The handler also notes when the response arrives, from which a delay of its retry hint (e.g., `Retry-After`) counts (see [TimeProvider](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_TimeProvider.md)). It reads the clock of the options, or else the [TimeProvider](https://learn.microsoft.com/dotnet/api/system.timeprovider) of the service provider, or else [TimeProvider.System](https://learn.microsoft.com/dotnet/api/system.timeprovider.system).

The members are declared in a C# 14 extension block (`extension(IHttpClientBuilder builder)`). They compile to the static extension methods shown on their pages, which every C# version and other .NET languages can call.

## Methods
| Name | Description |
| ---- | ----------- |
| [AddMapleResult(IHttpClientBuilder, Action&lt;MapleResultHttpClientOptions&gt;)](MapleResultHttpClientBuilderExtensions_AddMapleResult.md#addmapleresultihttpclientbuilder-actionmapleresulthttpclientoptions) | Maps the responses of the client with new options that a function sets. |
| [AddMapleResult(IHttpClientBuilder, Func&lt;IServiceProvider, MapleResultHttpClientOptions&gt;)](MapleResultHttpClientBuilderExtensions_AddMapleResult.md#addmapleresultihttpclientbuilder-funciserviceprovider-mapleresulthttpclientoptions) | Maps the responses of the client with the options that a function returns. |
| [AddMapleResult(IHttpClientBuilder)](MapleResultHttpClientBuilderExtensions_AddMapleResult.md#addmapleresultihttpclientbuilder) | Maps the responses of the client with `MapleResultHttpClientOptions.Default`. |

## Examples
```csharp
services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase);
```

## See Also
* [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
* [For a client: AddMapleResult](../../guides/options-and-dependency-injection.md#for-a-client-addmapleresult)
