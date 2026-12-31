# Migrating from 0.12 to 3.0

This guide lists the changes between the last release before the rewrite (`0.12.11`) and `3.0`, explains why they were made, and shows how to update your code.

Version 3.0 is a rewrite for `Maple.Result` 3.0, and its version follows the core: there are no versions 1.x and 2.x of this package. `0.12.x` depends on `Maple.Result` 1.39.1 or later, so it runs with `Maple.Result` 1.x and 2.x, but not with 3.0. The rewrite reads problem details as the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md) of the core writes them, replaces the global settings with options, has fewer and simpler overloads for custom error bodies, and adds dependency injection, a retry hint and Native AOT.

## Contents
* [Quick checklist](#quick-checklist)
* [Breaking changes](#breaking-changes)
  * [Maple.Result 3.0 and .NET 10](#mapleresult-30-and-net-10)
  * [Namespace renamed to `Maple.Results.Extensions.HttpClient`](#namespace-renamed-to-mapleresultsextensionshttpclient)
  * [The methods with a value renamed to `ToResultFromJsonAsync`](#the-methods-with-a-value-renamed-to-toresultfromjsonasync)
  * [`ResultSettingsForHttpClient` replaced by `MapleResultHttpClientOptions`](#resultsettingsforhttpclient-replaced-by-mapleresulthttpclientoptions)
  * [Different default JSON options](#different-default-json-options)
  * [Four overloads with one context for custom error bodies](#four-overloads-with-one-context-for-custom-error-bodies)
  * [The `ErrorBuilder` of the core](#the-errorbuilder-of-the-core)
  * [The category of a status code](#the-category-of-a-status-code)
  * [The title is the phrase of the status code](#the-title-is-the-phrase-of-the-status-code)
  * [Problem details](#problem-details)
  * [The value of a successful response](#the-value-of-a-successful-response)
  * [The errors of this package](#the-errors-of-this-package)
  * [Exceptions and failures while reading](#exceptions-and-failures-while-reading)
* [New features](#new-features)
* [Search-and-replace reference](#search-and-replace-reference)
* [See Also](#see-also)

## Quick checklist
1. Upgrade `Maple.Result` to 3.0 together with this package and every other `Maple.Result.Extensions.*` package, and target .NET 10; follow the [migration guide of the core](https://github.com/TomMaple/Maple.Result/blob/main/docs/migration-v2-to-v3.md).
1. Replace `using Maple.Result.Extensions.HttpClient;` with `using Maple.Results.Extensions.HttpClient;`, and remove `using Maple.Result.Extensions.HttpClient.Helpers;`. Add `using Maple.Results.Extensions.HttpClient.Options;` where the code names `MapleResultHttpClientOptions`.
1. Rename `ToResultAsync<T>` and `ToResultAsync<T, TError>` to `ToResultFromJsonAsync<T>` and `ToResultFromJsonAsync<T, TError>`; `ToResultAsync()` and `ToResultAsync<TError>` keep their names.
1. Make an API that returns plain text as the value of a success read it yourself: the content of a success is always *JSON*.
1. Replace the `jsonSerializerOptions` arguments and `ResultSettingsForHttpClient.ConfigureJsonSerializerOptions` with `MapleResultHttpClientOptions`, per call or per client (`AddMapleResult`).
1. Add `JsonStringEnumConverter` to your options if the bodies have enums as names.
1. Rewrite each custom mapper as `(body, context, builder) => …` or `(body, context) => error`.
1. Review the code that depends on the category of 403, 429, 502 or another 5xx code, and on the title of an error.
1. Review the code that recognises the errors of this package by their type, or that relied on an exception of a mapper becoming an error.
1. A service that writes `detailTemplated` with `messageId` has to write `templateId`.
1. A success status with `application/problem+json` is an error now: set `MapSuccessProblemDetailsAsError` to `false` where such a body is the value.

## Breaking changes
### Maple.Result 3.0 and .NET 10
The package targets `net10.0` and depends on `Maple.Result` 3.0. `net8.0` is no longer a target.

**Why:** 3.0 is built for the API of `Maple.Result` 3.0 (immutable errors, `ErrorBuilder`, extension items, `LimitExceeded`), which 0.12 does not know. `0.12.x` calls a method of `Maple.Result` 2.x that 3.0 no longer has, so it fails at runtime with `Maple.Result` 3.0.

**How to update:** upgrade the packages together, and do not mix the 2.x and the 3.0 packages of the family. The [migration guide of the core](https://github.com/TomMaple/Maple.Result/blob/main/docs/migration-v2-to-v3.md) lists the changes of `Result`, `Result<T>` and `Error`.

### Namespace renamed to `Maple.Results.Extensions.HttpClient`
The namespace follows the core, whose namespace is `Maple.Results` in 3.0. The package ID and the assembly name stay `Maple.Result.Extensions.HttpClient`. The settings are in `Maple.Results.Extensions.HttpClient.Options`, and the extension items of an error (e.g., `HttpResponseStatus`), with `TryGetHttpStatusCode`, in `Maple.Results.Extensions.HttpClient.ErrorExtensions`.

**Why:** the old namespace hid the type: inside any `Maple.*` namespace other than `Maple.Result.*`, `Result` resolved to the namespace, so `Result.Success()` did not compile. The core renamed its namespace for this, and the packages of the family follow it.

**How to update:**
```csharp
// Before
using Maple.Result;
using Maple.Result.Extensions.HttpClient;
using Maple.Result.Extensions.HttpClient.Helpers;

// After
using Maple.Results;
using Maple.Results.Extensions.HttpClient;
using Maple.Results.Extensions.HttpClient.ErrorExtensions; // where the code reads an extension item, e.g., HttpResponseStatus
using Maple.Results.Extensions.HttpClient.Options;         // where the code names MapleResultHttpClientOptions
```

### The methods with a value renamed to `ToResultFromJsonAsync`
The methods that read the value of a success say its format in their name: `ToResultAsync<T>` and `ToResultAsync<T, TError>` are `ToResultFromJsonAsync<T>` and `ToResultFromJsonAsync<T, TError>`, on a response and on the task of a request. `ToResultAsync()` and `ToResultAsync<TError>`, which read no value, keep their names. The methods that read an absent value as the default value of `T` are new, and named `ToResultFromJsonOrDefaultAsync<T>` and `ToResultFromJsonOrDefaultAsync<T, TError>`.

**Why:** the names follow `ReadFromJsonAsync` and `GetFromJsonAsync` of .NET, and leave room for readers of other formats; see [The methods that read a value say JSON in their name](design-decisions.md#the-methods-that-read-a-value-say-json-in-their-name).

**How to update:**
```csharp
// Before
var result = await response.ToResultAsync<Order>();

// After
var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: cancellationToken);
```

### `ResultSettingsForHttpClient` replaced by `MapleResultHttpClientOptions`
`ResultSettingsForHttpClient.ConfigureJsonSerializerOptions` changed the JSON options of every call in the process, and each `ToResultAsync` had an optional `jsonSerializerOptions` argument. Both are gone. `MapleResultHttpClientOptions` holds the JSON options and the other settings of the mapping, and is passed per call, stored on a request, or set for a client of `IHttpClientFactory`.

**Why:** a global setting cannot differ between clients, is hard to test, and is not safe to change while requests run. The options become read-only once used, so a shared instance is safe.

**How to update:**
```csharp
// Before
ResultSettingsForHttpClient.ConfigureJsonSerializerOptions(o => o.Converters.Add(new MoneyConverter()));
var result = await response.ToResultAsync<Order>();

// After: per call
private static readonly MapleResultHttpClientOptions Options = new()
{
    JsonSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new MoneyConverter() } }
};

var result = await response.ToResultFromJsonAsync<Order>(Options, cancellationToken);

// After: per client
services.AddHttpClient<OrdersClient>()
    .AddMapleResult(o => o.JsonSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new MoneyConverter() } });
```

See [Options and Dependency Injection](guides/options-and-dependency-injection.md).

### Different default JSON options
The default JSON options are `JsonSerializerOptions.Web`. In 0.12 they had a `JsonStringEnumConverter` and a converter that read the values of `object` properties as primitives.

**Why:** the defaults of .NET are what most APIs expect, and a converter for `object` values needs reflection, which a trimmed or Native AOT application does not have.

**How to update:** if a body has enums as names (e.g., `"status": "Shipped"`), add `JsonStringEnumConverter` (or `JsonStringEnumConverter<TEnum>` with Native AOT) to your options. A property of the type `object` gets a `JsonElement` now; declare its real type instead.

### Four overloads with one context for custom error bodies
0.12 had four shapes of a mapper, each for a `Result` and a `Result<T>`:

```csharp
Action<TError?, ErrorBuilder>
Action<TError?, HttpStatusCode, ErrorBuilder>
Action<TError?, HttpStatusCode, HttpResponseHeaders, ErrorBuilder>
Action<TError?, HttpStatusCode, HttpResponseHeaders, string, ErrorBuilder>
```

3.0 has two styles, each for a `Result` and a `Result<T>`, and both get an `HttpErrorContext` with everything about the response:

```csharp
Action<TError?, HttpErrorContext, ErrorBuilder>   // changes the error of the status code
Func<TError?, HttpErrorContext, Error>            // returns the error
```

**Why:** each new piece of information (the request, the default title) would have needed another set of overloads; a context grows without changing the signatures.

**How to update:**
| 0.12 | 3.0 |
| --- | --- |
| the `HttpStatusCode` argument | `context.StatusCode` |
| the `HttpResponseHeaders` argument | `context.Response.Headers` |
| the `string` argument (the body) | `context.Content` |

```csharp
// Before
var result = await response.ToResultAsync<Order, ApiError>((body, statusCode, builder) =>
    builder.WithDetail(body?.Message));

// After
var result = await response.ToResultFromJsonAsync<Order, ApiError>((body, context, builder) =>
{
    if (body is not null)
        builder.WithDetail(Truncate(body.Message));
}, cancellationToken: cancellationToken);
```

`Truncate` keeps a text of the body within a length, and turns a blank one into `null`, which `WithDetail` accepts; see [Long texts](guides/custom-error-bodies.md#long-texts).

See [Custom Error Bodies](guides/custom-error-bodies.md).

### The `ErrorBuilder` of the core
The mapper gets `Maple.Results.ErrorBuilder` of the core instead of `Maple.Result.Extensions.HttpClient.Helpers.ErrorBuilder` of this package. The builder of 0.12 ignored a `null` or blank value and trimmed the others; the builder of the core validates them and throws an exception for an invalid one, as the core rejects an invalid error.

**Why:** an error is always valid in 3.0. A value that is silently dropped hides a bug, and one builder for the whole family is easier to learn.

**How to update:**
| 0.12 | 3.0 |
| --- | --- |
| `WithTitle(title)` ignored a blank title | `WithTitle(title)` throws for `null` or a blank title: check the value first |
| `WithDetail(detail)` ignored a blank detail | `WithDetail(null)` clears the detail, a blank one throws |
| `WithTypeUri(typeUri)` ignored `null` | `WithTypeUri(typeUri)` takes an `ErrorUri` |
| `WithDetailTemplated(templateId, namedValues)` with a dictionary | `WithDetailTemplated(templateId, ("name", value), …)`, or a `TemplatedMessage` |
| `WithErrorDetail(pointer, detail, messageId, namedValues)` | `AddErrorDetail(pointer, detail, detailTemplateId, ("name", value), …)`; the pointer has to be a *JSON Pointer* (e.g., `/email`) |

`WithCategory`, `WithInstanceUri` and `WithDetailTemplated(TemplatedMessage)` keep their names; the builder also has `WithMetadata`.

### The category of a status code
The status codes are mapped as the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#category-and-status) of the core maps them. These changed:

| Status code | 0.12 | 3.0 |
| --- | --- | --- |
| 403 | `Unauthorized` | `PermissionDenied` (the category was renamed in the core) |
| 410 | `Failure` | `NotFound` |
| 412, 423 | `Failure` | `Conflict` |
| 413, 414, 431 | `Failure` | `Validation` |
| 429 | `Failure` | `LimitExceeded` (new in the core) |
| 502 | `Failure` | `Unavailable` |
| 505–599 (e.g., 507) | `Failure` | `Critical` |
| 0–99, 600–999 (invalid codes) | `Failure` | `Critical` |

**Why:** a category follows the meaning of the status code, and a server error is never `Failure`, which is an expected error of the caller.

**How to update:** review the code that switches on the category of these codes. To keep a mapping of 0.12, set `MapStatus`:

```csharp
var options = new MapleResultHttpClientOptions
{
    MapStatus = statusCode => statusCode == HttpStatusCode.TooManyRequests
        ? ErrorCategory.Failure
        : null
};
```

### The title is the phrase of the status code
In 0.12, the title of an error without a problem details title was the body itself when it was not *JSON*, else the reason phrase of the response, else the name of the status code. In 3.0 it is the phrase of the status code (e.g., “Not Found”), from *RFC 9110* and the HTTP status code registry; a `title` of problem details still wins.

**Why:** a body can be a whole HTML page of a proxy, and the reason phrase can be any text of the server; HTTP/2 and HTTP/3 have none. A title is a short summary that is the same for every occurrence (*RFC 9457*, section 3.1.3).

**How to update:** read the body of a response that is not problem details in a `mapError` function, from `context.Content`.

### Problem details
| | 0.12 | 3.0 |
| --- | --- | --- |
| Which bodies | any *JSON* body | `application/json`, `+json` (e.g., `application/problem+json`), or a *JSON* object without a `Content-Type` |
| `type`, `instance` | only `http`, `https` and `tag` URIs | any *URI* reference (`ErrorUri.TryParse`); a relative one that does not start with `/` is resolved against the *URI* of the request, without its user name, password and query (see `MapBaseUri`) |
| `detailTemplated` | `messageId` and `params` | `templateId` and `params`, the format of the core |
| `errors` object of ASP.NET Core | the key as the pointer (e.g., `Items[0].Name`) | the key converted to a *JSON Pointer* (`/Items/0/Name`), with an optional naming policy |
| `title`, `detail` | as sent | as sent, cut to `MaxErrorTextLength` characters (2048 by default) |
| The pointers of `errors` | all kept | kept up to a total length of `MaxErrorPointersLength` characters (1 048 576 by default); a detail over it has no pointer |
| A success status with `application/problem+json` | read as the value | an error, with the category of the `status` member of the body; read as the value when `MapSuccessProblemDetailsAsError` is `false` |
| The size of the body | read whole | read up to `MaxErrorContentSize` bytes (1 MiB by default); a longer body is not parsed, and the error is the one of the status code |
| Other members (e.g., `traceId`) | dropped | dropped, apart from `traceId`, the retry hint (`retryAfter` and `retryable`), and the members that `MetadataFromBody` (as metadata) or `ExtensionsFromBody` (as extension items) names |

**Why:** the reader follows *Reading problem details* of the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#reading-problem-details) of the core, so an error written by the packages of the family comes back equal. The core 3.0 rejects a pointer that is not a *JSON Pointer*.

**How to update:** a service that writes `detailTemplated` with `messageId` has to write `templateId` (the packages of the family for 3.0 do). Where an API returns problem details as the value of a success, set `MapSuccessProblemDetailsAsError` to `false`. If you compared the pointers of error details with the keys of ASP.NET Core, compare them with the pointers, or set `ErrorKeyNamingPolicy`. See [Mapping Responses](guides/mapping-responses.md#problem-details).

### The value of a successful response
| | 0.12 | 3.0 |
| --- | --- | --- |
| `string` | the body as it is, unless it was quoted | *JSON* only, whatever the media type: a *JSON* string (`"abc"`); text that is not *JSON* is the error `InvalidSuccessContent` |
| An enum | parsed from unquoted text, ignoring case | *JSON* only: a number, or a name with `JsonStringEnumConverter` |
| No content | an empty `string`, or an error for another `T` | the error `InvalidSuccessContent` |
| The *JSON* value `null` | an error | the error `InvalidSuccessContent` |

**Why:** one method with two formats cannot tell the text `"x"` from the *JSON* string `"x"`; see [The content of a success is always read as JSON](design-decisions.md#the-content-of-a-success-is-always-read-as-json).

**How to update:** for an API that returns plain text, map the status with `ToResultAsync()` on the response, and read `response.Content` yourself after a success. The methods on the task of a request dispose the response, so they cannot read it.

### The errors of this package
The errors that this package creates have new types and titles, and their data is in extension items:

| 0.12 | 3.0 |
| --- | --- |
| `tag:mapledev.engineer,2026:result.httpClient.successResponse.json.invalid`, “Failed to deserialize the HTTP response content.” | `HttpClientErrors.InvalidSuccessContent`: `tag:mapledev.engineer,2026-03-03:errors:result/http-client/invalid-success-content`, “The HTTP response content could not be deserialized.” |
| `tag:mapledev.engineer,2026:result.httpClient.errorResponse.json.invalid`, “Failed to deserialize the HTTP error response content.” | none: see below |
| the templated details `maple.result.httpClient.…` with `exceptionType`, `baseExceptionType`, `exceptionMessage` and `baseExceptionMessage` | a fixed detail (for content that is not a `T`, with the line and the byte where the reading stopped), and the item `ExceptionInfo` with the type of the exception, and its message only with `IncludeExceptionMessage` |
| the category `Failure` for a success response whose content is not a value | `Critical` for `InvalidSuccessContent` |

**Why:** the message of an exception names the .NET types of the caller, and can repeat the content or name the host; the detail travels into logs and into the problem details that a service passes on. A 2xx whose content is not a `T` is a broken contract, not an expected error: as `Failure`, a service that passed it on answered with a 422.

**How to update:** compare `error.TypeUri` with `HttpClientErrors.InvalidSuccessContent.Uri` or `HttpClientErrors.UnreadableContent.Uri` instead of the old tags. Code that branched on `Failure` for an unreadable success response checks the type instead. To log the message of the exception, set `IncludeExceptionMessage` and read the `Message` of the `ExceptionInfo` item (`error.TryGet<ExceptionInfo>(out var exceptionInfo)`).

### Exceptions and failures while reading
In 0.12, any exception while an error was mapped, including one of your mapper, became a `Failure` error of the type `…errorResponse.json.invalid`. In 3.0:

* An exception of a `mapError` function, of `MapStatus`, of `MapBaseUri` or of `ConfigureError` is not caught.
* A body that is not a `TError` is not an error: the function gets `null` and the text in `context.Content`.
* A failure while the content is read (e.g., the connection drops) is the error `HttpClientErrors.UnreadableContent` of the category `Unavailable`, for any status code.
* A cancellation throws an `OperationCanceledException`; every overload takes a `CancellationToken`.

**Why:** a bug in a mapper should fail where it is, not hide as an error of the server, and a dropped connection is transient, not a failure of the caller.

## New features
* **The status code on every error:** `error.TryGetHttpStatusCode(out var statusCode)`, from the item `HttpResponseStatus`. What the package knows about a failed request or an exception is in the items `HttpRequestFailure` and `ExceptionInfo`; see [The extension items](guides/mapping-responses.md#the-extension-items).
* **Members of problem details:** `traceId`, and the members that you name, as metadata (`MetadataFromBody`) or as extension items, objects of your own types (`ExtensionsFromBody`); see [Members of the body](guides/mapping-responses.md#members-of-the-body).
* **Options per request and per client:** `MapleResultHttpClientOptions` on a request (`RequestOptionsKey`) or for a client of `IHttpClientFactory` (`AddMapleResult`); `MapStatus`, `MapBaseUri`, `ErrorKeyNamingPolicy` and `ConfigureError`.
* **Headers of the response:** `MapleResultHttpClientOptions.MetadataFromHeaders` stores the headers that you name (e.g., `X-Request-ID`) in the metadata of the error; see [Headers of the response](guides/mapping-responses.md#headers-of-the-response).
* **Retry hint:** the `Retry-After` header of every 4xx and 5xx as the `RetryAfter` item of `Maple.Result.Extensions.Resilience.Abstractions`, and the `retryAfter` and `retryable` of a body as its items `RetryAfter` and `Retryable`. A hint makes an error of any category retryable; see [Retry Hint](guides/retry-hint.md).
* **Native AOT and trimming:** no reflection of its own; with a source-generated `JsonSerializerContext` for your types; see [Native AOT](../README.md#native-aot).
* **Cancellation:** a `CancellationToken` on every overload.
* **An absent value:** `ToResultFromJsonOrDefaultAsync<T>` reads a 204, a response without content and the *JSON* value `null` as a success with the default value of `T`, where `ToResultFromJsonAsync<T>` returns `InvalidSuccessContent`; see [An absent value](guides/mapping-responses.md#an-absent-value).

## Search-and-replace reference
| Before | After |
| --- | --- |
| `using Maple.Result.Extensions.HttpClient;` | `using Maple.Results.Extensions.HttpClient;` |
| `using Maple.Result.Extensions.HttpClient.Helpers;` | (remove; `ErrorBuilder` is in `Maple.Results`) |
| `ResultSettingsForHttpClient.ConfigureJsonSerializerOptions(…)` | `new MapleResultHttpClientOptions { JsonSerializerOptions = … }` |
| `ToResultAsync<T>(…)` | `ToResultFromJsonAsync<T>(…)` |
| `ToResultAsync<T, TError>(…)` | `ToResultFromJsonAsync<T, TError>(…)` |
| `ToResultAsync<T>(jsonSerializerOptions)` | `ToResultFromJsonAsync<T>(options)` |
| `(body, statusCode, builder) =>` | `(body, context, builder) =>` with `context.StatusCode` |
| `(body, statusCode, headers, builder) =>` | `(body, context, builder) =>` with `context.Response.Headers` |
| `(body, statusCode, headers, content, builder) =>` | `(body, context, builder) =>` with `context.Content` |
| `builder.WithErrorDetail(…)` | `builder.AddErrorDetail(…)` |
| `ErrorCategory.Unauthorized` | `ErrorCategory.PermissionDenied` |

## See Also
* [Migrating from Maple.Result 2.x to 3.0](https://github.com/TomMaple/Maple.Result/blob/main/docs/migration-v2-to-v3.md)
* [Mapping Responses](guides/mapping-responses.md)
* [Custom Error Bodies](guides/custom-error-bodies.md)
* [Options and Dependency Injection](guides/options-and-dependency-injection.md)
* [Requests Without a Response](guides/requests-without-a-response.md)
* [Response Headers](guides/response-headers.md)
* [Retry Hint](guides/retry-hint.md)
