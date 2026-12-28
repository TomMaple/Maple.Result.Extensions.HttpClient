# RetryAfterStatusCodeCollection Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RetryAfterStatusCodeCollection.cs" target="_blank">RetryAfterStatusCodeCollection.cs</a>

The status codes of an error response whose retry hint is read: its headers `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After`, the resets of [RateLimitResets](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RateLimitResets.md), and the members `retryAfter` and `retryable` of its body.

```csharp
public sealed class RetryAfterStatusCodeCollection : IReadOnlyCollection<HttpStatusCode>
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → RetryAfterStatusCodeCollection

Implements [IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable-1)&lt;[HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)&gt;, [IReadOnlyCollection](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlycollection-1)&lt;[HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)&gt;, [IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.ienumerable)

## Remarks
It is the [RetryAfterStatusCodes](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RetryAfterStatusCodes.md) of the options. It starts with 408, 413, 429, 500, 502, 503 and 504: 413 (*RFC 9110*, section 15.5.14), 429 (*RFC 6585*, section 4) and 503 (*RFC 9110*, section 15.6.4), where `Retry-After` times a retry; 408, 502 and 504, whose errors are retryable by their category anyway (the hint adds only when); and 500, which is not retryable by its category (`Critical`), so that a server that sends a hint with it says that a retry can help.

A hint makes any error retryable ([IsRetryable](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/ErrorResilienceExtensions/ErrorResilienceExtensions_IsRetryable.md) of *Maple.Result.Extensions.Resilience.Abstractions*), so a code is added only for a server that sends a hint on it on purpose, e.g., 409 for a resource that is locked for a while. On any other code the headers are not read and the two members are dropped, also when [MetadataFromBody](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MetadataFromBody.md) accepts every member. GitHub answers its primary rate limit with a 403 too, so its recipe adds 403.

A code cannot be removed; [ConfigureError](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md) can remove the hint of an error with `builder.Remove<RetryAfter>()`. An instance is created by its options, and it becomes read-only together with them; after that, [Add(HttpStatusCode)](RetryAfterStatusCodeCollection_Add.md) throws an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception). Enumerating the collection gives the codes in ascending order.

## Properties
| Name | Description |
| ---- | ----------- |
| [Count](RetryAfterStatusCodeCollection_Count.md) | Gets the number of status codes. |

## Methods
| Name | Description |
| ---- | ----------- |
| [Add(HttpStatusCode)](RetryAfterStatusCodeCollection_Add.md) | Adds a status code; a code that is in the collection already is kept once. |
| [Contains(HttpStatusCode)](RetryAfterStatusCodeCollection_Contains.md) | Returns whether the collection has the status code. |
| [GetEnumerator()](RetryAfterStatusCodeCollection_GetEnumerator.md) | Returns an enumerator of the status codes, in ascending order. |

## Examples
```csharp
// A collection initializer adds the codes to the seven of the default.
private static readonly MapleResultHttpClientOptions Options = new()
{
    RetryAfterStatusCodes = { HttpStatusCode.Conflict }
};
```

```csharp
services.AddHttpClient<GitHubClient>(client => client.BaseAddress = new Uri("https://api.github.com"))
    .AddMapleResult(options => options.RetryAfterStatusCodes.Add(HttpStatusCode.Forbidden));
```

## See Also
* [MapleResultHttpClientOptions.RetryAfterStatusCodes](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RetryAfterStatusCodes.md)
* [Retry hint](../../../guides/retry-hint.md#more-status-codes)
