# RateLimitReset.RemainingHeaderName Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitReset.cs#L50" target="_blank">RateLimitReset.cs</a>

Gets the name of the header with what is left of the limit, e.g., `x-ratelimit-remaining`, or `null`.

```csharp
public string? RemainingHeaderName { get; }
```

### Property Value
[String](https://learn.microsoft.com/dotnet/api/system.string)

The name: the reset counts only when this header has one value that is `0`. `null`: the reset counts on every response whose status code is one of [RateLimitResetStatusCodes](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RateLimitResetStatusCodes.md).

## See Also
* [RateLimitReset](RateLimitReset.md)
