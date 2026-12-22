# MapleResultHttpClientOptions.RetryAfterStatusCodes Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/MapleResultHttpClientOptions.cs#L436" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets the status codes of an error response whose retry hint is read: its headers `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After`, the resets of `RateLimitResets`, and the members `retryable`, `retryAfterSeconds` and `retryAfterDate` of its body.

```csharp
public RetryAfterStatusCodeCollection RetryAfterStatusCodes { get; }
```

### Property Value
[RetryAfterStatusCodeCollection](../RetryAfterStatusCodeCollection/RetryAfterStatusCodeCollection.md)

The status codes; 408, 413, 429, 502, 503 and 504 by default.

## Remarks
A hint makes any error retryable, so it is read by default only where waiting and repeating the request is what the status code means. Add a code for a server that sends a hint on it on purpose; [RetryAfterStatusCodeCollection](../RetryAfterStatusCodeCollection/RetryAfterStatusCodeCollection.md#remarks) has the rules.

The collection becomes read-only together with this instance: [Add(HttpStatusCode)](../RetryAfterStatusCodeCollection/RetryAfterStatusCodeCollection_Add.md) then throws an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception). The collection of [Default](MapleResultHttpClientOptions_Default.md) cannot be changed.

## Examples
```csharp
private static readonly MapleResultHttpClientOptions Options = new()
{
    RetryAfterStatusCodes = { HttpStatusCode.Conflict }
};
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [RetryAfterStatusCodeCollection](../RetryAfterStatusCodeCollection/RetryAfterStatusCodeCollection.md)
* [Retry hint](../../guides/retry-hint.md#more-status-codes)
