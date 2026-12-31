# MapleResultHttpClientOptions.RateLimitResets Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L502" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets the reset headers of the rate limits of an API that are read as the retry hint of an error, e.g., the `x-ratelimit-reset` of GitHub, each with its format and the header that says whether the limit is used up.

```csharp
public RateLimitResetCollection RateLimitResets { get; }
```

### Property Value
[RateLimitResetCollection](../RateLimitResetCollection/RateLimitResetCollection.md)

The entries, in the order in which they are read. Empty by default.

## Remarks
A reset is read on the status codes of [RateLimitResetStatusCodes](MapleResultHttpClientOptions_RateLimitResetStatusCodes.md), only when `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After` gave no hint, and only when its remaining header is `0`, so that an error is retryable only when the limit is used up. The first entry that counts and can be read is the hint; [RateLimitResetCollection](../RateLimitResetCollection/RateLimitResetCollection.md#remarks) has the rules, and [RateLimitResetFormat](../RateLimitResetFormat.md) the formats.

The entries become read-only together with this instance: [Add(String, RateLimitResetFormat, String)](../RateLimitResetCollection/RateLimitResetCollection_Add.md), [Clear()](../RateLimitResetCollection/RateLimitResetCollection_Clear.md) and [Remove(String)](../RateLimitResetCollection/RateLimitResetCollection_Remove.md) then throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception). The collection of [Default](MapleResultHttpClientOptions_Default.md) cannot be changed.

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
* [RateLimitResetCollection](../RateLimitResetCollection/RateLimitResetCollection.md)
* [Rate limits](../../../guides/retry-hint.md#rate-limits)
