# MapleResultHttpClientOptions.TimeProvider Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/MapleResultHttpClientOptions.cs#L448" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets or sets the clock that gives the time when a response was received, from which a delay of its retry hint (e.g., of its `Retry-After` header) counts.

```csharp
public TimeProvider? TimeProvider { get; set; }
```

### Property Value
[TimeProvider](https://learn.microsoft.com/dotnet/api/system.timeprovider)

The clock, or `null` (the default) for the `TimeProvider` of the service provider of a client with `AddMapleResult`, or else [TimeProvider.System](https://learn.microsoft.com/dotnet/api/system.timeprovider.system).

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The value is set on a read-only instance.

## Remarks
On the status codes of [RetryAfterStatusCodes](MapleResultHttpClientOptions_RetryAfterStatusCodes.md) (408, 413, 429, 502, 503 and 504 by default), the first of the headers `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After` that can be parsed becomes the retry hint of the error, in the format of *Maple.Result.Extensions.Resilience.Abstractions* ([TryGetRetryAfter](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/ErrorResilienceExtensions/ErrorResilienceExtensions_TryGetRetryAfter.md)). A delay (e.g., `Retry-After: 120` or `retry-after-ms: 1500`) counts from the moment the response was received (*RFC 9110*, section 10.2.3), so the hint stores that moment plus the delay too. A date (e.g., `Retry-After: Wed, 21 Oct 2026 07:28:00 GMT`) minus the `Date` header of the response counts from the same moment, so that a difference of the clock of the server and this clock does not change the wait; without a `Date`, or with an `Age` (a response from a cache), the date is stored as it is and needs no clock.

The handler of `AddMapleResult` (see [MapleResultHttpClientBuilderExtensions](../MapleResultHttpClientBuilderExtensions/MapleResultHttpClientBuilderExtensions.md)) reads the clock when the response arrives. Without it, the method that maps the response reads the clock once, before the content is read, so the time of reading the body is not added to the wait.

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [Retry hint](../../guides/retry-hint.md#when-the-delay-starts)
