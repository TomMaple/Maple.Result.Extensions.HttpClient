[![NuGet Version](https://img.shields.io/nuget/vpre/Maple.Result.Extensions.HttpClient?label=Maple.Result.Extensions.HttpClient%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result.Extensions.HttpClient/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Maple.Result.Extensions.HttpClient)](https://www.nuget.org/packages/Maple.Result.Extensions.HttpClient/)
[![CI](https://img.shields.io/github/actions/workflow/status/TomMaple/Maple.Result.Extensions.HttpClient/ci.yml?branch=main&label=CI)](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/actions/workflows/ci.yml?query=branch%3Amain)
[![GitHub last commit](https://img.shields.io/github/last-commit/TomMaple/Maple.Result.Extensions.HttpClient/main)](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/commits/main/)
[![License: MIT](https://img.shields.io/github/license/TomMaple/Maple.Result.Extensions.HttpClient)](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/LICENSE)
[![OpenSSF Scorecard](https://api.scorecard.dev/projects/github.com/TomMaple/Maple.Result.Extensions.HttpClient/badge)](https://scorecard.dev/viewer/?uri=github.com/TomMaple/Maple.Result.Extensions.HttpClient)

# Maple.Result.Extensions.HttpClient
Maps an `HttpResponseMessage` of `HttpClient` to a `Result` or a `Result<T>` of [Maple.Result](https://github.com/TomMaple/Maple.Result): the value of a successful response, and an `Error` read from an **RFC 9457 problem details** body (or your own error body) for any other status code, with the category of its status code, the status code itself and the **retry hint** of its `Retry-After` header.

Check also:
* [![Maple.Result](https://img.shields.io/nuget/vpre/Maple.Result?label=Maple.Result%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result/)
* [![Maple.Result.Extensions.AspNetCore](https://img.shields.io/nuget/v/Maple.Result.Extensions.AspNetCore?label=Maple.Result.Extensions.AspNetCore%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result.Extensions.AspNetCore/)
* [![Maple.Result.Extensions.MinimalApi](https://img.shields.io/nuget/v/Maple.Result.Extensions.MinimalApi?label=Maple.Result.Extensions.MinimalApi%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result.Extensions.MinimalApi/)
* [![Maple.Result.Extensions.Functions.Worker](https://img.shields.io/nuget/v/Maple.Result.Extensions.Functions.Worker?label=Maple.Result.Extensions.Functions.Worker%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result.Extensions.Functions.Worker/)
* [![Maple.Result.Extensions.Functions.Worker.AspNetCore](https://img.shields.io/nuget/v/Maple.Result.Extensions.Functions.Worker.AspNetCore?label=Maple.Result.Extensions.Functions.Worker.AspNetCore%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result.Extensions.Functions.Worker.AspNetCore/)
* [![Maple.Result.Extensions.Resilience.Abstractions](https://img.shields.io/nuget/vpre/Maple.Result.Extensions.Resilience.Abstractions?label=Maple.Result.Extensions.Resilience.Abstractions%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result.Extensions.Resilience.Abstractions/)

> [!IMPORTANT]
> Version 3.0, for `Maple.Result` 3.0, is a rewrite and **not on NuGet yet**: this README describes the `main` branch. The latest package on NuGet is [0.12.11](https://www.nuget.org/packages/Maple.Result.Extensions.HttpClient/0.12.11), for `Maple.Result` 1.x and 2.x; see [Upgrading from 0.12](#upgrading-from-012) for what changed.

## Contents
* [Why this package?](#why-this-package)
* [Installation](#installation)
* [Quick start](#quick-start)
* [Features](#features)
* [How a response is mapped](#how-a-response-is-mapped)
* [Options and dependency injection](#options-and-dependency-injection)
* [Threads and the synchronization context](#threads-and-the-synchronization-context)
* [Native AOT](#native-aot)
* [Upgrading from 0.12](#upgrading-from-012)
* [Verifying a release](#verifying-a-release)
* [Related packages](#related-packages)
* [FAQ](#faq)
* [Documentation](#documentation)
* [Give it a star ⭐](#give-it-a-star-)
* [Contributing](#contributing)
* [License](#license)

## Why this package?
A call to another service ends with an `HttpResponseMessage`, and the code that made it wants a `Result`: the value, or an `Error` that says what went wrong. This package does that mapping in one call:
* **problem details** (*RFC 9457*) read into an `Error`, as the packages of the family write them, so an error passed on by another service comes back equal; the `errors` object of ASP.NET Core is read too, and only the members that you name are kept, as metadata or as objects of your own types,
* **the category from the status code**, by the table of the core (e.g., 404 → `NotFound`, 429 → `LimitExceeded`), and a title that is the phrase of the status code, never the HTML page of a proxy,
* **the retry hint** of a `Retry-After` header (or of `retry-after-ms` and `x-ms-retry-after-ms`, in milliseconds, or of the rate-limit resets that you name, e.g., `x-ratelimit-reset`), in the format that the resilience packages read, with a date moved onto your clock by the `Date` of the response,
* **your own error bodies** with one function and one context of the response,
* **options per call, per request or per client** of `IHttpClientFactory`, read-only once used, with no global state,
* **no reflection of its own**: Native AOT and trimming compatibility.

## Installation
Add the `Maple.Result.Extensions.HttpClient` package to your project using the Package Manager in your IDE or the *dotnet* tool in the console:

```shellscript
dotnet add package Maple.Result.Extensions.HttpClient --prerelease
```

It needs .NET 10 or later and `Maple.Result` 3.0. The extension methods of `HttpResponseMessage` are in one namespace, the options and the extension items are in two others, and `AddMapleResult` is in the namespace of the other extension methods of `IHttpClientBuilder` (`Microsoft.Extensions.DependencyInjection`):

```csharp
using Maple.Results;
using Maple.Results.Extensions.HttpClient;
using Maple.Results.Extensions.HttpClient.ErrorExtensions; // e.g., HttpResponseStatus and TryGetHttpStatusCode
using Maple.Results.Extensions.HttpClient.Options;         // e.g., MapleResultHttpClientOptions
```

## Quick start
Map a response to a `Result<T>`:
```csharp
using var response = await httpClient.GetAsync($"orders/{id}", cancellationToken);
var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: cancellationToken);

if (result.TryGetValue(out var order, out var error))
    Console.WriteLine($"Order {order.Id}");
else
    Console.WriteLine($"{error.Category}: {error.Title}"); // e.g., NotFound: The order was not found.
```

A response without a value maps to a `Result`:
```csharp
using var response = await httpClient.DeleteAsync($"orders/{id}", cancellationToken);
var result = await response.ToResultAsync(cancellationToken: cancellationToken);
```

An API whose errors are not problem details needs a function that reads them:
```csharp
public sealed record ApiError(string Code, string Message);

var result = await response.ToResultFromJsonAsync<Order, ApiError>(
    (body, context, builder) =>
    {
        if (body is not null)
            builder.WithDetail(Truncate(body.Message));
    },
    cancellationToken: cancellationToken);
```
`Truncate` keeps a text of the body within a length; see [Long texts](docs/guides/custom-error-bodies.md#long-texts).

Set the options once for a client of `IHttpClientFactory`:
```csharp
services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase);
```

## Features
* **[Mapping responses](docs/guides/mapping-responses.md)** — `ToResultAsync()`, `ToResultFromJsonAsync<T>()` and `ToResultFromJsonOrDefaultAsync<T>()`: the value of a successful response, an absent value (a 204 or the *JSON* value `null`), the error of any other status code, and the problem details body that it reads; the errors of this package for content that is not a value or cannot be read.
* **[Custom error bodies](docs/guides/custom-error-bodies.md)** — `ToResultAsync<TError>(…)` and `ToResultFromJsonAsync<T, TError>(…)` with a function that changes the error of the status code or returns its own, and `HttpErrorContext`.
* **[Options and dependency injection](docs/guides/options-and-dependency-injection.md)** — `MapleResultHttpClientOptions` (the JSON options, `MapStatus`, `MapBaseUri`, `MapSuccessProblemDetailsAsError`, `ErrorKeyNamingPolicy`, `MetadataFromBody`, `ExtensionsFromBody`, `MaxErrorContentSize`, `MaxErrorPointersLength`, `MaxErrorTextLength`, `MetadataFromHeaders`, `RateLimitResets`, `RateLimitResetStatusCodes`, `ConfigureError`, `TimeProvider`) per call, per request or per client with `AddMapleResult`.
* **[Members of the body](docs/guides/mapping-responses.md#members-of-the-body)** — the members of a problem details body that you name: as metadata of the error (`MetadataFromBody`, also with a function over the name, or with the type of the value), or as extension items, objects of types of their own (`ExtensionsFromBody`); `traceId` and the retry hint are read without them.
* **[Headers of the response](docs/guides/mapping-responses.md#headers-of-the-response)** — `MetadataFromHeaders`: the headers that you name (e.g., a request identifier) as metadata of the error; none by default, and never one with credentials.
* **[Requests without a response](docs/guides/requests-without-a-response.md)** — the methods on the task of a request (`httpClient.GetAsync(…).ToResultAsync()`): a failure without a response becomes `RequestFailed` (with a fixed detail for each `HttpRequestError`) or `RequestTimedOut`, and the response is disposed.
* **[Retry hint](docs/guides/retry-hint.md)** — the `Retry-After` header of every 4xx and 5xx, the `retryAfter` of a body, and the resets of rate limits that `RateLimitResets` names, stored as the `RetryAfter` item of the Resilience abstractions.
* **Native AOT and trimming** — no reflection of its own; see [Native AOT](#native-aot).

## How a response is mapped
A status code from 200 to 299 is a success: `ToResultFromJsonAsync<T>()` reads the content as *JSON* whatever its media type (a `string` is a *JSON* string), and `ToResultFromJsonOrDefaultAsync<T>()` also reads a response without a value (a 204, no content or the *JSON* value `null`) as a success with the default value of `T`. Any other status code is an error, with the category of its status code, the type `about:blank` and the phrase of the status code as its title, changed by a problem details body:

| Status code | `ErrorCategory` |
| --- | --- |
| 400, 413, 414, 431 | `Validation` |
| 401 | `Unauthenticated` |
| 403 | `PermissionDenied` |
| 404, 410 | `NotFound` |
| 408, 504 | `Timeout` |
| 409, 412, 423 | `Conflict` |
| 429 | `LimitExceeded` |
| 501 | `NotImplemented` |
| 502, 503 | `Unavailable` |
| 500, any other 5xx, and an invalid code (0–99, 600–999) | `Critical` |
| 422 and any other 1xx, 2xx, 3xx or 4xx | `Failure` |

The status code of the response decides the category; the `status` member of a body is advisory and not read. `MapleResultHttpClientOptions.MapStatus` changes the category of the codes that it names. Many APIs send a 422 for input that is not valid; see [A 422: `Failure` or `Validation`](docs/guides/mapping-responses.md#a-422-failure-or-validation) to read it as `Validation`.

Every error gets these extension items, which a body cannot change:

| Item | Value | Read with |
| --- | --- | --- |
| `HttpResponseStatus` | the status code (e.g., `404`) | `error.TryGetHttpStatusCode(out var statusCode)` |
| `RetryAfter` (Resilience abstractions) | the retry hint of a `retry-after-ms`, `x-ms-retry-after-ms` or `Retry-After` header on every 4xx and 5xx, or of a reset of `RateLimitResets` on 408, 413, 429, 502, 503 and 504 (`RateLimitResetStatusCodes`); without them, the `retryAfter` of the body | `error.TryGet<RetryAfter>(out var retryAfter)` |

`traceId` of a problem details body is kept as metadata, and so are the other members that `MetadataFromBody` names; those that `ExtensionsFromBody` names become items of your own types. Any other member is dropped, as the body of another service may carry what it should have kept to itself (e.g., the headers of the request on the developer exception page of ASP.NET Core). The texts of an error body are cut to `MaxErrorTextLength` characters (2048 by default). See [Mapping Responses](docs/guides/mapping-responses.md) for every rule, and the errors of this package (`HttpClientErrors.InvalidSuccessContent`, `HttpClientErrors.UnreadableContent`). What the package stores about an exception or a failed request is in the items `ExceptionInfo` and `HttpRequestFailure`; see [The extension items](docs/guides/mapping-responses.md#the-extension-items).

## Options and dependency injection
`MapleResultHttpClientOptions` holds the settings of the mapping. A method uses its `options` argument, else the options stored on the request (`MapleResultHttpClientOptions.RequestOptionsKey`), else `MapleResultHttpClientOptions.Default`. The options become read-only once used, so an instance is safe to share; there is no global setting.

`AddMapleResult` stores the options of a client of `IHttpClientFactory` on each of its requests, so `ToResultAsync()` needs no argument for its responses. It has three overloads: the default options, a function that sets new options, and a function that returns them from the service provider. In `ConfigureHttpClientDefaults` it sets the options of every client, and a later call for one client starts from them. See [Options and Dependency Injection](docs/guides/options-and-dependency-injection.md).

## Threads and the synchronization context
The methods read the content with `ConfigureAwait(false)`, so a `mapError` function, `MapleResultHttpClientOptions.MapStatus`, `MapleResultHttpClientOptions.MapBaseUri` and `MapleResultHttpClientOptions.ConfigureError` may run on a thread-pool thread, without the `SynchronizationContext` of the caller, also in WPF, Windows Forms, .NET MAUI or Blazor Server. They only build the error: do not access the elements of a user interface or other state bound to the context in them.

`ResultConfiguration.ContinueOnCapturedContext` of the core does not apply to them: it is the default of the delegates of `ThenAsync`, `MatchAsync` and the other asynchronous extension methods of `Maple.Result`. The code after `await response.ToResultAsync(…)` continues on the context of the caller. See [Custom Error Bodies](docs/guides/custom-error-bodies.md#threads-and-the-synchronization-context).

## Native AOT
The package has no reflection of its own: it reads problem details with `JsonDocument`, and the value of a response and the body of an error through the `JsonTypeInfo` of `MapleResultHttpClientOptions.JsonSerializerOptions`. In a trimmed or Native AOT application, reflection-based serialization is off, so set options with a source-generated context that names the types you read:

```csharp
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(ApiError))]
internal sealed partial class AppJsonContext : JsonSerializerContext;

services.AddHttpClient<OrdersClient>()
    .AddMapleResult(options => options.JsonSerializerOptions = AppJsonContext.Default.Options);
```

`ToResultAsync()` without a type reads problem details and needs no context. A type that the context does not name throws a `NotSupportedException`, and options without a resolver throw an `InvalidOperationException` when they are used. CI publishes and runs a Native AOT test application on every change.

## Upgrading from 0.12
3.0 is a rewrite for `Maple.Result` 3.0: a new namespace (`Maple.Results.Extensions.HttpClient`), options instead of `ResultSettingsForHttpClient`, two styles of a function for custom error bodies instead of eight overloads, the `ErrorBuilder` of the core, and a status mapping that follows the meaning of the codes (e.g., 429 → `LimitExceeded`, 502 → `Unavailable`). Upgrade all `Maple.Result.*` packages together. See [Migrating from 0.12 to 3.0](docs/migration-v0.12-to-v3.md).

## Verifying a release
From `3.0.0` and its pre-releases on, the packages of every [release](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/releases) have a signed attestation of where they were built. To check that a package comes from the *Publish* workflow of this repository, and from the tag of its version, download it from the release and use the [GitHub CLI](https://cli.github.com/):

```shellscript
gh release download v3.0.0 --repo TomMaple/Maple.Result.Extensions.HttpClient --pattern '*.nupkg'
gh attestation verify Maple.Result.Extensions.HttpClient.3.0.0.nupkg --repo TomMaple/Maple.Result.Extensions.HttpClient \
    --signer-workflow TomMaple/Maple.Result.Extensions.HttpClient/.github/workflows/publish.yml \
    --source-ref refs/tags/v3.0.0
```

The command ends with the exit code 0 when the package is authentic. The file on nuget.org has the same content, but it fails this check: nuget.org adds a signature of its own to every package, which `dotnet nuget verify` checks.

## Related packages
| Package | Purpose |
| ------- | ------- |
| [Maple.Result](https://github.com/TomMaple/Maple.Result) | The *Result* pattern for .NET: `Result`, `Result<T>` and `Error`, which this package returns, and the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md) that it reads. |
| [Maple.Result.Extensions.Resilience.Abstractions](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions) | The retry hint, the items `RetryAfter` and `Retryable`, which this package creates from the `Retry-After` header and its kin in milliseconds, and `IsRetryable`, which reads them. |
| [Maple.Result.Extensions.Resilience](https://github.com/TomMaple/Maple.Result.Extensions.Resilience) | Helpers for the retry pipeline of an application, with *Polly* behind them, which honour the hint. **Coming soon** (not on NuGet yet). |
| [Maple.Result.Extensions.AspNetCore](https://github.com/TomMaple/Maple.Result.Extensions.AspNetCore), [MinimalApi](https://github.com/TomMaple/Maple.Result.Extensions.MinimalApi), [Functions.Worker](https://github.com/TomMaple/Maple.Result.Extensions.Functions.Worker), [Functions.Worker.AspNetCore](https://www.nuget.org/packages/Maple.Result.Extensions.Functions.Worker.AspNetCore) | Map a *Result* to an HTTP response with a problem details body, which this package reads back; their versions for 3.0 are in progress. |

## FAQ
The [design decisions](docs/design-decisions.md) list everything that the package leaves out or does differently, why, and what to use instead.

### Why does the status code decide the category, and not the body?
The status code is what the response is: a gateway or a proxy can answer 502 or 503 with any body, and the `status` member of problem details is advisory (*RFC 9457*, section 3.1.2). A body that says more changes the type, title, detail and the rest of the error; to read some codes differently, set `MapStatus`.

### Why is the title never the body or the reason phrase?
A body that is not problem details can be a whole HTML page of a proxy, and the reason phrase is any text that the server sends; HTTP/2 and HTTP/3 have none. The title is a short summary that is the same for every occurrence of a type (*RFC 9457*, section 3.1.3), so an error without a title of its own gets the phrase of its status code (e.g., “Not Found”). The text of the body is in `HttpErrorContext.Content` for a `mapError` function.

### Why can a 400 or a 409 be retryable?
Because the server said so: the headers of the retry hint are read on every 4xx and 5xx, its members in the body always, and a hint makes an error of any category retryable for the resilience packages. A server that sends `Retry-After` with an error says on purpose that a later request may succeed, so the error keeps the answer, and the code that retries decides what to do with it. `builder.Remove<RetryAfter>()` in `ConfigureError` leaves the hint out. On a 3xx the header times a redirect, so it is not read, and the resets of rate limits, which APIs send on every response, are read only on the codes of `RateLimitResetStatusCodes`. See [Retry Hint](docs/guides/retry-hint.md#why-on-every-error-status-code).

### Why does an exception of my function propagate instead of becoming an error?
An exception of a `mapError` function, of `MapStatus`, of `MapBaseUri` or of `ConfigureError` is a bug in the code of the caller, not a failure of the service: turned into an error, it would look like an error of the server and hide the bug. Only a failure of the content becomes an error: content that cannot be read (`HttpClientErrors.UnreadableContent`), as the connection can drop after the headers, and content of a successful response that is not a value (`HttpClientErrors.InvalidSuccessContent`); on the task of a request, a failure without a response too (`RequestFailed`, `RequestTimedOut`).

### Does the package send requests or dispose the response?
No requests: send them with `HttpClient` as usual. Called on a response (`using var response = …`), the methods leave the response to you, and a failure before there is a response (e.g., no connection) stays the exception of `HttpClient`. Called on the task of the request (`await httpClient.GetAsync(…).ToResultAsync()`), it disposes the response and maps that failure too; see [Requests Without a Response](docs/guides/requests-without-a-response.md).

## Documentation
### Guides
* [Mapping Responses](docs/guides/mapping-responses.md) — the value of a successful response, the error of an error response, and the problem details that it reads
* [Custom Error Bodies](docs/guides/custom-error-bodies.md) — the two styles of a `mapError` function, `HttpErrorContext`, and the thread that the functions run on
* [Options and Dependency Injection](docs/guides/options-and-dependency-injection.md) — `MapleResultHttpClientOptions` per call, per request or per client with `AddMapleResult`
* [Requests Without a Response](docs/guides/requests-without-a-response.md) — the methods on the task of a request: no connection and the timeout of the client as errors, and what propagates
* [Response Headers](docs/guides/response-headers.md) — the headers that are read by default, with what they add and when
* [Retry Hint](docs/guides/retry-hint.md) — the `Retry-After` header and the resets of rate limits as the retry hint of the error
* [Migrating from 0.12 to 3.0](docs/migration-v0.12-to-v3.md) — every breaking change, why it was made, and how to update your code
* [Goals](docs/goals.md) — what this package aims for
* [Design decisions](docs/design-decisions.md) — what the package leaves out on purpose, and why
* [Security review](docs/security-review.md) — the package against the CWE Top 25, the OWASP Top 10 and other lists of weaknesses

### Reference
* [Maple.Results.Extensions.HttpClient](docs/Reference/namespace.md) — `ToResultAsync`, `ToResultFromJsonAsync`, `AddMapleResult`, `HttpErrorContext` and the error types
* [Maple.Results.Extensions.HttpClient.ErrorExtensions](docs/Reference/ErrorExtensions/namespace.md) — the extension items `HttpResponseStatus`, `HttpRequestFailure` and `ExceptionInfo`, and `TryGetHttpStatusCode`
* [Maple.Results.Extensions.HttpClient.Options](docs/Reference/Options/namespace.md) — `MapleResultHttpClientOptions` and its collections

### Standards
| Standard | What it defines here |
| --- | --- |
| [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) | Problem Details for HTTP APIs: the error body that is read, and its extension members, which are kept when the options name them. |
| [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110) | The meaning and the phrases of the status codes, the `Retry-After` header ([section 10.2.3](https://www.rfc-editor.org/rfc/rfc9110#section-10.2.3)), and the `Date` header that a date of `Retry-After` is corrected with ([section 6.6.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.6.1)). |
| [RFC 9111, section 5.1](https://www.rfc-editor.org/rfc/rfc9111#section-5.1) | The `Age` header of a response from a cache, whose `Date` is that of the origin: a date of `Retry-After` is then not corrected. |
| [RFC 6585, section 4](https://www.rfc-editor.org/rfc/rfc6585#section-4) | `429 Too Many Requests`, read as `LimitExceeded`, with its `Retry-After` header. |
| [RFC 3986, section 5](https://www.rfc-editor.org/rfc/rfc3986#section-5) | How a relative `type` or `instance` is resolved against the *URI* of the request (without its username, password and query). |
| [RFC 6901](https://www.rfc-editor.org/rfc/rfc6901) | The *JSON Pointers* of the error details, also those converted from the keys of ASP.NET Core. |
| [RFC 4151](https://www.rfc-editor.org/rfc/rfc4151) | The *tag* URIs of the errors of this package, in the [scheme of the Maple.Result packages](https://github.com/TomMaple/Maple.Result/blob/main/docs/design-decisions.md#the-error-types-of-the-packages-are-uri-tags-of-one-scheme): `tag:mapledev.engineer,2026-03-03:errors:result/http-client/<error-type>`. |

## Give it a star ⭐
Do you like it? Show your support by giving this project a star!

## Contributing
Questions, ideas and contributions are welcome:
* [Discussions](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/discussions) — questions and ideas,
* [Issues](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/new/choose) — bug reports and feature requests,
* [Contributing guide](https://github.com/TomMaple/.github/blob/main/CONTRIBUTING.md) — how to propose a change, and the [conventions](docs/conventions.md) of this repository, which win over it,
* [Releasing](docs/releasing.md) — how a version is drafted and published,
* [Code of Conduct](https://github.com/TomMaple/.github/blob/main/CODE_OF_CONDUCT.md),
* [Security policy](https://github.com/TomMaple/.github/blob/main/SECURITY.md) — report vulnerabilities privately, never in a public issue.

## License
Maple.Result.Extensions.HttpClient is licensed under the [MIT License](LICENSE).
