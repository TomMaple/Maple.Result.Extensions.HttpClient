# Options and Dependency Injection

How to set the options of the mapping, `MapleResultHttpClientOptions`: for one call, for one request, or for every request of a client of `IHttpClientFactory` with `AddMapleResult`.

## Contents
* [The options](#the-options)
* [Read-only once used](#read-only-once-used)
* [Which options are used](#which-options-are-used)
* [For one call](#for-one-call)
* [For one request](#for-one-request)
* [For a client: AddMapleResult](#for-a-client-addmapleresult)
* [Asking for problem details](#asking-for-problem-details)
* [Forwarding headers](#forwarding-headers)
* [The clock](#the-clock)

## The options
| Property | Default | What it does |
| --- | --- | --- |
| `JsonSerializerOptions` | `JsonSerializerOptions.Web` | Reads the value of a successful response and the body of an error as a type of the caller. A Native AOT application sets options with a source-generated resolver (see [Native AOT](../../README.md#native-aot)). |
| `MapStatus` | `null` | Chooses the category of a status code; `null` from the function leaves the code to the default mapping. See [The category of a status code](mapping-responses.md#the-category-of-a-status-code). |
| `MapBaseUri` | `null` | Chooses the base against which a relative `type` or `instance` of a problem details body is resolved, in place of the *URI* of the request without its username, password and query; `null` or `about:blank` from the function resolves nothing. See [The base of a relative URI](mapping-responses.md#the-base-of-a-relative-uri). |
| `ErrorKeyNamingPolicy` | `null` (keeps the case) | Changes the names in the keys of the `errors` object of ASP.NET Core when they become *JSON Pointers*, e.g., `JsonNamingPolicy.CamelCase`. See [The errors of ASP.NET Core](mapping-responses.md#the-errors-of-aspnet-core). |
| `MetadataFromBody` | empty | The members of a problem details body that are kept as metadata of its error: names, functions over the name, or a name with the type of its value. `traceId` and the retry hint are read without it. See [Members as metadata](mapping-responses.md#members-as-metadata). |
| `ExtensionsFromBody` | empty | The members of a problem details body that become extension items of its error, each an object of a type of its own. See [Members as extension items](mapping-responses.md#members-as-extension-items). |
| `MapSuccessProblemDetailsAsError` | `true` | Maps a response with a success status code and `application/problem+json` to an error, with the category of the `status` member of the body. See [Problem details of a success](mapping-responses.md#problem-details-of-a-success). |
| `MaxErrorContentSize` | 1 048 576 (1 MiB) | The greatest size of the body of an error that is read, in bytes; a longer body is not parsed, and the error is the one of the status code. `null` is no limit. See [The size of an error body](mapping-responses.md#the-size-of-an-error-body). |
| `MaxErrorPointersLength` | 1 048 576 | The greatest total length of the pointers that the error details of one body have, in characters; an error detail whose pointer does not fit is kept without it, and `null` is no limit. See [The length of the pointers](mapping-responses.md#the-length-of-the-pointers). |
| `MaxErrorTextLength` | 2048 | The greatest length of a text of an error body (the title, the detail, the texts of its other members), in characters; a longer text is cut, and `null` is no limit. See [The length of a text](mapping-responses.md#the-length-of-a-text). |
| `MetadataFromHeaders` | empty | The headers of a response that are stored in the metadata of its error, e.g., a request identifier: each entry has a key and the names of one or more headers. See [Headers of the response](mapping-responses.md#headers-of-the-response). |
| `MaxHeaderMetadataLength` | 1024 | The greatest length of a value that an entry of `MetadataFromHeaders` stores, in characters; a longer value is cut, and `null` is no limit. |
| `RateLimitResets` | empty | The reset headers of rate limits that are read as the retry hint, each with its format and its remaining header, e.g., `x-ratelimit-reset` of GitHub as a Unix time. See [Rate limits](retry-hint.md#rate-limits). |
| `RateLimitResetStatusCodes` | 408, 413, 429, 502, 503, 504 | The status codes on which the resets of `RateLimitResets` are read. `Retry-After` and its kin are read on every 4xx and 5xx. See [The status codes of a reset](retry-hint.md#the-status-codes-of-a-reset). |
| `IncludeExceptionMessage` | `false` | Stores the message of the exception in the `ExceptionInfo` item of an error of `HttpClientErrors`, whose detail is a fixed text. The message is not safe to show: it can name your .NET types, the host and the port. See [The errors of this package](mapping-responses.md#the-errors-of-this-package). |
| `ConfigureError` | `null` | Changes every error last, e.g., to add the method of the request. See [What every error gets](mapping-responses.md#what-every-error-gets). |
| `TimeProvider` | `null` | The clock that gives the time when a response was received, from which a delay of the retry hint (e.g., of `Retry-After`) counts. See [The clock](#the-clock). |

`MapleResultHttpClientOptions.Default` is the read-only instance with these defaults, and `GetDefaultCategory(statusCode)` returns the default mapping of a status code.

There is no global setting that changes every call in the process: create an instance once (e.g., in a static field or with `AddMapleResult`) and reuse it.

## Read-only once used
An instance can be changed until it is first used or `MakeReadOnly()` is called; after that, its setters throw an `InvalidOperationException`, as those of `JsonSerializerOptions` do. Its `ExtensionsFromBody`, `JsonSerializerOptions`, `MetadataFromBody`, `MetadataFromHeaders`, `RateLimitResets` and `RateLimitResetStatusCodes` become read-only with it. A read-only instance is safe to share between threads, requests and clients.

```csharp
using Maple.Results.Extensions.HttpClient.Options;

private static readonly MapleResultHttpClientOptions Options = new()
{
    ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase
};
```

## Which options are used
A method that maps a response (e.g., `ToResultAsync` or `ToResultFromJsonAsync`) uses, in this order:

1. its `options` argument;
1. else the instance stored on the request of the response under `MapleResultHttpClientOptions.RequestOptionsKey`;
1. else `MapleResultHttpClientOptions.Default`.

For a request without a response, called on its task, the second step is the options that the handler of `AddMapleResult` remembered for the exception; see [Requests Without a Response](requests-without-a-response.md#the-options).

## For one call
Pass the options to the method:

```csharp
var result = await response.ToResultFromJsonAsync<Order>(Options, cancellationToken);
```

## For one request
Store the options on the request; every response of that request uses them, also when the code that maps the response does not know them:

```csharp
using var request = new HttpRequestMessage(HttpMethod.Get, $"orders/{id}");
request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, Options);

using var response = await httpClient.SendAsync(request, cancellationToken);
var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: cancellationToken);
```

## For a client: AddMapleResult
A client registered with `IHttpClientFactory` gets its options with `AddMapleResult`, an extension method of `IHttpClientBuilder` in the namespace `Microsoft.Extensions.DependencyInjection` (no extra `using` where clients are registered). A message handler of the client stores the options on each of its requests, so `ToResultAsync()` needs no argument for its responses:

```csharp
services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase);

public sealed class OrdersClient(HttpClient httpClient)
{
    public async Task<Result<Order>> GetOrderAsync(int id, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"orders/{id}", cancellationToken);

        return await response.ToResultFromJsonAsync<Order>(cancellationToken: cancellationToken);
    }
}
```

| Overload | Options |
| --- | --- |
| `AddMapleResult()` | `MapleResultHttpClientOptions.Default` |
| `AddMapleResult(Action<MapleResultHttpClientOptions> configure)` | New options that the function sets. |
| `AddMapleResult(Func<IServiceProvider, MapleResultHttpClientOptions> createOptions)` | The options that the function returns, e.g., built from other services; an instance can be shared with other clients. `null` throws an `InvalidOperationException` when a client is created. |

The options of a registration are created once for each service provider, when the first client is created, and are made read-only. `IHttpClientFactory` creates the handlers of a client again when their lifetime ends; each of them gets the same options.

A request that already has options under `RequestOptionsKey` keeps them, so a caller can still change the options of one request, and an `options` argument of the method wins over both.

### The defaults of every client
`AddMapleResult` in `ConfigureHttpClientDefaults` gives every client the same options, and a client that needs others calls it again. With more than one `AddMapleResult` for a client, the last one wins: the configuration of the defaults runs first, and the handler of a later call replaces the one of an earlier call, so a client has one handler, where the last call adds it among the handlers of the client.

A function that sets the options starts from a copy of the options of the earlier call, so the client sets only what differs:

```csharp
services.ConfigureHttpClientDefaults(builder => builder.AddMapleResult(options =>
{
    options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.MapStatus = statusCode => statusCode == HttpStatusCode.UnprocessableContent
        ? ErrorCategory.Validation
        : null;

    options.MetadataFromHeaders.Add("requestId", "X-Request-ID");
}));

services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options =>
    {
        var mapStatusOfTheDefaults = options.MapStatus;
        options.MapStatus = statusCode => statusCode == HttpStatusCode.NotFound
            ? ErrorCategory.Failure
            : mapStatusOfTheDefaults?.Invoke(statusCode);
        options.MetadataFromBody.Add("orderId");
    });
```

`OrdersClient` maps a 404 to `Failure` and a 422 to `Validation`, as the defaults do, and keeps their naming policy and their header. Every other client has the options of the defaults, which the function of a client does not change.

* **A setting** replaces the one of the defaults. **A function** of the defaults (`MapStatus`, `MapBaseUri`, `ConfigureError`) runs only if the new one calls it, as above.
* **The collections** (`ExtensionsFromBody`, `MetadataFromBody`, `MetadataFromHeaders`, `RateLimitResets`, `RateLimitResetStatusCodes`) keep the entries of the defaults, and the function adds to them, or removes entries with `Remove` and `Clear`, e.g., `options.MetadataFromHeaders.Remove("requestId")`. To change an entry, remove it and add it again; it is the last one then. A function of `MetadataFromBody` has no name, so only `Clear` removes it.
* **To start again** without the options of the defaults, use `AddMapleResult()` or a function that returns the options: they replace those of the defaults as a whole.
* **The `JsonSerializerOptions`** of the defaults are read-only: assign new ones to change them, e.g., `new JsonSerializerOptions(options.JsonSerializerOptions) { … }`.

## Asking for problem details
Some servers choose the format of an error by the `Accept` header of the request. `HttpClient` sends no `Accept` unless the application sets one, and the handler of `AddMapleResult` does not add it. For a client of a *JSON* API, set it where the client is registered, with the constants of `MediaTypeNames`:

```csharp
using System.Net.Http.Headers;
using System.Net.Mime;

services.AddHttpClient<OrdersClient>(client =>
    {
        client.BaseAddress = new Uri("https://orders.example.com");
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(MediaTypeNames.Application.Json));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(MediaTypeNames.Application.ProblemJson));
    })
    .AddMapleResult();
```

This sends `Accept: application/json, application/problem+json`. Keep `application/json` first: some servers look only at the first type, and one that checks `Accept` strictly answers a request for `application/problem+json` alone with a 406, also when it would succeed.

> [!WARNING]
> Without `Accept`, a server can answer a request that is not signed in with a redirect to its login page instead of a 401 (e.g., Laravel by default). `HttpClient` follows the redirect, the page is a 200, and `ToResultAsync()` returns a **success**. With `application/json` first, such a server returns the 401.

A request with an `Accept` of its own does not get the one of the client, so a request for another type (e.g., a download) names both, the problem details with a low quality value:

```csharp
using var request = new HttpRequestMessage(HttpMethod.Get, $"orders/{id}/invoice");
request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(MediaTypeNames.Application.Pdf));
request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(MediaTypeNames.Application.ProblemJson, 0.1));
```

With `application/pdf` alone, the exception handler and the status code pages of ASP.NET Core write no problem details for an endpoint of a minimal API, so the error has only what the status code gives.

## Forwarding headers
The handler of `AddMapleResult` adds no header to a request. To copy headers from the request that a service received to the requests that it sends (e.g., a correlation identifier), use [Microsoft.AspNetCore.HeaderPropagation](https://www.nuget.org/packages/Microsoft.AspNetCore.HeaderPropagation) on the same client:

```csharp
services.AddHeaderPropagation(options => options.Headers.Add("X-Correlation-ID"));

services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddHeaderPropagation()
    .AddMapleResult();

// in the request pipeline of the application:
app.UseHeaderPropagation();
```

It works only inside an ASP.NET Core request. Do not forward `traceparent`, `tracestate` or `baggage` with it: `HttpClient` sends them itself.

To store a header of a *response* with the error (e.g., the identifier that the server gave the request), see [Headers of the response](mapping-responses.md#headers-of-the-response).

## The clock
A delay of the retry hint (e.g., `Retry-After: 120` or `retry-after-ms: 1500`) counts from the moment the response was received (*RFC 9110*, section 10.2.3), so the retry hint stores that moment plus the delay; see [Retry Hint](retry-hint.md). A date of `Retry-After` minus the `Date` header of the response counts from the same moment; see [A date and the clock of the server](retry-hint.md#a-date-and-the-clock-of-the-server). The clock that gives the moment is:

1. `MapleResultHttpClientOptions.TimeProvider` of the options (for the handler of `AddMapleResult`, those of the request);
1. else, for a client with `AddMapleResult`, the `TimeProvider` registered in the service provider;
1. else `TimeProvider.System`.

The handler of `AddMapleResult` reads the clock when the response arrives, which is earlier than the call of the method that maps it. Without the handler, the method reads the clock once, before it reads the content, so the time of reading the body is not added to the wait. The clock is read only for a delay and for a date that is corrected with `Date`: a date without the correction needs none.

In tests, register a fake clock (e.g., `FakeTimeProvider` of *Microsoft.Extensions.TimeProvider.Testing*) or set it on the options:

```csharp
services.AddSingleton<TimeProvider>(fakeTimeProvider);
services.AddHttpClient("orders").AddMapleResult();
```
