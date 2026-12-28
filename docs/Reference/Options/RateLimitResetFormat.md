# RateLimitResetFormat Enum
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitResetFormat.cs" target="_blank">RateLimitResetFormat.cs</a>

The format of the value of a reset header of a rate limit ([RateLimitResetCollection](RateLimitResetCollection/RateLimitResetCollection.md)): the same header name means different things in different APIs, so the options of a client name it.

```csharp
public enum RateLimitResetFormat
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → [ValueType](https://learn.microsoft.com/dotnet/api/system.valuetype) → [Enum](https://learn.microsoft.com/dotnet/api/system.enum) → RateLimitResetFormat

## Fields
| Name | Value | Description |
| ---- | ----- | ----------- |
| UnixTime | 0 | A Unix time: the seconds since 1970-01-01T00:00:00Z, e.g., `1792567680` or `1792567680.5` (GitHub `x-ratelimit-reset`, GitLab `RateLimit-Reset`, X `x-rate-limit-reset`, Okta `X-Rate-Limit-Reset`, Discord `X-RateLimit-Reset`). It is a time on the clock of the server, corrected with the `Date` header of the response as a date of `Retry-After` is. |
| Seconds | 1 | Seconds from when the response was received, e.g., `120` or `1.5` (Discord `X-RateLimit-Reset-After`, Reddit `X-Ratelimit-Reset`). It is stored as a delay, as `Retry-After: 120` is. |
| Date | 2 | A date: *RFC 3339* with a `Z` or an offset and with seconds, e.g., `2026-10-21T07:28:00Z` (Anthropic `anthropic-ratelimit-requests-reset` and its kin, Jira Cloud `X-RateLimit-Reset`), or an HTTP-date, e.g., `Wed, 21 Oct 2026 07:28:00 GMT` (GitLab `RateLimit-ResetTime`). A date without an offset gives no hint, as its clock is not known. It is corrected with the `Date` header of the response as a date of `Retry-After` is. |
| GoDuration | 3 | A duration from when the response was received, in the format of `time.ParseDuration` of Go, e.g., `1s`, `6m0s` or `1.5h` (OpenAI `x-ratelimit-reset-requests` and `x-ratelimit-reset-tokens`): numbers with a fraction or without, each with a unit (`ns`, `us`, `µs`, `μs`, `ms`, `s`, `m`, `h`), or `0` alone, without a sign. It is stored as a delay. |

## Remarks
A number is digits, with a fraction after a `.` or without; white space at the ends of a value is ignored, and a part of a tick (100 ns) is rounded up, so the hint is never earlier than the server said. A value that cannot be read gives no hint.

## See Also
* [RateLimitResetCollection](RateLimitResetCollection/RateLimitResetCollection.md)
* [Rate limits](../../guides/retry-hint.md#rate-limits)
