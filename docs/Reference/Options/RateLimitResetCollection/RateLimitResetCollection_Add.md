# RateLimitResetCollection.Add(String, RateLimitResetFormat, String) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitResetCollection.cs#L101" target="_blank">RateLimitResetCollection.cs</a>

Adds a reset header, read after the entries that were added before it.

```csharp
public void Add(string headerName, RateLimitResetFormat format, string? remainingHeaderName = null);
```

### Parameters
#### `headerName` [String](https://learn.microsoft.com/dotnet/api/system.string)
The name of the reset header, e.g., `x-ratelimit-reset`; the names ignore the case.

#### `format` [RateLimitResetFormat](../RateLimitResetFormat.md)
The format of its value.

#### `remainingHeaderName` [String](https://learn.microsoft.com/dotnet/api/system.string)
The name of the header with what is left of the limit, e.g., `x-ratelimit-remaining`: the reset counts only when it is `0`. `null` (the default): the reset counts on every response of [RateLimitResetStatusCodes](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RateLimitResetStatusCodes.md). Several entries can name the same remaining header.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
`headerName` is `null`.

#### [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)
`headerName` or `remainingHeaderName` is not a field name (a token of *RFC 9110*, section 5.1) or is, in any case, `Authorization`, `Proxy-Authorization`, `Cookie`, `Set-Cookie`, `Authentication-Info` or `Proxy-Authentication-Info`.

-or-

`headerName` is, in any case, `Retry-After`, `retry-after-ms` or `x-ms-retry-after-ms`, which are read already, or the header of another entry.

#### [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)
`format` is not a defined value.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the collection are read-only.

## Remarks
A mistake in the configuration is reported here, when the application starts, and not when a response is mapped. A remaining header that is missing from a response, has two values or is not a whole number does not count: the reset is then not read.

## Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.RateLimitResets.Add("x-ratelimit-reset-requests", RateLimitResetFormat.GoDuration, "x-ratelimit-remaining-requests");
```

## See Also
* [RateLimitResetCollection](RateLimitResetCollection.md)
* [Rate limits](../../../guides/retry-hint.md#rate-limits)
