# Response Headers

Which headers of a response the package reads on its own, without any configuration: the headers that it stores in the metadata of the error, with the metadata key and when it is added, and the headers that it only uses to read the content. Any other header is stored only when the options name it; see [Headers of the response](mapping-responses.md#headers-of-the-response).

## Contents
* [Stored in the metadata](#stored-in-the-metadata)
* [Read, but not stored](#read-but-not-stored)
* [Not read](#not-read)

## Stored in the metadata
These entries are added by default. A header that a later version reads on its own is added to this table.

| Metadata key | Header | When it is added | Notes |
| --- | --- | --- | --- |
| `retryAfterSeconds` | `retry-after-ms`, `x-ms-retry-after-ms`, `Retry-After`, and the resets of `RateLimitResets` | The status code is one of `RetryAfterStatusCodes` (408, 413, 429, 502, 503 or 504 by default), and the first of the headers that can be parsed is a delay: in milliseconds (e.g., `retry-after-ms: 1500`), in whole seconds (e.g., `Retry-After: 120`), or a reset in seconds or as a duration of Go. | The delay in seconds, with its fraction, e.g., `1.5` or `120`. It is always stored together with `retryAfterDate`. Details: [Retry Hint](retry-hint.md#a-delay-in-milliseconds). |
| `retryAfterDate` | `retry-after-ms`, `x-ms-retry-after-ms`, `Retry-After`, and the resets of `RateLimitResets` | The status code is one of `RetryAfterStatusCodes` (408, 413, 429, 502, 503 or 504 by default), and the first of the headers that can be parsed is a delay or an HTTP-date (e.g., `Retry-After: Wed, 21 Oct 2026 07:28:00 GMT`), or a reset as a Unix time or a date. | When the wait ends, e.g., `"2026-10-21T07:28:00+00:00"`. For a delay, it is the moment the response was received plus the delay. For a date, it is the moment the response was received plus the date minus `Date`, when the response has a `Date` and no `Age`. Details: [Retry Hint](retry-hint.md#when-the-delay-starts). |

What holds for every row:

* **On every error of the response,** also on the error `HttpClientErrors.UnreadableContent`, when the body cannot be read: the headers have arrived.
* **After the body, before `ConfigureError`.** An entry is added after the body was mapped (by the problem details reader or by a `mapError` function), so it replaces an entry of the body with the same key, in any case. `MapleResultHttpClientOptions.ConfigureError` runs afterwards and can still change it.
* **A header that is missing or cannot be parsed adds nothing,** and an entry of the body stays as the body sent it. Of the three headers of the retry hint, the first that can be parsed counts; after them, the first reset of `RateLimitResets` that counts and can be parsed.
* **On any other status code, the header is not read.** A retry hint makes an error retryable, so it is read only where waiting and repeating the request is what the header means; see [Why not on every status code?](retry-hint.md#why-not-on-every-status-code)
* **In a browser** (Blazor WebAssembly), a header of a response of another origin is there only when the server names it in `Access-Control-Expose-Headers`; see [In a browser](retry-hint.md#in-a-browser).

The two keys of these headers are the retry hint of the error, in the metadata format of `Maple.Result.Extensions.Resilience.Abstractions`. Read it with `error.TryGetRetryAfter(out var retryAfter)`, not key by key; [Retry Hint](retry-hint.md) describes it.

The metadata `httpStatusCode` is on every error too, but it is the status code of the response, not a header; see [What every error gets](mapping-responses.md#what-every-error-gets).

## Read, but not stored
These headers decide how the content is read, or when a retry hint ends. They add nothing to the metadata.

| Header | What it decides |
| --- | --- |
| `Content-Type`, the media type | Whether the body of an error is read as problem details: `application/json` or a type with the `+json` suffix (e.g., `application/problem+json`); see [Problem details](mapping-responses.md#problem-details). The value of a success is read as *JSON* whatever the media type; see [A successful response](mapping-responses.md#a-successful-response). |
| `Content-Type`, the `charset` parameter | The character set that the content is read in; *UTF-8* when there is none, or one that the runtime does not know. See [The response and its content](mapping-responses.md#the-response-and-its-content). |
| `Content-Length` | A length of zero on a successful response of `ToResultFromJsonAsync<T>()`: there is no value, and the result is the error `InvalidSuccessContent` without reading the content. |
| `Date`, `Age` | Where the date of a `Retry-After`, or a reset that is a Unix time or a date, is on the clock of this machine: the date minus `Date` counts from when the response was received. With an `Age` (a response from a cache), or without a `Date` that can be parsed, the date is stored as it is. See [A date and the clock of the server](retry-hint.md#a-date-and-the-clock-of-the-server). |
| The remaining headers of `RateLimitResets` (e.g., `x-ratelimit-remaining`) | Whether a reset of a rate limit counts: only when its remaining header is `0`. See [Rate limits](retry-hint.md#rate-limits). |

## Not read
* **Any other header of the response,** unless an entry of `MapleResultHttpClientOptions.MetadataFromHeaders` names it (e.g., a request identifier in `X-Request-ID`), or the application reads it in `ConfigureError`, with `context.Response.Headers`.
* **The rate-limit headers** (`X-RateLimit-Limit`, `X-RateLimit-Remaining`, `X-RateLimit-Reset` and their kin), unless `RateLimitResets` names them: the reset means different things in different APIs, so it is read as a retry hint only with the format that the options give. `MetadataFromHeaders` stores the limit and what is left of it as text; see [Rate limits](retry-hint.md#rate-limits).
* **`x-should-retry` and `Stripe-Should-Retry`,** with which a server says whether to retry; `ConfigureError` reads them, see [The server says whether to retry](retry-hint.md#the-server-says-whether-to-retry).
* **The trailers of the response.**
* **The headers of the request.** Nothing about the request is stored, and the package adds no header to a request; see [Forwarding headers](options-and-dependency-injection.md#forwarding-headers).
