# Mapping Responses

How `ToResultAsync`, `ToResultFromJsonAsync` and `ToResultFromJsonOrDefaultAsync` turn an `HttpResponseMessage` into a `Result` or a `Result<T>`: the value of a successful response, the error of an error response, the problem details body (*RFC 9457*) that it reads, and what every error gets from the response. The rules follow *Reading problem details* of the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#reading-problem-details) of the core, so an error written by `Maple.Result.Extensions.AspNetCore` comes back equal, with the members that the options name.

## Contents
* [The methods](#the-methods)
* [A successful response](#a-successful-response)
* [An absent value](#an-absent-value)
* [An error response](#an-error-response)
* [The category of a status code](#the-category-of-a-status-code)
* [Problem details](#problem-details)
* [The base of a relative URI](#the-base-of-a-relative-uri)
* [The errors of ASP.NET Core](#the-errors-of-aspnet-core)
* [Problem details of a success](#problem-details-of-a-success)
* [Members of the body](#members-of-the-body)
* [The length of a text](#the-length-of-a-text)
* [The length of the pointers](#the-length-of-the-pointers)
* [The size of an error body](#the-size-of-an-error-body)
* [What every error gets](#what-every-error-gets)
* [Headers of the response](#headers-of-the-response)
* [The errors of this package](#the-errors-of-this-package)
* [The extension items](#the-extension-items)
* [Exceptions](#exceptions)
* [The response and its content](#the-response-and-its-content)

## The methods
The methods are extension methods of `HttpResponseMessage`, in the namespace `Maple.Results.Extensions.HttpClient`. They map a response that you already have: they do not send a request, and they do not dispose the response. The methods with a value say the format of the value in their name: `FromJson`.

| Call | Success status code | Other status code |
| --- | --- | --- |
| `ToResultAsync()` | `Result.Success()` | the error of the status code, read from a problem details body |
| `ToResultFromJsonAsync<T>()` | the content read as `T` | the same |
| `ToResultAsync<TError>(mapError)` | `Result.Success()` | the error that `mapError` builds from the body read as `TError` |
| `ToResultFromJsonAsync<T, TError>(mapError)` | the content read as `T` | the same |
| `ToResultFromJsonOrDefaultAsync<T>()` | the content read as `T`, or the default value of `T` when there is none | the error of the status code, read from a problem details body |
| `ToResultFromJsonOrDefaultAsync<T, TError>(mapError)` | the same | the error that `mapError` builds from the body read as `TError` |

Every overload takes optional `MapleResultHttpClientOptions` (in the namespace `Maple.Results.Extensions.HttpClient.Options`) and a `CancellationToken`; see [Options and Dependency Injection](options-and-dependency-injection.md). The `mapError` functions are described in [Custom Error Bodies](custom-error-bodies.md).

The same overloads exist for the task of a request (`await httpClient.GetAsync(…).ToResultAsync()`): they also map a failure without a response (no connection, the timeout of the client), and dispose the response; see [Requests Without a Response](requests-without-a-response.md).

```csharp
using Maple.Results;
using Maple.Results.Extensions.HttpClient;

using var response = await httpClient.GetAsync($"orders/{id}", cancellationToken);
var result = await response.ToResultFromJsonAsync<Order>(cancellationToken: cancellationToken);

if (result.TryGetValue(out var order, out var error))
    Console.WriteLine($"Order {order.Id}");
else
    Console.WriteLine($"{error.Category}: {error.Title}");
```

## A successful response
A status code from 200 to 299 is a success.

* `ToResultAsync()` returns `Result.Success()` and does not read the content.
* `ToResultFromJsonAsync<T>()` reads the content as *JSON* with `MapleResultHttpClientOptions.JsonSerializerOptions` (`JsonSerializerOptions.Web` by default), whatever its media type (e.g., `text/plain`), and whatever `T` is: a `string` is a *JSON* string (e.g., `"abc"`), and text that is not *JSON* is not a value. A *JSON* text may be any value, so `42` alone is an `int`. To read plain text, map the status with `ToResultAsync()` and read the content yourself; see [The content of a success is always read as JSON](../design-decisions.md#the-content-of-a-success-is-always-read-as-json).

A successful result always has a value. When the response has no content, or its content is the *JSON* value `null` or cannot be read as a `T`, the result is the error [`InvalidSuccessContent`](#the-errors-of-this-package) of the category `Critical`. For an endpoint that may answer without a value, see [An absent value](#an-absent-value).

A success with the media type `application/problem+json` is an error instead, unless `MapSuccessProblemDetailsAsError` is `false`; see [Problem details of a success](#problem-details-of-a-success).

## An absent value
Some endpoints answer “there is none” with a success: a `204 No Content`, or a `200` with the *JSON* value `null`. `ToResultFromJsonAsync<T>` reads such a response as the error `InvalidSuccessContent`, as its successful result always has a value. `ToResultFromJsonOrDefaultAsync<T>` reads it as a success with the default value of `T`, and returns a `Result<T?>`:

```csharp
// GET /orders/42/shipment: 200 with the shipment, or 204 when the order has not shipped yet.
using var response = await httpClient.GetAsync($"orders/{id}/shipment", cancellationToken);
var result = await response.ToResultFromJsonOrDefaultAsync<Shipment>(cancellationToken: cancellationToken);

if (result.TryGetValue(out var shipment, out var error))
    Console.WriteLine(shipment is null ? "Not shipped yet" : $"Shipped on {shipment.Date}");
else
    Console.WriteLine($"{error.Category}: {error.Title}");
```

A response without a value is:

* a `204 No Content` or a `205 Reset Content`, whose content is not read (*RFC 9110*, sections 15.3.5 and 15.3.6);
* content without bytes: `Content-Length: 0`, or streamed content (e.g., chunked) that ends at once;
* the *JSON* value `null`.

Content that is not a `T` is still the error `InvalidSuccessContent`, e.g., only white space or the HTML page of a proxy: something was sent, and it is not a value. Everything else is as for `ToResultFromJsonAsync<T>`: the overloads with a `mapError` function, the overloads for the task of a request, the error of an error response, and [problem details of a success](#problem-details-of-a-success), which are an error.

**Value types.** An absent value is the default value of `T`, as with `FirstOrDefault` of LINQ. For a value type, that default is not `null`: for an `int`, it is `0`, so a `204` and a body of `0` give the same result. Read an `int?` to tell them apart. The *JSON* value `null` cannot be read as an `int` at all, so it is an error for an `int`:

| Response | `ToResultFromJsonOrDefaultAsync<int>()` | `ToResultFromJsonOrDefaultAsync<int?>()` |
| --- | --- | --- |
| A `204`, or no content | `0` | `null` |
| The *JSON* value `0` | `0` | `0` |
| The *JSON* value `null` | the error `InvalidSuccessContent` | `null` |

**A 404 is an error.** A `404` can come from a proxy, a wrong base address or a route that does not exist, and reading it as “none” would hide such a mistake. For an endpoint that answers “none” with a `404`, turn its own `404` into a success with `Else` of the core, e.g., by the problem type that it sends:

```csharp
private static readonly ErrorUri OrderNotFound = ErrorUri.Locator("https://api.example.com/problems/order-not-found");

var result = await response.ToResultFromJsonOrDefaultAsync<Order>(cancellationToken: cancellationToken);
var order = result.Else(error => error.TypeUri == OrderNotFound
    ? Result<Order?>.FromValue(null)
    : result);
```

## An error response
Any other status code (1xx, 3xx, 4xx, 5xx, and an invalid code outside 100–599) is an error. Before its body is read, the error of the status code is:

* **Category:** the one of the status code; see [The category of a status code](#the-category-of-a-status-code).
* **Type:** `about:blank` (`ErrorUri.None`).
* **Title:** the phrase of the status code, e.g., “Not Found” for 404, from *RFC 9110* and the HTTP status code registry. A status code that is not registered has “Unknown Error”. The reason phrase of the response is never used: HTTP/2 and HTTP/3 have none, and a server can send any text.

The overloads without a `mapError` function then read a problem details body into this error; the others pass the body to the function. A body over `MaxErrorContentSize` is not read ([The size of an error body](#the-size-of-an-error-body)).

## The category of a status code
The status code of the response decides the category; the `status` member of a problem details body is not read (it is advisory, *RFC 9457*, section 3.1.2). The exception is [problem details of a success](#problem-details-of-a-success), whose `status` member maps instead.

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

This is the mapping of the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#category-and-status) of the core, and `MapleResultHttpClientOptions.GetDefaultCategory(statusCode)` returns it. A server error is never `Failure`, which is an expected error. A code outside 100–599 is invalid, and a client processes it as a 5xx (*RFC 9110*, section 15): implementations use 600–999 for statuses that are not HTTP ones, e.g., the errors of a library.

Many APIs send a 422 for input that is not valid; see [A 422: `Failure` or `Validation`](#a-422-failure-or-validation) to read it as `Validation`.

To read some status codes differently, set `MapStatus`. It names only the codes that it changes; for the others it returns `null`, and the default mapping decides:

```csharp
var options = new MapleResultHttpClientOptions
{
    // This API answers 404 for a search without matches, which is not an error of the caller.
    MapStatus = statusCode => statusCode == HttpStatusCode.NotFound
        ? ErrorCategory.Failure
        : null
};
```

`MapStatus` is not called for a success status code (it gets the `status` member of [problem details of a success](#problem-details-of-a-success) instead), and a value that is not a defined category throws an `InvalidOperationException`.

### A 422: `Failure` or `Validation`
A 422 is `Failure` by default, the expected error of the domain: the [table of the core](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#category-and-status) writes a `Failure` as a 422, so an error that a service passes on comes back with its category. Many APIs send a 422 for input that is not valid, though, and for them `Validation` is the right category. The status code alone cannot tell the two apart: a 422 is content that the server understands “but was unable to process” (*RFC 9110*, section 15.5.21), which is input that is not valid for some APIs, and a rule that rejected a valid request for others (e.g., a patch that would make the resource invalid, *RFC 5789*, section 2.2). The caller knows its API, so it chooses:

| A 422 of the API | Recipe |
| --- | --- |
| Always means input that is not valid | `MapStatus` |
| Depends on the body, which is problem details | `ConfigureError` |
| Depends on the body, which has a shape of the API | A `mapError` function |

The options belong to a client, so set the rule once for the API that needs it, with `AddMapleResult` (see [Options and Dependency Injection](options-and-dependency-injection.md)); the other clients keep the default.

**Every 422 means the same: `MapStatus`.** The body is still read as problem details, so the error keeps its title and its error details:

```csharp
var options = new MapleResultHttpClientOptions
{
    MapStatus = statusCode => statusCode == HttpStatusCode.UnprocessableContent
        ? ErrorCategory.Validation
        : null
};
```

**It depends on the problem details: `ConfigureError`.** It runs after the reader, and `WithCategory` replaces the category of the status code. The builder has no getters, so it cannot see the error that was read: the function parses `context.Content` again. Here, a 422 with an `errors` member is `Validation`, and any other 422 stays `Failure`:

```csharp
var options = new MapleResultHttpClientOptions
{
    ConfigureError = (context, builder) =>
    {
        if (context.StatusCode == HttpStatusCode.UnprocessableContent
            && HasErrors(context.Content))
        {
            builder.WithCategory(ErrorCategory.Validation);
        }
    }
};

// The errors of RFC 9457 are an array, and those of ValidationProblemDetails of ASP.NET Core are an object.
static bool HasErrors(string content)
{
    try
    {
        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        return root.ValueKind == JsonValueKind.Object
               && root.TryGetProperty("errors", out var errors)
               && errors.ValueKind is JsonValueKind.Array or JsonValueKind.Object;
    }
    catch (JsonException)
    {
        return false;
    }
}
```

* **An API with problem types of its own** is checked in the same way, by its `type` member.
* **`ConfigureError` runs for every error,** so the status code is checked first. A body that is not *JSON* (e.g., the HTML page of a proxy), an empty one and one longer than `MaxErrorContentSize` throw a `JsonException`, and the error stays `Failure`.
* **For [problem details of a success](#problem-details-of-a-success)** with `"status": 422`, `context.StatusCode` is the success status code, so this function leaves them `Failure`. Check `context.ProblemStatusCode` too, or use `MapStatus`, which gets the `status` of the body.

**It depends on a body of the API: a `mapError` function.** The function replaces the reader of problem details, so use it only for an API that does not send them ([Custom Error Bodies](custom-error-bodies.md)). Add the rule to the function that reads the body of the API:

```csharp
var result = await response.ToResultFromJsonAsync<Order, ApiError>((body, _, builder) =>
{
    // This API answers a 422 with the code "invalid_input" for input that is not valid.
    if (body?.Code == "invalid_input")
        builder.WithCategory(ErrorCategory.Validation);
}, cancellationToken: cancellationToken);
```

**Other status codes.** The same recipes work for any status code that the table gives to `Failure` and that an API means otherwise, e.g., a 402 as `PermissionDenied`, or a 405 or a 415 as `Critical`, as they show a bug of the client. One `MapStatus` names several with a `switch`:

```csharp
var options = new MapleResultHttpClientOptions
{
    MapStatus = statusCode => statusCode switch
    {
        HttpStatusCode.PaymentRequired => ErrorCategory.PermissionDenied,
        HttpStatusCode.MethodNotAllowed or HttpStatusCode.UnsupportedMediaType => ErrorCategory.Critical,
        HttpStatusCode.UnprocessableContent => ErrorCategory.Validation,
        _ => null
    }
};
```

## Problem details
The overloads without a `mapError` function read the body as problem details when its media type is `application/json` or has the `+json` suffix (e.g., `application/problem+json`), or when the response has no `Content-Type` and the body is a *JSON* object. Any other body (e.g., the HTML page of a proxy) is not read, and it is never used as the title.

```http
HTTP/1.1 403 Forbidden
Content-Type: application/problem+json

{
  "type": "https://example.com/probs/out-of-credit",
  "title": "You do not have enough credit.",
  "status": 403,
  "detail": "Your current balance is 30, but that costs 50.",
  "instance": "/account/12345/msgs/abc",
  "balance": 30
}
```

This response gives an error of the category `PermissionDenied` (from 403), with the type, title, detail and instance of the body. `error.TryGetHttpStatusCode(…)` gives the 403. `balance` (30) is kept once the options name it ([Members of the body](#members-of-the-body)).

Each member replaces a part of the error of the status code; a member that is missing, blank or of the wrong type leaves that part as it is:

| Member | Read as |
| --- | --- |
| `type`, `instance` | An `ErrorUri` (`ErrorUri.TryParse`). A relative reference that does not start with `/` (e.g., `out-of-credit`) is resolved against the *URI* of the request (*RFC 3986*, section 5; [below](#the-base-of-a-relative-uri)). A missing or invalid `type` is `about:blank`, and a missing or invalid `instance` is `null`. An `instance` of `about:blank` is `null` too, as `about:blank` has a meaning only as a type. |
| `title`, `detail` | As sent, cut to `MaxErrorTextLength` ([below](#the-length-of-a-text)). A missing or blank `title` keeps the phrase of the status code. |
| `status` | Not read: the status code of the response decides the category. Only for [problem details of a success](#problem-details-of-a-success) is it read. |
| `errors` | The error details: the array of *RFC 9457* (items with `pointer`, `detail` and `detailTemplated`), or the object of ASP.NET Core ([below](#the-errors-of-aspnet-core)). An item without a detail is dropped, and an invalid pointer is dropped from its item (*RFC 6901*, section 7), as is one over the total length of the pointers ([below](#the-length-of-the-pointers)). |
| `detailTemplated` | A `TemplatedMessage` from `templateId` and `params`. A template that the core rejects (e.g., a blank `templateId`) is dropped as a whole. |
| Any other member | Dropped, apart from `traceId`, the retry hint, and the members that the options name ([below](#members-of-the-body)). |

A member whose name could be taken for another one is dropped, whatever the options say: a standard member in another case (e.g., `Title`), a blank name, and a name with white space at an end. Of two members whose names differ only in case, the last one is read. A body that is not a *JSON* object, or that is not valid *JSON*, leaves the error of the status code: reading problem details never throws.

A text with the escape of a lone surrogate (e.g., `\ud800`) is valid *JSON* but not valid Unicode, so it counts as a value that is not valid: a `title` keeps the phrase of the status code, a `detail` is none, a message of `errors` or a parameter of a template is dropped, and so is any other member that has one at any depth. A member with such a name is ignored; the messages of such a key of `errors` are kept without a pointer. The rest of the body is read as usual, and `HttpErrorContext.Content` keeps the body as sent.

## The base of a relative URI
A relative `type` or `instance` (e.g., `out-of-credit` or `#7`) is resolved against the *URI* of the request, without its username, password and query, as these can be credentials. For a request to `https://api.example.com/orders/42?api_key=…`, `out-of-credit` is `https://api.example.com/orders/out-of-credit`. An absolute *URI* and a reference that starts with `/` are kept as sent.

So the host and the path of the request become a part of the error, which is logged and sent on. When they are not for others, `MapBaseUri` chooses another base. It gets the *URI* without the username, the password and the query:

```csharp
// The path of this API has a token: resolve against the root.
options.MapBaseUri = uri => new Uri(uri, "/");

// The host is internal: use the public address.
options.MapBaseUri = _ => new Uri("https://api.example.com/orders/");

// Use nothing of the request: a relative type is about:blank, and a relative instance is null.
options.MapBaseUri = _ => null;
```

With `null` or `about:blank` as the result, nothing is resolved, and a relative *URI* throws an `InvalidOperationException`. Any other absolute *URI* is accepted, but only one with a hierarchical path (e.g., `https:`) is a useful base. With one like `urn:` or `mailto:`, .NET puts the reference where it can, and the result is rarely a *URI* that means something:

| `MapBaseUri` returns | `"type": "out-of-credit"` | `"instance": "#7"` |
| --- | --- | --- |
| `https://api.example.com/orders/` | `https://api.example.com/orders/out-of-credit` | `https://api.example.com/orders/#7` |
| `null` or `about:blank` | `about:blank` | `null` |
| `urn:example:orders` | `about:blank` | `urn:example:orders#7` |
| `mailto:support@example.com` | `mailto:support@example.comout-of-credit` | `mailto:support@example.com#7` |

With the `urn:` base, `out-of-credit` gives `urn:out-of-credit`, which is not a valid *URN*, so the type is `about:blank`.

## The errors of ASP.NET Core
`ValidationProblemDetails` of ASP.NET Core writes `errors` as an object, with the names of the .NET properties as the keys:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Email": [ "The Email field is required." ],
    "Items[0].Quantity": [ "The field Quantity must be between 1 and 100." ]
  }
}
```

Each message is an error detail, and each key becomes a *JSON Pointer*, segment by segment: `Email` is `/Email`, and `Items[0].Quantity` is `/Items/0/Quantity`. The paths of the binding errors of *System.Text.Json* are read too (`$.items[0].name` is `/items/0/name`), and `$` or an empty key is the whole input (`""`). A single message instead of an array is read as well.

The keys keep their case by default. `MapleResultHttpClientOptions.ErrorKeyNamingPolicy` changes each name, never an index, e.g., to match the names of the *JSON* input:

```csharp
var options = new MapleResultHttpClientOptions { ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase };
// "Items[0].Quantity" → "/items/0/quantity"
```

The pointers of the `errors` array of *RFC 9457* are pointers already: they are never changed.

## Problem details of a success
Some servers and gateways answer a problem with a success status, e.g., for a partial success. Read as a success, the body would become a value that is usually empty, as the members of the problem are not those of a `T`, or the error `InvalidSuccessContent` when `T` has a `required` member: the problem would be lost. So such a response is an error by default:

```http
HTTP/1.1 200 OK
Content-Type: application/problem+json

{
  "type": "https://example.com/problems/out-of-stock",
  "title": "Out of stock",
  "status": 409,
  "detail": "Item 7 is not in stock."
}
```

This response gives an error of the category `Conflict` (from the `status` 409 of the body), with the type, title and detail of the body. Its `HttpResponseStatus` item has both status codes: `StatusCode` (200) and `ProblemStatusCode` (409). Every method maps it as an error response: the overloads without a `mapError` function read the problem details, and the others pass the body to the function.

* **The media type decides, and only it:** exactly `application/problem+json`, its case and its parameters ignored. `application/json` and the other `+json` types are those of a normal success body, which often has members named `title`, `status` or `type` (e.g., a task with a title and a status), so they stay a success, and so does a response without `Content-Type`. `ToResultAsync()` checks the header and reads the body only for this media type, up to `MaxErrorContentSize`.
* **The `status` member** plays the part of the status code of an error response when it is an error code (400 to 599): it gives the category (with `MapStatus`), the title of a body without one (e.g., “Conflict” for 409), and decides whether the retry hint of the headers (e.g., `Retry-After`) is read ([Retry Hint](retry-hint.md#which-responses)).
* **Without such a status** (none, a success or redirect code, a number outside 100–599, a fraction, a text), or when the body is not a *JSON* object or is longer than `MaxErrorContentSize`, the error has the category `Failure`, the title “The response reports a problem.” and no hint of the headers. The hint of the body (`retryAfter` and `retryable`) needs no such status, but a body that is not a *JSON* object or is too long gives none. The media type says that the body is a problem, so it is an error all the same.
* **The `HttpResponseStatus` item** has the success status code that was received (`StatusCode`), and the `status` of the body (`ProblemStatusCode`) whenever it is a status code from 100 to 599, also when it is not an error code: a `"status": 200` shows that the body contradicts itself.
* **The context** of a `mapError` function and of `ConfigureError` has both: `StatusCode` is the success status code (`context.Response.IsSuccessStatusCode` is `true`), and `ProblemStatusCode` the `status` of the body. `DefaultCategory` and `DefaultTitle` follow the `status` of the body.

An error response is not affected: its status code decides, and the `status` member of its body is neither used nor stored.

To let the status code alone decide, e.g., for a service that returns a problem document as the value of a success, set `MapSuccessProblemDetailsAsError` to `false`: such a response is then a success, and `ToResultFromJsonAsync<T>` reads its body as the value.

```csharp
var options = new MapleResultHttpClientOptions { MapSuccessProblemDetailsAsError = false };
```

## Members of the body
A member that is not a standard one is kept only in these cases:

| Member | Kept |
| --- | --- |
| `retryAfter`, `retryable` | As the items `RetryAfter` and `Retryable`, on every status code and whatever the options say; see [Retry Hint](retry-hint.md#which-responses). |
| `traceId` | Always. ASP.NET Core adds it to its problem details: the identifier of the trace finds the request in the logs of the other service. |
| A member of `MapleResultHttpClientOptions.ExtensionsFromBody` | As an extension item: an object of a type of its own ([below](#members-as-extension-items)). None by default. |
| A member that `MapleResultHttpClientOptions.MetadataFromBody` accepts | As metadata of the error ([below](#members-as-metadata)). None by default. |
| Any other member | Never: it is dropped. |

The body of another service is not trusted, and what an error holds goes wherever the error goes: into the logs, and into the problem details that a service writes when it passes the error on. A member that nobody asked for may carry what its service should have kept to itself. E.g., the developer exception page of ASP.NET Core, in the `Development` environment, answers with a member `exception` that has the stack trace and every header of the request, the `Authorization` and the `Cookie` of the caller included.

What this package stores about the call itself (the status code, the kind of a failure, the exception) is in [items of its own](#the-extension-items). A member named, e.g., `httpStatusCode` or `exceptionType` is a member like any other, and is never taken for them.

### Members as metadata
Name the members that you read, or give a function over the name:

```csharp
var options = new MapleResultHttpClientOptions();
options.MetadataFromBody.Add("balance", "accounts");
options.MetadataFromBody.Add(name => name.StartsWith("x-", StringComparison.Ordinal));

var result = await response.ToResultAsync(options, cancellationToken);
if (result.TryGetError(out var error)
    && error.TryGetMetadata<int>("balance", out var balance))
{
    Console.WriteLine($"The balance is {balance}.");
}
```

Such a member is a *raw member* of the error (`error.Extensions.RawMembers`): `GetMetadata()` and `TryGetMetadata<T>()` read it, and so does `TryGet<T>()` for a public item with that name. A text, a number, a `bool` and `null` are plain .NET values; `RawMembers` has an object or an array as a `JsonElement`, and `GetMetadata()` as a read-only dictionary or list.

To read a member as a type of your own, add its name with the type:

```csharp
public sealed record Address(string Street, string City);

options.MetadataFromBody.Add<Address>("address");

if (error.TryGetMetadata<Address>("address", out var address))
    Console.WriteLine(address.City);
```

The value is deserialized with `JsonSerializerOptions`, and is metadata of the error. A value that is not an `Address`, and `null`, stay a raw member, as if only the name had been added.

| Rule | What it means |
| --- | --- |
| Any entry | A member is kept when any entry accepts it, whatever the order of the entries. A name with a type wins over the others. |
| A name | Matches the member in any case; the error keeps the spelling of the body. A member keeps its name as the key. |
| A function | Gets the name of the member as the body spells it, never its value, and only for a member that no other rule above decides. An exception that it throws is not caught. |
| Every member | `Add(_ => true)`, e.g., for a service of your own whose errors you read in full. Only the retry hint keeps its rule. |
| The value | Its texts are cut ([below](#the-length-of-a-text)). |

`Add` checks a name when the application starts, not when a response is mapped. It throws an `ArgumentException` for a blank name, a name with white space at an end and a standard member (e.g., `title`), and for a name that has a type already. The entries become read-only with their options; for a client of `IHttpClientFactory`, add them in `AddMapleResult`:

```csharp
services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options => options.MetadataFromBody.Add("orderId"));
```

### Members as extension items
An [extension item](https://github.com/TomMaple/Maple.Result/blob/main/docs/guides/errors.md#extension-items) of the core is an object of a type of its own in an error: the code reads it by its type, without a key. `ExtensionsFromBody` names the members that become one:

```csharp
var options = new MapleResultHttpClientOptions();
options.ExtensionsFromBody.Add<QuotaDetails>();       // the item says its name, "quota"
options.ExtensionsFromBody.Add<BillingPlan>("plan");  // the name, deserialized
options.ExtensionsFromBody.Add("region", value => value.ValueKind == JsonValueKind.String  // the name, and a function
    ? new Region(value.GetString()!)
    : null);

var result = await response.ToResultAsync(options, cancellationToken);
if (result.TryGetError(out var error)
    && error.TryGet<QuotaDetails>(out var quota))
{
    Console.WriteLine($"{quota.Remaining} of {quota.Limit} left");
}
```

| Method | For | How the value is read |
| --- | --- | --- |
| `Add<T>()` | A public item (`IPublicErrorExtension<T>`) | From the member with its `MemberName`, with its own `TryReadValue`. |
| `Add<T>(memberName)` | Any item (`IErrorExtension<T>`) | Deserialized with `JsonSerializerOptions`; a Native AOT application names `T` in its source-generated context. |
| `Add<T>(memberName, map)` | Any item | With the function, which gets the value as a `JsonElement` and returns the item, or `null` when the value is not one. The value comes from another service, so check its kind first. |

* **A member becomes the item only:** `MetadataFromBody` is not asked about it, so it is not metadata too.
* **A value that cannot be read** (e.g., a text where the item expects an object) stays a raw member of the error, and nothing throws. An exception of the function, or of `TryReadValue`, is not caught.
* **An internal item** (an `IErrorExtension<T>` that is not public) is not written into a response when a service passes the error on; a public one is.
* **`Add` throws an `ArgumentException`** for the names that `MetadataFromBody` refuses, for a name that is added twice, and for the item `Metadata`, which is not one member.

A public item needs no entry when `MetadataFromBody` accepts the member: `error.TryGet<T>()` reads it from the raw member when it is asked for. With the entry, the item is there from the start, and only the item.

A member that needs more (e.g., another key) is read in `ConfigureError` from `context.Content`, the text of the body.

## The length of a text
Every text of an error body that becomes a part of the error is cut to `MapleResultHttpClientOptions.MaxErrorTextLength` characters, 2048 by default: the `title`, the `detail`, the detail of each item of `errors`, the parameters of a template, and every text inside another member that is kept (e.g., `traceId`, or a text in an object that the options name), at any depth.

* A cut does not split a surrogate pair, and the white space that it leaves at the end is trimmed. A `title` or a `detail` that is blank after the cut counts as missing.
* A text that is not cut is kept as sent, with its white space and its control characters (e.g., a line break in a detail). In a log of plain text, a line break can make one entry look like two; see [Errors of other services](https://github.com/TomMaple/Maple.Result/blob/main/docs/guides/errors.md#errors-of-other-services) in the guides of the core for what to do.
* Not cut: the identifiers (`type`, `instance`, a pointer, which has [a limit of another kind](#the-length-of-the-pointers), the identifier of a template, the names of members), the text of the body in `HttpErrorContext.Content`, and the value of a successful response.

`null` turns the limit off:

```csharp
var options = new MapleResultHttpClientOptions { MaxErrorTextLength = null };
```

## The length of the pointers
The `errors` object of ASP.NET Core has a key once for all its messages, and each message becomes an error detail with the pointer of the key. A small body with a long key and many messages would make an error that is many times larger, e.g., in a log. So the pointers of the error details of one body have a total length of up to `MapleResultHttpClientOptions.MaxErrorPointersLength` characters, 1 048 576 by default, which an ordinary response does not reach: with a pointer of 100 characters, it takes more than 10,000 messages.

* An error detail whose pointer does not fit is kept without it (`PropertyPointer` is `null`). A pointer is never cut, as a part of it would point to something else.
* The pointers are counted in the order of the body, also those of the array of *RFC 9457*. A shorter pointer after one that did not fit is kept when it fits.

`null` turns the limit off; use it only for a service that you trust:

```csharp
var options = new MapleResultHttpClientOptions { MaxErrorPointersLength = null };
```

## The size of an error body
The body of an error is read up to `MapleResultHttpClientOptions.MaxErrorContentSize` bytes, 1 MiB (1 048 576) by default: the body of another service is not trusted, and a proxy can answer with a large HTML page. A longer body is not parsed, as a part of a body is not the body:

* the error is the one of the status code ([An error response](#an-error-response)), with its `HttpResponseStatus` item;
* the headers are still read: the [retry hint](retry-hint.md) and the entries of `MetadataFromHeaders`;
* a `mapError` function gets `null` (the default value of a value type) for the body, and `ConfigureError` runs;
* `HttpErrorContext.IsContentTruncated` is `true`, and `HttpErrorContext.Content` holds the start of the body, without a character that the limit splits, e.g., for a log.

The bytes are counted as the stream of the content gives them: after a decompression of the handler (`AutomaticDecompression`), before the character set is decoded. The read stops one byte after the limit; `Content-Length` is not used, as it can be missing or wrong. The body of a success has no limit of this package ([#102](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/102)).

`null` turns the limit off:

```csharp
var options = new MapleResultHttpClientOptions { MaxErrorContentSize = null };
```

### The limit of HttpClient
`HttpClient` has a limit of its own, `MaxResponseContentBufferSize`, 2 GB by default (`int.MaxValue`). The two work at different points:

| | `HttpClient.MaxResponseContentBufferSize` | `MaxErrorContentSize` |
| --- | --- | --- |
| Bodies | Errors and successes | Errors |
| When | While `HttpClient` buffers the body: with `HttpCompletionOption.ResponseContentRead`, the default | While the package reads the body, also with `ResponseHeadersRead` |
| Over the limit | The task of the request fails with an `HttpRequestException` (`ConfigurationLimitExceeded`) before there is a response, so the status code is lost; with the [task overloads](requests-without-a-response.md) it is `RequestFailed`, not retryable | The error of the status code, without the body |
| Default | 2 GB | 1 MiB |

With `ResponseContentRead`, the body is in memory before the response is mapped: `MaxResponseContentBufferSize` bounds that copy, and `MaxErrorContentSize` keeps what is made of it small (the text, the parsed document, the members of the error). Set the limit of the client to bound the bodies of successes too:

```csharp
services.AddHttpClient<OrdersClient>(client => client.MaxResponseContentBufferSize = 10 * 1024 * 1024)
    .AddMapleResult();
```

With `ResponseHeadersRead`, the limit of the client does not apply, and `MaxErrorContentSize` stops the read itself. The rest of a body that was not read to its end is drained when the response is disposed, up to `SocketsHttpHandler.MaxResponseDrainSize` (1 MiB, within `ResponseDrainTimeout`, 2 seconds), so that the connection can be used again; a longer rest closes it.

## What every error gets
After the body was mapped (by the problem details reader or by a `mapError` function), every error gets what the package knows about the response. It replaces what the function set, and a body cannot change it:

| What | Value | Read with |
| --- | --- | --- |
| `HttpResponseStatus` item | `StatusCode`, the status code of the response, and `ProblemStatusCode`, the `status` member of [problem details of a success](#problem-details-of-a-success) when it is from 100 to 599; otherwise `null`. | `error.TryGetHttpStatusCode(out var statusCode)`, or `error.TryGet<HttpResponseStatus>(out var responseStatus)` for both |
| `RetryAfter` item (*Resilience abstractions*) | The retry hint of the headers `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After` on every 4xx and 5xx, or of a reset of `RateLimitResets` on the status codes of `RateLimitResetStatusCodes`; for problem details of a success, the `status` member counts. | `error.TryGet<RetryAfter>(out var retryAfter)` |
| Metadata with the keys of `MetadataFromHeaders` | The headers of the response that the options name, each a `string`; none by default. | `error.TryGetMetadata<string>(key, out var value)` |

The retry hint is described in [Retry Hint](retry-hint.md), and the headers that the options name in [Headers of the response](#headers-of-the-response); [Response Headers](response-headers.md) lists the headers that are read by default. Then `MapleResultHttpClientOptions.ConfigureError` runs, last, so what it sets is kept. It runs for every error that `ToResultAsync` returns, also for the errors of this package.

Nothing about the request is stored: not its method, not its *URI* (only a relative `type` or `instance` is [resolved against it](#the-base-of-a-relative-uri)) and none of its headers. An application that wants the method next to the error adds it in `ConfigureError`:

```csharp
var options = new MapleResultHttpClientOptions
{
    ConfigureError = (context, builder) =>
    {
        var method = context.Response.RequestMessage?.Method;
        if (method is not null)
            builder.WithMetadata("httpMethod", method.Method);
    }
};
```

`IsRetryable` describes the error, not the operation: whether a request is safe to repeat is for the caller to know. With the method in the metadata, a caller can check both:

```csharp
// The idempotent methods of RFC 9110, section 9.2.2; a POST is repeated only when the service says that it can be.
var isIdempotent = error.TryGetMetadata<string>("httpMethod", out var method)
                   && method is "GET" or "HEAD" or "OPTIONS" or "TRACE" or "PUT" or "DELETE";

if (error.IsRetryable()
    && isIdempotent)
{
    // repeat the request
}
```

The request of a response is the last one that was sent: after a redirect of 301, 302 or 303, `HttpClient` has changed a `POST` to a `GET`.

### The URI of the request
`HttpErrorContext.RequestUri` is the whole *URI* of the request, with a username, a password and a query that can be credentials. Remove them before the *URI* becomes a part of the error, which is logged and sent on. `Uri` has no method for exactly that; these are the ways to leave parts out:

```csharp
var uri = new Uri("https://user:password@api.example.com/orders/42?api_key=secret");

// 1. Without the query and the fragment, as a string. The username and the password stay.
var leftPart = uri.GetLeftPart(UriPartial.Path);
// https://user:password@api.example.com/orders/42

// 2. Only the parts that are named, as a string.
var components = uri.GetComponents(UriComponents.SchemeAndServer | UriComponents.Path, UriFormat.UriEscaped);
// https://api.example.com/orders/42

// 3. Without the query, as a Uri. The username, the password and the fragment stay.
var withoutQuery = new UriBuilder(uri) { Query = string.Empty }.Uri;
// https://user:password@api.example.com/orders/42

// 4. Without the username, the password and the query, as a Uri. The fragment stays; clear Fragment too to remove it.
var withoutCredentials = new UriBuilder(uri) { UserName = string.Empty, Password = string.Empty, Query = string.Empty }.Uri;
// https://api.example.com/orders/42
```

For an error, use the second or the fourth. `GetComponents` throws an `InvalidOperationException` for a `Uri` that was created with `UriCreationOptions.DangerousDisablePathAndQueryCanonicalization`, and `UriBuilder` does not, so the fourth works for every request:

```csharp
var options = new MapleResultHttpClientOptions
{
    ConfigureError = (context, builder) =>
    {
        if (context.RequestUri is not { IsAbsoluteUri: true } requestUri)
            return;

        var uriBuilder = new UriBuilder(requestUri)
        {
            UserName = string.Empty,
            Password = string.Empty,
            Query = string.Empty
        };

        builder.WithMetadata("requestUri", uriBuilder.Uri.AbsoluteUri);
    }
};
```

The host and the path stay in all four. A secret in the path (e.g., a token) has to be removed by hand, or the *URI* left out.

## Headers of the response
The package reads a few headers on its own, e.g., `Retry-After` and `retry-after-ms` for the retry hint; [Response Headers](response-headers.md) lists them, with what they add and when. Any other header of the response is stored only when the options name it, as metadata. An entry of `MapleResultHttpClientOptions.MetadataFromHeaders` has the key of the metadata and the names of one or more headers:

```csharp
var options = new MapleResultHttpClientOptions();
options.MetadataFromHeaders.Add("requestId", "X-Request-ID", "Request-Id");
options.MetadataFromHeaders.Add("correlationId", "X-Correlation-ID", "Correlation-ID");
```

Each entry names a metadata key and the headers to read its value from, in this order:

* **`requestId`:** the value of the `X-Request-ID` header or, when that one is missing or empty, of the `Request-Id` header. It is the identifier that the server gave this single request.
* **`correlationId`:** the value of the `X-Correlation-ID` header or, when that one is missing or empty, of the `Correlation-ID` header. It is the identifier that all the calls of one operation share, passed on from service to service.

When the response has none of the headers of an entry, the error gets no metadata under that key.

Add the names that your services or a vendor use (e.g., `x-ms-request-id`, `x-amzn-RequestId`, `CF-Ray`). An identifier that your service sent or [forwarded](options-and-dependency-injection.md#forwarding-headers) is on the error only when the server returns it in a header of its response: the headers of the request are not read.

The error then has the value, e.g., for a log:

```csharp
if (error.TryGetMetadata<string>("requestId", out var requestId))
    logger.LogWarning("The order service failed (request {RequestId}).", requestId);
```

For a client of `IHttpClientFactory`, add the entries in `AddMapleResult`:

```csharp
services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options => options.MetadataFromHeaders.Add("requestId", "X-Request-ID", "Request-Id"));
```

| Rule | What it means |
| --- | --- |
| Which header | The first name of the entry, in its order, that has a value. A name ignores the case. It is looked up in the headers of the response and then in the headers of its content (where .NET keeps, e.g., `Allow` and `Content-Language`). Trailers and the headers of the request are not read. |
| The value is text | A `string`, never a number or a `bool`. The lines of a header that was sent several times are joined with a comma and a space (*RFC 9110*, section 5.3). |
| The value is not trusted | Control characters are removed, white space at both ends is trimmed, and the text is cut to `MaxHeaderMetadataLength` characters (1024 by default; `null` for no limit). A header without a value after that counts as missing. |
| The header wins over the body | An entry replaces a member of the body with the same name, in any case (one that the options name in `MetadataFromBody`). A header that is missing leaves the member of the body as it is. `ConfigureError` runs afterwards. |
| On every error | Also on the errors of this package, as the `HttpResponseStatus` item. |

`Add` checks an entry when the application starts, not when a response is mapped. It throws an `ArgumentException` for:

* **A header with credentials:** `Authorization`, `Proxy-Authorization`, `Cookie`, `Set-Cookie`, `Authentication-Info` and `Proxy-Authentication-Info`, in any case. The metadata of an error is logged, and it is written into problem details that other services read.
* **A name that is not a field name,** e.g., one with a space or a colon.
* **A key that is reserved:** a standard member of problem details (e.g., `title`), and the members of the retry hint, `retryAfter` and `retryable`, so that a header cannot pass for one.
* **A key that another entry has,** in any case: name all its headers in one entry.

A header whose value has to be parsed, or that matters only for some status codes, is read in `ConfigureError`, with `context.Response.Headers`.

There is no function over the names of the headers, as `MetadataFromBody` has for the members of the body: a response carries many headers that servers, proxies and CDNs add, tokens and session data travel in headers on purpose, and the name of a header is no metadata key (see [the design decision](../design-decisions.md#only-the-headers-that-the-options-name-are-stored)). Headers with a prefix (e.g., `x-ms-`) are read in `ConfigureError`, which puts the rule into code of the application:

```csharp
var options = new MapleResultHttpClientOptions
{
    ConfigureError = (context, builder) =>
    {
        foreach (var (name, values) in context.Response.Headers)
        {
            if (name.StartsWith("x-ms-", StringComparison.OrdinalIgnoreCase)
                && Truncate(string.Join(", ", values), 1024) is { } value)
            {
                builder.WithMetadata(name, value);
            }
        }
    }
};
```

`Truncate` is the helper of [Long texts](custom-error-bodies.md#long-texts). Unlike an entry of `MetadataFromHeaders`, the loop keeps control characters, and the key is the name of the header as the response spells it: in lower case over HTTP/2 and HTTP/3. It reads neither the headers of the content nor those of the request.

## The errors of this package
Two failures of the content have errors of their own, in `HttpClientErrors`; two more are for a request without a response (`RequestFailed` and `RequestTimedOut`, see [Requests Without a Response](requests-without-a-response.md)). Their types are *tag* URIs (*RFC 4151*) and a contract: they never change. Compare the type to recognise them:

```csharp
if (error.TypeUri == HttpClientErrors.UnreadableContent.Uri)
{
    // the connection dropped while the body was read: retry
}
```

| Error | When | Category | Extension items |
| --- | --- | --- | --- |
| `InvalidSuccessContent`: “The HTTP response content could not be deserialized.” | A success status code, but the content is empty, the *JSON* value `null`, or not a `T`; with `ToResultFromJsonOrDefaultAsync<T>`, only content that is not a `T`. | `Critical` | `ExceptionInfo` when deserialization threw |
| `UnreadableContent`: “The HTTP response content could not be read.” | The status code and the headers arrived, but reading the content failed (e.g., `HttpIOException` with `ResponseEnded` when the connection drops, or `InvalidDataException` when [a compressed body is corrupt](requests-without-a-response.md#a-compressed-body-that-is-corrupt)), for any status code. | `Unavailable` (transient) | `ExceptionInfo`, and `HttpRequestFailure` (e.g., `ResponseEnded`) |

**`InvalidSuccessContent` is `Critical`,** not `Failure`: a 2xx whose content is not a `T` means that the server broke the contract of its API, or that `T` is wrong. Neither is an expected error that the caller could fix, and a service that passes the error on answers with a 500, not with a 422 that blames its own client. It is not retryable in either category; compare the type to tell it from other errors.

**The detail is a fixed text** for each case, never the message of the exception:

| Case | Detail |
| --- | --- |
| No content | “The response has no content.” |
| The *JSON* value `null` | “The content of the response is the JSON value ‘null’.” |
| Content that is not a `T` | “The content is not valid JSON for the expected type (line 1, byte 21).”: the position where the reading stopped, counted from 1 |
| `UnreadableContent` | A text for its `HttpRequestError`, e.g., “The response ended before it was complete.” for `ResponseEnded`; none when the exception has no `HttpRequestError` |

The message of a `JsonException` names your .NET type (“…could not be converted to Acme.Internal.OrderDto…”) and can repeat a part of the content, and the message of an exception of `HttpClient` can name the host and the port. The detail travels: into the logs, and into the problem details of a service that passes the error on. To see the message while you debug, set `MapleResultHttpClientOptions.IncludeExceptionMessage`: the `ExceptionInfo` item of the errors of this package then has it as its `Message`. The item is not written into a response, but it is in the logs that write the items of an error.

## The extension items
What the package itself stores in an error, besides the members of the body, is in items with types of their own, so nothing in a body can be taken for it. The first three are in the namespace `Maple.Results.Extensions.HttpClient.ErrorExtensions`:

| Item | Holds | When |
| --- | --- | --- |
| [`HttpResponseStatus`](../Reference/ErrorExtensions/HttpResponseStatus/HttpResponseStatus.md) | The status code of the response, and the `status` of problem details of a success | On every error mapped from a response ([What every error gets](#what-every-error-gets)), and on the error of a status code without a response ([Requests Without a Response](requests-without-a-response.md#a-status-code-without-a-response)). |
| [`HttpRequestFailure`](../Reference/ErrorExtensions/HttpRequestFailure/HttpRequestFailure.md) | The `HttpRequestError` of .NET | On `UnreadableContent` ([The errors of this package](#the-errors-of-this-package)) and `RequestFailed` ([Requests Without a Response](requests-without-a-response.md#requestfailed)), unless it is `Unknown`. |
| [`ExceptionInfo`](../Reference/ErrorExtensions/ExceptionInfo/ExceptionInfo.md) | The type of an exception, and its message with `IncludeExceptionMessage` | On the errors of this package that come from an exception ([The errors of this package](#the-errors-of-this-package)). |
| [`RetryAfter`](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/RetryAfter/RetryAfter.md), [`Retryable`](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/Retryable/Retryable.md) (*Maple.Result.Extensions.Resilience.Abstractions*) | The retry hint | When the body has the member `retryAfter` or `retryable`; `RetryAfter` also from the headers, on every 4xx and 5xx ([Retry Hint](retry-hint.md)); `Retryable(false)` also on three kinds of `RequestFailed`. |

The first three are *internal* items: they describe a call of this service, so the packages that write a response never write them. Another .NET process that gets the error with a serializer of the family reads them back. `RetryAfter` and `Retryable` are public items, for whoever gets the response.

```csharp
using Maple.Results.Extensions.HttpClient.ErrorExtensions;

if (error.TryGet<HttpResponseStatus>(out var responseStatus))
    logger.LogWarning("The other service answered with {StatusCode}.", (int)responseStatus.StatusCode);

if (error.TryGetMetadata<string>("traceId", out var traceId))
    logger.LogWarning("The other service traced the request as {TraceId}.", traceId);
```

To send the status code of the other service to your own clients, add it as metadata in `ConfigureError`, under a key that you choose.

## Exceptions
Only a failure of the content becomes an error (see [The errors of this package](#the-errors-of-this-package)). These are not caught:

* `ArgumentNullException`: the response or a `mapError` function is `null`.
* `OperationCanceledException`: the `cancellationToken` was canceled; a cancellation is never turned into an error.
* `ObjectDisposedException`: the content has to be read and was disposed.
* `NotSupportedException`: the `JsonSerializerOptions` have no metadata of a type that has to be read (e.g., a source-generated context that does not name it), also one of `ExtensionsFromBody` or `MetadataFromBody`; see [Native AOT](../../README.md#native-aot).
* `InvalidOperationException`: a `mapError` function returned `null`, `MapStatus` returned a value that is not a category, `MapBaseUri` returned a relative *URI*, or the `JsonSerializerOptions` have no resolver where reflection-based serialization is disabled.
* An exception of a `mapError` function, of `MapStatus`, of `MapBaseUri`, of `ConfigureError`, of the naming policy, or of a function or an item of `ExtensionsFromBody` or `MetadataFromBody`.

A failure before there is a response (e.g., no connection, a timeout of `HttpClient`) stays the exception of `HttpClient` when a method is called on the response. Called on the task of the request, it becomes an error; see [Requests Without a Response](requests-without-a-response.md).

## The response and its content
The content is read once, from its stream: the body of an error up to `MaxErrorContentSize` ([The size of an error body](#the-size-of-an-error-body)), and a value to its end. Content that was buffered (the default of `HttpClient`) can be read again afterwards; content of a request sent with `HttpCompletionOption.ResponseHeadersRead` cannot. Inside a `mapError` function or `ConfigureError`, use `HttpErrorContext.Content` instead of reading the content again.

The content is read as `HttpContent.ReadAsStringAsync` reads it: in the character set that its `Content-Type` names, else in the one of a byte order mark, else as *UTF-8*, and without the byte order mark. A character set that the runtime does not know (e.g., `windows-1252` without its encoding provider) or does not support (`utf-7`) counts as none: `HttpContent.ReadAsStringAsync` would throw for it, which would turn the error page of a proxy into an exception.
