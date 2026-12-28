# Retry Hint

How the headers of a response that say when to retry (`Retry-After`, `retry-after-ms` and `x-ms-retry-after-ms`, and the resets of rate limits that the options name) become the retry hint of the error, so that a retry pipeline, or a service that passes the error on, knows how long to wait. The hint is the [`RetryAfter`](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/RetryAfter/RetryAfter.md) item of `Maple.Result.Extensions.Resilience.Abstractions`, in its [format](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/metadata-format.md); `error.TryGet<RetryAfter>()` and `error.IsRetryable()` read it.

## Contents
* [Which responses](#which-responses)
* [In a browser](#in-a-browser)
* [A delay and a date](#a-delay-and-a-date)
* [A delay in milliseconds](#a-delay-in-milliseconds)
* [When the delay starts](#when-the-delay-starts)
* [A date and the clock of the server](#a-date-and-the-clock-of-the-server)
* [More status codes](#more-status-codes)
* [The header wins over the body](#the-header-wins-over-the-body)
* [Reading the hint](#reading-the-hint)
* [Rate limits](#rate-limits)
* [The server says whether to retry](#the-server-says-whether-to-retry)
* [Why not on every status code?](#why-not-on-every-status-code)

## Which responses
By default, the headers are read on these status codes, for every error of the response, also the error `HttpClientErrors.UnreadableContent` when the body cannot be read (the headers have arrived):

| Status code | Why |
| --- | --- |
| `413` Content Too Large | *RFC 9110*, section 15.5.14: the condition is temporary, and the header says when to retry. |
| `429` Too Many Requests | *RFC 6585*, section 4: how long to wait before making a new request. |
| `503` Service Unavailable | *RFC 9110*, section 15.6.4: how long the service is expected to be unavailable. |
| `500` Internal Server Error | The error (`Critical`) is not retryable by its category, so without the header nothing is repeated. A server that sends the header with a 500 says on purpose that a later request may succeed. *Microsoft.Extensions.Http.Resilience* repeats a 500 and honours the header on it too. |
| `408` Request Timeout, `502` Bad Gateway, `504` Gateway Timeout | Their errors are retryable by their category anyway (`Timeout`, `Unavailable`), so the hint adds only *when*. *Microsoft.Extensions.Http.Resilience* honours the header on these codes too. |

On any other status code, unless the options add it ([below](#more-status-codes)), and when no header can be parsed, they add nothing. The resets of [rate limits](#rate-limits) are read on the same status codes.

The members `retryAfter` and `retryable` of a problem details body are read on the same status codes only, as the items `RetryAfter` and `Retryable`:

```json
{ "status": 503, "retryAfter": { "seconds": 120, "at": "2026-10-21T07:28:00+00:00" } }
```

On any other code they are dropped, also when `MetadataFromBody` accepts every member: a hint in the body makes the error retryable just as the header does, so a 400 with `{"retryable": true}` would otherwise be repeated. A value that cannot be read (e.g., `"retryAfter": 120`) is no hint, but a [member like any other](mapping-responses.md#members-of-the-body): it is dropped unless the options accept it.

For [problem details of a success](mapping-responses.md#problem-details-of-a-success) (`MapSuccessProblemDetailsAsError`), the `status` member of the body takes the place of the status code: a `200` whose body states `"status": 503` gets the hint of its header and of its body, and one without an error code in its `status` gets none. A `Retry-After` on a success itself (e.g., on a `202`) times when to check the status of an operation, not a retry, so it is never read. As the status is in the body, the header is read after the body: without the handler of `AddMapleResult`, which notes when the response arrived, a delay counts from then.

## More status codes
A server that sends a hint on another status code on purpose (e.g., 409 for a resource that is locked for a while) gets it read once the code is added to `MapleResultHttpClientOptions.RetryAfterStatusCodes`, for the header and for the members of the body:

```csharp
var options = new MapleResultHttpClientOptions { RetryAfterStatusCodes = { HttpStatusCode.Conflict } };
```

A code below 400 throws an `ArgumentOutOfRangeException`: a success has no hint, and on a 3xx the header times a redirect. A code cannot be removed, and the collection becomes read-only with its options.

## In a browser
In Blazor WebAssembly, `HttpClient` runs on the Fetch API of the browser. For a response of another origin, the browser shows only the [CORS-safelisted headers](https://fetch.spec.whatwg.org/#cors-safelisted-response-header-name) and those that the server names in `Access-Control-Expose-Headers`. `Retry-After` is not safelisted, and neither are `retry-after-ms`, `x-ms-retry-after-ms` and the headers of [rate limits](#rate-limits): unless the server names them in `Access-Control-Expose-Headers` (e.g., `Access-Control-Expose-Headers: Retry-After, retry-after-ms`), they are not there for the package, and the error gets no hint from them (a hint in the body stays). An ASP.NET Core API names them with `WithExposedHeaders("Retry-After", "retry-after-ms")` in its CORS policy. A reset needs its remaining header exposed too, or it does not count. `Date` is not safelisted either: unless it is named too, a date of `Retry-After` is stored as it is, without the [correction for the clock of the server](#a-date-and-the-clock-of-the-server).

## A delay and a date
`Retry-After` is a delay in whole seconds or an HTTP-date (*RFC 9110*, section 10.2.3):

| Header | The `RetryAfter` item |
| --- | --- |
| `Retry-After: 120`, received at 07:26:00 UTC | `Delay`: 2 minutes, `RetryAt`: 2026-10-21 07:28:00 UTC |
| `Retry-After: Wed, 21 Oct 2026 07:28:00 GMT`, without `Date` | `RetryAt`: 2026-10-21 07:28:00 UTC, no `Delay` |

A date is moved onto the clock of this machine with the `Date` header of the response; see [A date and the clock of the server](#a-date-and-the-clock-of-the-server). A delay is stored with when the wait ends, so a reader that comes later (an orchestrator, a second retry pipeline, a service that passes the error on) waits the time that is really left, not the full delay again.

## A delay in milliseconds
`retry-after-ms` and `x-ms-retry-after-ms` are a delay in milliseconds. They are not a standard: *Azure.Core* reads both, and the SDKs of OpenAI and Anthropic read `retry-after-ms`, all of them before `Retry-After`. Their meaning is one and the same, so the package reads them by default, on the same status codes as `Retry-After`.

The headers are read in the order of *Azure.Core*, and the first that can be parsed is the hint:

1. `retry-after-ms`,
2. `x-ms-retry-after-ms`,
3. `Retry-After`,
4. the resets of `RateLimitResets`, in the order of `Add`, each only when its limit is used up ([Rate limits](#rate-limits)).

A value in milliseconds is digits, with a fraction after a `.` or without (e.g., `1500` or `1500.5`), and white space at its ends. A sign, an exponent, a unit, a list, two lines of the header or a value longer than a `TimeSpan` cannot be parsed: the header is then skipped, and the next one is read.

The hint keeps the fraction of a second, and so does when the wait ends: `1500` is 1.5 seconds, not 2. Only a part of a tick (100 ns) is rounded up, so the hint is never earlier than the server asked.

| Header, received at 07:26:00 UTC | The `RetryAfter` item |
| --- | --- |
| `retry-after-ms: 1500` | `Delay`: 1.5 seconds, `RetryAt`: 2026-10-21 07:26:01.5 UTC |
| `retry-after-ms: 1500` and `Retry-After: 2` | the same: `retry-after-ms` wins |
| `retry-after-ms: soon` and `Retry-After: 2` | `Delay`: 2 seconds, `RetryAt`: 2026-10-21 07:26:02 UTC |

## When the delay starts
A delay counts from the moment the response was received. The clock that gives that moment is `MapleResultHttpClientOptions.TimeProvider`, else the `TimeProvider` of the service provider for a client with `AddMapleResult`, else `TimeProvider.System`; see [The clock](options-and-dependency-injection.md#the-clock).

* With `AddMapleResult`, the handler of the client reads the clock when the response arrives.
* Without it, the method that maps the response reads the clock once, before it reads the content, so the time of reading a large or slow body is not added to the wait.

A date that is corrected with `Date` ([below](#a-date-and-the-clock-of-the-server)) counts from the same moment, so the clock is read for it too. A date without the correction needs no clock. The same holds for a reset of a [rate limit](#rate-limits): seconds and a duration are a delay, a Unix time and a date are a date.

## A date and the clock of the server
A date of `Retry-After` is on the clock of the server, and the readers compare it with the clock of this machine. When the two clocks differ by some minutes, the wait would be that much too long, or over before it starts. The `Date` header of the same response is on the clock of the server too (*RFC 9110*, section 6.6.1), so the date minus `Date` is a wait that needs no shared clock. The package counts it from the moment the response was received ([When the delay starts](#when-the-delay-starts)), and stores the result as a date:

| Headers, received at 07:26:00 UTC by the clock of this machine | `RetryAt` |
| --- | --- |
| `Retry-After: Wed, 21 Oct 2026 08:28:00 GMT` and `Date: Wed, 21 Oct 2026 08:26:00 GMT` (the clock of the server is an hour ahead) | 2026-10-21 07:28:00 UTC |
| `Retry-After: Wed, 21 Oct 2026 07:28:00 GMT` and `Date: Wed, 21 Oct 2026 07:30:00 GMT` | 2026-10-21 07:24:00 UTC: the wait is over |
| `Retry-After: Wed, 21 Oct 2026 08:28:00 GMT`, without `Date` | 2026-10-21 08:28:00 UTC, as it is |

The hint stays a date, as the server sent one: the item has no `Delay`, and its `Kind` is `RetryAfterKind.Date`. When the two clocks agree, the wait gets longer by the time the response took to arrive, and by less than a second as `Date` has whole seconds; it never gets shorter. A date before `Date` is no special case: the stored date is before the moment of receipt, so `GetRemaining` gives zero and the error is retryable by its hint.

The date is stored as the server sent it when:

* the response has no `Date`, one that cannot be parsed, or two of them;
* the response has an `Age` header: it comes from a cache, and its `Date` is when the origin server wrote it, not when it was sent (*RFC 9111*, section 5.1). A cache never stores a `429`, and stores a `503` only when told to, so this is rare;
* the correction is outside the range of `DateTimeOffset` (e.g., a `Date` in the year 9999).

A reset of a [rate limit](#rate-limits) that is a Unix time or a date is corrected in the same way. The correction is always on. `ConfigureError` runs after it, so it can still store the date of `context.Response.Headers.RetryAfter` as it is. The date in a `retryAfter` member of a body is not corrected: the body may come from another server than the one that wrote `Date` (e.g., a service behind a gateway).

## The header wins over the body
The hint of the headers is set after the body was mapped (by the problem details reader or by a `mapError` function). An error has one `RetryAfter` item, so the header replaces a `retryAfter` of the body, whatever the case of its name. A date replaces a delay and the other way round. A `detailTemplated` of the body is not touched.

The answer of the body, `retryable`, is an item of its own, which a header does not replace. A “no” wins over a hint: with `Retry-After: 120` and `"retryable": false`, `IsRetryable()` is `false`.

`MapleResultHttpClientOptions.ConfigureError` runs after the hint, so it can still change it: `builder.Set(new RetryAfter(…))` replaces it, and `builder.Remove<RetryAfter>()` removes it. Without the header, a hint in the body stays as the body sent it, on the status codes of `RetryAfterStatusCodes`.

## Reading the hint
```csharp
using Maple.Results.Extensions.Resilience.Abstractions;

if (error.TryGet<RetryAfter>(out var retryAfter))
{
    var wait = retryAfter.GetRemaining();         // the time that is left now
    var header = retryAfter.GetRemainingSeconds(); // e.g., for a Retry-After header of your own response
}

if (error.IsRetryable())
{
    // a retry pipeline may repeat the operation
}
```

A readable hint makes any error retryable (`IsRetryable`), whatever its category: this is why the hint is read only on the status codes above, unless the options add one. Whether the operation is safe to repeat (e.g., a `POST` that may have been processed) is for the caller to know. See the [guides of the Resilience abstractions](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions#documentation) for the readers, and `Maple.Result.Extensions.AspNetCore` for writing the hint back as a header of a response.

## Rate limits
Many APIs tell their limits in headers such as `X-RateLimit-Limit`, `X-RateLimit-Remaining` and `X-RateLimit-Reset`. They are not a standard, and the reset means different things in different APIs (a Unix time, seconds from now, a date), so the package reads a reset only when the options name it, with its format and the header that says what is left of the limit:

```csharp
var options = new MapleResultHttpClientOptions
{
    RetryAfterStatusCodes = { HttpStatusCode.Forbidden },
    RateLimitResets = { { "x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining" } }
};
```

Most APIs send `Retry-After` too when a limit is exceeded, and it wins: a reset is read only when `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After` gave no hint (or could not be parsed), on the status codes of `RetryAfterStatusCodes`. It counts only when its remaining header has one value that is `0`: on any other response, the reset says when the window of the limit ends, not how long to wait. A remaining header that is missing, has two values or is not a whole number does not count. An entry without a remaining header counts on every response of those status codes. The first entry that counts and can be read is the hint, in the order of `Add`, so the limit that matters most goes first.

| Format | A value | The hint |
| --- | --- | --- |
| `RateLimitResetFormat.UnixTime` | `1792567680`, `1792567680.5`: seconds since 1970-01-01T00:00:00Z | a date, [corrected with `Date`](#a-date-and-the-clock-of-the-server) |
| `RateLimitResetFormat.Seconds` | `120`, `1.5`: seconds from when the response was received | a delay |
| `RateLimitResetFormat.Date` | `2026-10-21T07:28:00Z`, `2026-10-21T09:28:00+02:00` (*RFC 3339*, with a `Z` or an offset, and with seconds) or `Wed, 21 Oct 2026 07:28:00 GMT` (an HTTP-date) | a date, corrected with `Date` |
| `RateLimitResetFormat.GoDuration` | `6m0s`, `1.5h`, `300ms`, `0`: the format of `time.ParseDuration` of Go, without a sign | a delay |

A number is digits, with a fraction after a `.` or without, as for `retry-after-ms`; white space at the ends of a value is ignored, and a part of a tick (100 ns) is rounded up. A value that cannot be read (a sign, an exponent, a date without an offset, a unit that Go does not know, two lines of the header, or a time outside `DateTimeOffset`) gives no hint from that header, and the next entry is read. A reset in the past is stored as it is: the wait is over.

The line to add for some APIs, by their documentation:

| API | `RateLimitResets` | Also |
| --- | --- | --- |
| GitHub | `{ "x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining" }` | `RetryAfterStatusCodes = { HttpStatusCode.Forbidden }`: GitHub answers its primary rate limit with a 403 or a 429. A 403 with requests left gets no hint. |
| Anthropic | `{ "anthropic-ratelimit-requests-reset", RateLimitResetFormat.Date, "anthropic-ratelimit-requests-remaining" }`, and the same for `tokens`, `input-tokens` and `output-tokens` | Not every 429 has `retry-after`. A 429 of a spend cap has no remaining header at `0`, so it gets no hint. |
| OpenAI | `{ "x-ratelimit-reset-requests", RateLimitResetFormat.GoDuration, "x-ratelimit-remaining-requests" }`, and the same for `tokens` | OpenAI sends `Retry-After` on a 429 of a temporary limit. |
| GitLab | `{ "RateLimit-Reset", RateLimitResetFormat.UnixTime, "RateLimit-Remaining" }` | `RateLimit-ResetTime` is the same time as an HTTP-date (`RateLimitResetFormat.Date`). |
| X | `{ "x-rate-limit-reset", RateLimitResetFormat.UnixTime, "x-rate-limit-remaining" }` | |
| Okta | `{ "X-Rate-Limit-Reset", RateLimitResetFormat.UnixTime, "X-Rate-Limit-Remaining" }` | |
| Discord | `{ "X-RateLimit-Reset-After", RateLimitResetFormat.Seconds, "X-RateLimit-Remaining" }` | `X-RateLimit-Reset` is the same time as a Unix time. |
| Reddit | `{ "X-Ratelimit-Reset", RateLimitResetFormat.Seconds, "X-Ratelimit-Remaining" }` | |

An `Add` checks the entry when the application starts: a name that is not a token, a header with credentials, a header that is in the collection already, or one of `Retry-After`, `retry-after-ms` and `x-ms-retry-after-ms` throws an `ArgumentException`, and a format that is not defined an `ArgumentOutOfRangeException`. The collection becomes read-only with its options, and `Copy` copies it.

To keep the limit and what is left of it with the error (e.g., for the logs), name the headers in `MetadataFromHeaders`; they are stored as text, on every error of the response:

```csharp
var options = new MapleResultHttpClientOptions
{
    MetadataFromHeaders =
    {
        { "rateLimitLimit", "X-RateLimit-Limit" },
        { "rateLimitRemaining", "X-RateLimit-Remaining" }
    }
};
```

See [Response Headers](response-headers.md) for the rules of `MetadataFromHeaders`.

## The server says whether to retry
Some APIs say in a header whether the request should be repeated: `x-should-retry` (read by the SDKs of OpenAI and Anthropic) and `Stripe-Should-Retry`, with the value `true` or `false`. The package does not read them by default. `ConfigureError` stores one as the `Retryable` item of the Resilience abstractions, which wins over the category and the hint (`IsRetryable`):

```csharp
using Maple.Results.Extensions.HttpClient.Options;
using Maple.Results.Extensions.Resilience.Abstractions;

var options = new MapleResultHttpClientOptions
{
    ConfigureError = (context, builder) =>
    {
        if (context.Response.Headers.TryGetValues("x-should-retry", out var values)
            && bool.TryParse(values.SingleOrDefault(), out var shouldRetry))
        {
            builder.Set(new Retryable(shouldRetry));
        }
    }
};
```

`false` forbids a retry, also with a hint. `true` makes any error retryable, also a `400`: the SDKs do the same, but it is what the package refuses for the member `retryable` of a body on the status codes that are not in `RetryAfterStatusCodes` ([Which responses](#which-responses)). To follow `true` only on some status codes, check `context.StatusCode` first.

## Why not on every status code?
On the other status codes, waiting and repeating the same request is not what the header means:

* **3xx:** the header times the redirect, not a retry (*RFC 9110*, section 10.2.3).
* **409 Conflict, 412 Precondition Failed:** the same request fails again until the client changes it or re-reads the resource. Some services answer 409 for “another operation is in progress”, but only their own error code says so.
* **417 Expectation Failed, 425 Too Early, 424 Failed Dependency:** the request has to change first, or is retried at once after the TLS handshake, or after a failed dependency was fixed.
* **400, 401, 403, 404, 422:** errors that a wait does not fix.

A service whose 409 does mean “retry later” is named in `RetryAfterStatusCodes` ([More status codes](#more-status-codes)). A hint that depends on more than the status code (e.g., on an error code of the body) is added in `MapleResultHttpClientOptions.ConfigureError`, from `context.Response.Headers.RetryAfter`, with the Resilience abstractions.
