# RateLimitResetCollection Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitResetCollection.cs" target="_blank">RateLimitResetCollection.cs</a>

The reset headers of the rate limits of an API that are read as the retry hint of an error, each with its format and the header that says whether the limit is used up.

```csharp
public sealed class RateLimitResetCollection : IReadOnlyCollection<RateLimitReset>
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → RateLimitResetCollection

Implements [IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable-1)&lt;[RateLimitReset](../RateLimitReset/RateLimitReset.md)&gt;, [IReadOnlyCollection](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlycollection-1)&lt;[RateLimitReset](../RateLimitReset/RateLimitReset.md)&gt;, [IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.ienumerable)

## Remarks
It is the [RateLimitResets](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RateLimitResets.md) of the options and is empty by default: the same name (e.g., `X-RateLimit-Reset`) is a Unix time in one API, seconds from now or a date in another, so a reset is never read by guessing.

A reset is read on the status codes of [RateLimitResetStatusCodes](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RateLimitResetStatusCodes.md), only when no other header gave a hint (`retry-after-ms`, `x-ms-retry-after-ms`, `Retry-After`). It counts when its remaining header has one value that is `0`, or when the entry names none; on any other response the reset says when the window of the limit ends, not how long to wait. The first entry that counts and whose value can be read is the hint, in the order of [Add(String, RateLimitResetFormat, String)](RateLimitResetCollection_Add.md). A header is read from the headers of the response, not those of its content, and a header with two values gives nothing.

The collection becomes read-only together with its options; after that, the methods that change it throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception).

## Properties
| Name | Description |
| ---- | ----------- |
| [Count](RateLimitResetCollection_Count.md) | Gets the number of entries. |

## Methods
| Name | Description |
| ---- | ----------- |
| [Add(String, RateLimitResetFormat, String)](RateLimitResetCollection_Add.md) | Adds a reset header, read after the entries that were added before it. |
| [Clear()](RateLimitResetCollection_Clear.md) | Removes every entry, so that no reset is read. |
| [GetEnumerator()](RateLimitResetCollection_GetEnumerator.md) | Returns an enumerator of the entries, in the order in which they were added. |
| [Remove(String)](RateLimitResetCollection_Remove.md) | Removes the entry of a reset header. |

## Examples
```csharp
// GitHub answers its primary rate limit with a 403 or a 429, with x-ratelimit-remaining: 0.
private static readonly MapleResultHttpClientOptions Options = new()
{
    RateLimitResets = { { "x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining" } },
    RateLimitResetStatusCodes = { HttpStatusCode.Forbidden }
};
```

```csharp
services.AddHttpClient<AnthropicClient>(client => client.BaseAddress = new Uri("https://api.anthropic.com"))
    .AddMapleResult(options =>
    {
        options.RateLimitResets.Add("anthropic-ratelimit-requests-reset", RateLimitResetFormat.Date, "anthropic-ratelimit-requests-remaining");
        options.RateLimitResets.Add("anthropic-ratelimit-tokens-reset", RateLimitResetFormat.Date, "anthropic-ratelimit-tokens-remaining");
    });
```

## See Also
* [MapleResultHttpClientOptions.RateLimitResets](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RateLimitResets.md)
* [RateLimitResetFormat](../RateLimitResetFormat.md)
* [Rate limits](../../../guides/retry-hint.md#rate-limits)
