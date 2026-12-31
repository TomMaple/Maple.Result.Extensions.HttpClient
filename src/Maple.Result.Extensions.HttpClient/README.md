# Maple.Result.Extensions.HttpClient
Maps an `HttpResponseMessage` of `HttpClient` to a `Result` or a `Result<T>` of [Maple.Result](https://www.nuget.org/packages/Maple.Result): the value of a successful response, and an `Error` read from an **RFC 9457 problem details** body (or your own error body) for any other status code, with the category of its status code, the status code itself and the **retry hint** of its `Retry-After` header.

**Pre-release of 3.0**, for `Maple.Result` 3.0: the API may still change before 3.0.0. Version 3.0 is a rewrite; see the [migration guide](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/migration-v0.12-to-v3.md) to upgrade from 0.12.

* Problem details (RFC 9457) read into an `Error`, as the packages of the family write them; the `errors` object of ASP.NET Core is read too, and only the members that you name are kept, as metadata or as objects of your own types.
* The category from the status code (e.g., 404 → `NotFound`, 429 → `LimitExceeded`), and the phrase of the status code as the title.
* The retry hint of a `Retry-After` header (or of `retry-after-ms` and `x-ms-retry-after-ms`, in milliseconds), as the `RetryAfter` item of Maple.Result.Extensions.Resilience.Abstractions.
* The headers of the response that you name (e.g., a request identifier) as metadata of the error.
* Your own error bodies with one function and one context of the response.
* Options per call, per request or per client of `IHttpClientFactory` (`AddMapleResult`), read-only once used.
* Native AOT and trimming compatible.

## Installation
```shellscript
dotnet add package Maple.Result.Extensions.HttpClient --prerelease
```

It needs .NET 10 or later and `Maple.Result` 3.0.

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
`Truncate` keeps a text of the body within a length; see [Long texts](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/guides/custom-error-bodies.md#long-texts).

Set the options once for a client of `IHttpClientFactory`:
```csharp
services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase);
```

## Documentation
* [Mapping responses](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/guides/mapping-responses.md) — the value of a successful response, the error of an error response, and the problem details that it reads
* [Custom error bodies](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/guides/custom-error-bodies.md) — the two styles of a `mapError` function, `HttpErrorContext`, and the thread that the functions run on
* [Options and dependency injection](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/guides/options-and-dependency-injection.md) — `MapleResultHttpClientOptions` per call, per request or per client with `AddMapleResult`
* [Response headers](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/guides/response-headers.md) — the headers that are read by default, with what they add and when
* [Requests without a response](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/guides/requests-without-a-response.md) — the methods on the task of a request: no connection and the timeout of the client as errors
* [Retry hint](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/guides/retry-hint.md) — the `Retry-After` header as the retry hint of the error
* [Migrating from 0.12 to 3.0](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/migration-v0.12-to-v3.md) — every breaking change, and how to update your code
* [Design decisions](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/design-decisions.md) — what the package leaves out on purpose, and why
* [API reference](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/Reference/namespace.md)
* [Release notes](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/releases)

## Related packages
* [Maple.Result](https://www.nuget.org/packages/Maple.Result) — the *Result* pattern for .NET: `Result`, `Result<T>` and `Error`, which this package returns.
* [Maple.Result.Extensions.Resilience.Abstractions](https://www.nuget.org/packages/Maple.Result.Extensions.Resilience.Abstractions) — the retry hint, the items `RetryAfter` and `Retryable`, and `IsRetryable`, which reads them.
* [Maple.Result.Extensions.AspNetCore](https://www.nuget.org/packages/Maple.Result.Extensions.AspNetCore), [Maple.Result.Extensions.MinimalApi](https://www.nuget.org/packages/Maple.Result.Extensions.MinimalApi), [Maple.Result.Extensions.Functions.Worker](https://www.nuget.org/packages/Maple.Result.Extensions.Functions.Worker), [Maple.Result.Extensions.Functions.Worker.AspNetCore](https://www.nuget.org/packages/Maple.Result.Extensions.Functions.Worker.AspNetCore) — map a *Result* to an HTTP response with a problem details body, which this package reads back; their versions for 3.0 are in progress.

## License
[MIT](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/LICENSE)
