# Retry Hint

How the headers of a response that say when to retry (`Retry-After`, `retry-after-ms` and `x-ms-retry-after-ms`, and the resets of rate limits that the options name) become the retry hint of the error, so that a retry pipeline, or a service that passes the error on, knows how long to wait. The hint is the [`RetryAfter`](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/RetryAfter/RetryAfter.md) item of `Maple.Result.Extensions.Resilience.Abstractions`, in its [format](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/metadata-format.md); `error.TryGet<RetryAfter>()` and `error.IsRetryable()` read it.

## Contents
* [Which responses](#which-responses)
* [In a browser](#in-a-browser)
* [A delay and a date](#a-delay-and-a-date)
* [A delay in milliseconds](#a-delay-in-milliseconds)
* [When the delay starts](#when-the-delay-starts)
* [A date and the clock of the server](#a-date-and-the-clock-of-the-server)
* [The header wins over the body](#the-header-wins-over-the-body)
* [A hint in another member of the body](#a-hint-in-another-member-of-the-body)
* [Reading the hint](#reading-the-hint)
* [Rate limits](#rate-limits)
* [The server says whether to retry](#the-server-says-whether-to-retry)
* [Why on every error status code?](#why-on-every-error-status-code)

## Which responses
The error keeps what the server said about a retry, and the code that retries decides what to do with it. The headers are read by the status code of the response, the members of the body always:

| Source | Read on |
| --- | --- |
| `retryAfter` and `retryable` in the body | every status code: they are a part of the problem |
| `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After` | every 4xx and 5xx |
| The resets that `RateLimitResets` names | 408, 413, 429, 502, 503 and 504, and the codes that `RateLimitResetStatusCodes` adds ([The status codes of a reset](#the-status-codes-of-a-reset)) |

On a 3xx, `Retry-After` times the redirect, not a retry (*RFC 9110*, section 10.2.3), so the headers are not read there. [Why on every error status code?](#why-on-every-error-status-code) has the reasons, and how to leave a hint out.

The headers are read for every error of the response, also for the error `HttpClientErrors.UnreadableContent` when the body cannot be read, as the headers have arrived. When no header can be parsed, they add nothing.

The members `retryAfter` and `retryable` of a problem details body become the items `RetryAfter` and `Retryable`:

```json
{ "status": 503, "retryAfter": { "seconds": 120, "at": "2026-10-21T07:28:00+00:00" } }
```

A 422 with `"retryable": true` is therefore retryable (e.g., the service is being deployed), and a 503 with `"retryable": false` is not. A value that cannot be read (e.g., `"retryAfter": 120`) is no hint, but a [member like any other](mapping-responses.md#members-of-the-body): it is dropped unless the options accept it.

For [problem details of a success](mapping-responses.md#problem-details-of-a-success) (`MapSuccessProblemDetailsAsError`), the `status` member of the body takes the place of the status code for the headers: a `200` whose body states `"status": 503` gets the hint of its header, and one without an error code in its `status` gets only the hint of its body. A `Retry-After` on a success itself (e.g., on a `202`) times when to check the status of an operation, not a retry: read as a hint, it could start an operation again that the server has accepted, so it is never read. As the status is in the body, the header is read after the body: without the handler of `AddMapleResult`, which notes when the response arrived, a delay counts from then.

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
`retry-after-ms` and `x-ms-retry-after-ms` are a delay in milliseconds. They are not a standard: *Azure.Core* reads both, and the SDKs of OpenAI and Anthropic read `retry-after-ms`, all of them before `Retry-After`. Their meaning is one and the same, so the package reads them by default, on every 4xx and 5xx, as `Retry-After`.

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

The hint stays a date, as the server sent one: the item has no `Delay`. When the two clocks agree, the wait gets longer by the time the response took to arrive, and by less than a second as `Date` has whole seconds; it never gets shorter. A date before `Date` is no special case: the stored date is before the moment of receipt, so `GetRemaining` gives zero and the error is retryable by its hint.

The date is stored as the server sent it when:

* the response has no `Date`, one that cannot be parsed, or two of them;
* the response has an `Age` header: it comes from a cache, and its `Date` is when the origin server wrote it, not when it was sent (*RFC 9111*, section 5.1). A cache never stores a `429`, and stores a `503` only when told to, so this is rare;
* the correction is outside the range of `DateTimeOffset` (e.g., a `Date` in the year 9999).

A reset of a [rate limit](#rate-limits) that is a Unix time or a date is corrected in the same way. The correction is always on. `ConfigureError` runs after it, so it can still store the date of `context.Response.Headers.RetryAfter` as it is. The date in a `retryAfter` member of a body is not corrected: the body may come from another server than the one that wrote `Date` (e.g., a service behind a gateway). When the body has `seconds` too, `GetRemaining` gives that delay at most, so a clock that is ahead makes the wait no longer; an `at` alone has no such limit ([When the clocks differ](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/guides/retry-hint.md#when-the-clocks-differ)).

## The header wins over the body
The hint of the headers is set after the body was mapped (by the problem details reader or by a `mapError` function). An error has one `RetryAfter` item, so the header replaces a `retryAfter` of the body, whatever the case of its name. A date replaces a delay and the other way round. A `detailTemplated` of the body is not touched.

The answer of the body, `retryable`, is an item of its own, which a header does not replace. A “no” wins over a hint: with `Retry-After: 120` and `"retryable": false`, `IsRetryable()` is `false`.

`MapleResultHttpClientOptions.ConfigureError` runs after the hint, so it can still change it: `builder.Set(new RetryAfter(…))` replaces it, and `builder.Remove<RetryAfter>()` removes it. Without the header, a hint in the body stays as the body sent it.

## A hint in another member of the body
Some APIs send the hint of the body under a name or in a form of their own, e.g., `"retry_after": 1.5` in seconds. The package does not guess the unit from a name: `ExtensionsFromBody` names the member, with a function that creates the item from its value ([Members as extension items](mapping-responses.md#members-as-extension-items)):

```csharp
using Maple.Results.Extensions.HttpClient.Options;
using Maple.Results.Extensions.Resilience.Abstractions;
using System.Text.Json;

public static class ApiOptions
{
    public static MapleResultHttpClientOptions Create()
    {
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<RetryAfter>("retry_after", ReadSeconds);
        options.ExtensionsFromBody.Add<Retryable>("can_retry", ReadAnswer);

        return options;
    }

    private static Retryable? ReadAnswer(JsonElement value)
    {
        return value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? new Retryable(value.GetBoolean())
            : null;
    }

    private static RetryAfter? ReadSeconds(JsonElement value)
    {
        // A day at most: a value that is too large for a TimeSpan would throw.
        return value.ValueKind == JsonValueKind.Number
            && value.TryGetDouble(out var seconds)
            && seconds is >= 0 and <= 86_400
            ? new RetryAfter(TimeSpan.FromSeconds(seconds), DateTimeOffset.UtcNow)
            : null;
    }
}
```

* **A nested value** (e.g., `"parameters": { "retry_after": 35 }`) is read from the outer member: name `parameters`, and look for `retry_after` in the function.
* **The delay counts from when the body is read,** as the function does not get the time when the response was received. Without the second argument of `RetryAfter`, the item does not know when the wait ends, and a reader that comes later waits the full delay again.
* **A header still wins** on a 4xx and a 5xx, as over a `retryAfter` of the body. When the body has both `retryAfter` and a member of your own for the same item, the later one in the body counts.
* **With a `mapError` function,** `ExtensionsFromBody` is not used: the function sets the items itself.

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

A readable hint makes any error retryable (`IsRetryable`), whatever its category, unless a `Retryable` item says no. Whether the operation is safe to repeat (e.g., a `POST` that may have been processed) is for the caller to know. See the [guides of the Resilience abstractions](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions#documentation) for the readers, and `Maple.Result.Extensions.AspNetCore` for writing the hint back as a header of a response.

## Rate limits
Many APIs tell their limits in headers such as `X-RateLimit-Limit`, `X-RateLimit-Remaining` and `X-RateLimit-Reset`. They are not a standard, and the reset means different things in different APIs (a Unix time, seconds from now, a date), so the package reads a reset only when the options name it, with its format and the header that says what is left of the limit:

```csharp
var options = new MapleResultHttpClientOptions
{
    RateLimitResets = { { "x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining" } },
    RateLimitResetStatusCodes = { HttpStatusCode.Forbidden }
};
```

Most APIs send `Retry-After` too when a limit is exceeded, and it wins: a reset is read only when `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After` gave no hint (or could not be parsed), on the status codes of `RateLimitResetStatusCodes` ([below](#the-status-codes-of-a-reset)). It counts only when its remaining header has one value that is `0`: on any other response, the reset says when the window of the limit ends, not how long to wait. A remaining header that is missing, has two values or is not a whole number does not count. An entry without a remaining header counts on every response of those status codes. The first entry that counts and can be read is the hint, in the order of `Add`, so the limit that matters most goes first.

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
| GitHub | `{ "x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining" }` | `RateLimitResetStatusCodes = { HttpStatusCode.Forbidden }`: GitHub answers its primary rate limit with a 403 or a 429. A 403 with requests left gets no hint from the reset. |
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

### The status codes of a reset
APIs send the headers of their rate limits on every response, so a reset is read only where the status code can mean that a limit is used up: 408, 413, 429, 502, 503 and 504. When the last allowed request gets a 404, nothing remains of the limit, but the 404 is no reason to repeat the request. The same holds for a 500.

An API that answers a used up limit with another status code (e.g., GitHub with a 403) gets its resets read once the code is added to `MapleResultHttpClientOptions.RateLimitResetStatusCodes`, as in the example above. A code below 400 throws an `ArgumentOutOfRangeException`: a success and a redirect have no retry hint. `Remove` takes a code off the list, also one of the six above, and `Clear` takes all of them, so that no reset is read. The collection becomes read-only with its options.

The list is only for the resets: `Retry-After` and its kin in milliseconds are read on every 4xx and 5xx.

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

`false` forbids a retry, also with a hint. `true` makes any error retryable, also a `400`, as the member `retryable` of a body does ([Which responses](#which-responses)) and as the SDKs do. To follow `true` only on some status codes, check `context.StatusCode` first.

## Why on every error status code?
*RFC 9110* defines `Retry-After` for any follow-up request (section 10.2.3), not only for 413, 429 and 503, whose own definitions mention it. A server that sends it with another error says on purpose that a later request may succeed: a 409 while another operation is in progress, a 500 of a service that restarts, a 403 of a rate limit. The package cannot know better than the server, and a hint that it dropped would be lost for the code that retries.

A hint makes an error of any category retryable (`IsRetryable`), so a 400, a 409 or a 412 with `Retry-After` is retryable too, although the same request may fail again. A client that does not want it removes the hint, e.g., for one status code:

```csharp
using Maple.Results.Extensions.HttpClient.Options;
using Maple.Results.Extensions.Resilience.Abstractions;
using System.Net;

var options = new MapleResultHttpClientOptions
{
    ConfigureError = (context, builder) =>
    {
        if (context.StatusCode == HttpStatusCode.PreconditionFailed)
            builder.Remove<RetryAfter>();
    }
};
```

`builder.Remove<RetryAfter>()` removes the `retryAfter` of a body too, and `builder.Remove<Retryable>()` does the same for the `retryable` of a body. How often to retry and how long a wait may be is for the retry pipeline to decide, not for the error.
