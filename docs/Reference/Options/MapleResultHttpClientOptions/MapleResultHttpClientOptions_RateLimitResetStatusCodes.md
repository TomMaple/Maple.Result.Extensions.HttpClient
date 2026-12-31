# MapleResultHttpClientOptions.RateLimitResetStatusCodes Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L478" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets the status codes of an error response on which the resets of [RateLimitResets](MapleResultHttpClientOptions_RateLimitResets.md) are read as its retry hint.

```csharp
public RateLimitResetStatusCodeCollection RateLimitResetStatusCodes { get; }
```

### Property Value
[RateLimitResetStatusCodeCollection](../RateLimitResetStatusCodeCollection/RateLimitResetStatusCodeCollection.md)

The status codes; 408, 413, 429, 502, 503 and 504 by default.

## Remarks
APIs send the headers of their rate limits on every response, so a reset is read only where the status code can mean that a limit is used up. Add a code for an API that answers a used up limit with it, e.g., 403 for GitHub; [RateLimitResetStatusCodeCollection](../RateLimitResetStatusCodeCollection/RateLimitResetStatusCodeCollection.md#remarks) has the rules. The headers `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After` do not depend on it: they are read on every 4xx and 5xx.

The collection becomes read-only together with this instance: [Add(HttpStatusCode)](../RateLimitResetStatusCodeCollection/RateLimitResetStatusCodeCollection_Add.md), [Clear()](../RateLimitResetStatusCodeCollection/RateLimitResetStatusCodeCollection_Clear.md) and [Remove(HttpStatusCode)](../RateLimitResetStatusCodeCollection/RateLimitResetStatusCodeCollection_Remove.md) then throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception). The collection of [Default](MapleResultHttpClientOptions_Default.md) cannot be changed.

## Examples
```csharp
private static readonly MapleResultHttpClientOptions Options = new()
{
    RateLimitResets = { { "x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining" } },
    RateLimitResetStatusCodes = { HttpStatusCode.Forbidden }
};
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [RateLimitResetStatusCodeCollection](../RateLimitResetStatusCodeCollection/RateLimitResetStatusCodeCollection.md)
* [Rate limits](../../../guides/retry-hint.md#the-status-codes-of-a-reset)
