# RateLimitResetStatusCodeCollection Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitResetStatusCodeCollection.cs" target="_blank">RateLimitResetStatusCodeCollection.cs</a>

The status codes of an error response on which the resets of [RateLimitResets](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RateLimitResets.md) are read as its retry hint.

```csharp
public sealed class RateLimitResetStatusCodeCollection : IReadOnlyCollection<HttpStatusCode>
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → RateLimitResetStatusCodeCollection

Implements [IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable-1)&lt;[HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)&gt;, [IReadOnlyCollection](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlycollection-1)&lt;[HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)&gt;, [IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.ienumerable)

## Remarks
It is the [RateLimitResetStatusCodes](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RateLimitResetStatusCodes.md) of the options. It starts with 408, 413, 429, 502, 503 and 504. It is only for the resets: the headers `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After` are read on every 4xx and 5xx.

APIs send the headers of their rate limits on every response, so a reset says when to retry only where the status code can mean that a limit is used up: when the last allowed request gets a 404, nothing remains of the limit, but the 404 is no reason to repeat the request. A hint makes any error retryable ([IsRetryable](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/ErrorResilienceExtensions/ErrorResilienceExtensions_IsRetryable.md) of *Maple.Result.Extensions.Resilience.Abstractions*), so a code is added only for an API that answers a used up limit with it, e.g., 403 for GitHub.

An instance is created by its options, and it becomes read-only together with them; after that, the methods that change it throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception). Enumerating the collection gives the codes in ascending order.

## Properties
| Name | Description |
| ---- | ----------- |
| [Count](RateLimitResetStatusCodeCollection_Count.md) | Gets the number of status codes. |

## Methods
| Name | Description |
| ---- | ----------- |
| [Add(HttpStatusCode)](RateLimitResetStatusCodeCollection_Add.md) | Adds a status code; a code that is in the collection already is kept once. |
| [Clear()](RateLimitResetStatusCodeCollection_Clear.md) | Removes every status code, also those that a new collection starts with, so that no reset is read. |
| [Contains(HttpStatusCode)](RateLimitResetStatusCodeCollection_Contains.md) | Returns whether the collection has the status code. |
| [GetEnumerator()](RateLimitResetStatusCodeCollection_GetEnumerator.md) | Returns an enumerator of the status codes, in ascending order. |
| [Remove(HttpStatusCode)](RateLimitResetStatusCodeCollection_Remove.md) | Removes a status code, which can also be one that a new collection starts with. |

## Examples
```csharp
// A collection initializer adds the codes to the six of the default.
private static readonly MapleResultHttpClientOptions Options = new()
{
    RateLimitResets = { { "x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining" } },
    RateLimitResetStatusCodes = { HttpStatusCode.Forbidden }
};
```

```csharp
services.AddHttpClient<GitHubClient>(client => client.BaseAddress = new Uri("https://api.github.com"))
    .AddMapleResult(options =>
    {
        options.RateLimitResets.Add("x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining");
        options.RateLimitResetStatusCodes.Add(HttpStatusCode.Forbidden);
    });
```

## See Also
* [MapleResultHttpClientOptions.RateLimitResetStatusCodes](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RateLimitResetStatusCodes.md)
* [Rate limits](../../../guides/retry-hint.md#the-status-codes-of-a-reset)
