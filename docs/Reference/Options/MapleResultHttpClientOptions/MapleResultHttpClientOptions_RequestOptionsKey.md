# MapleResultHttpClientOptions.RequestOptionsKey Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L453" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets the key under which an instance is stored in the options of a request ([HttpRequestMessage.Options](https://learn.microsoft.com/dotnet/api/system.net.http.httprequestmessage.options)), for the responses of that request.

```csharp
public static HttpRequestOptionsKey<MapleResultHttpClientOptions> RequestOptionsKey { get; }
```

### Property Value
[HttpRequestOptionsKey](https://learn.microsoft.com/dotnet/api/system.net.http.httprequestoptionskey-1)&lt;[MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)&gt;

The key, named `Maple.Results.Extensions.HttpClient.Options.MapleResultHttpClientOptions`.

## Remarks
A method that maps a response uses its `options` argument; without one, the instance of the request of the response; without that, [Default](MapleResultHttpClientOptions_Default.md). `AddMapleResult` of [MapleResultHttpClientBuilderExtensions](../../MapleResultHttpClientBuilderExtensions/MapleResultHttpClientBuilderExtensions.md) sets it on every request of a client that has none yet.

## Examples
```csharp
using var request = new HttpRequestMessage(HttpMethod.Get, $"orders/{id}");
request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, Options);

using var response = await httpClient.SendAsync(request, cancellationToken);
var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: cancellationToken);
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [For one request](../../../guides/options-and-dependency-injection.md#for-one-request)
