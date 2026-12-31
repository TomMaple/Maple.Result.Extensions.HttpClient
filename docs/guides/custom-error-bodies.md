# Custom Error Bodies

How to map an error body that is not problem details: the two styles of a `mapError` function, the context of the response that it gets, and the thread that it runs on.

## Contents
* [When to use a mapError function](#when-to-use-a-maperror-function)
* [Changing the builder](#changing-the-builder)
* [Returning the error](#returning-the-error)
* [Which style?](#which-style)
* [HttpErrorContext](#httperrorcontext)
* [A body that is not a TError](#a-body-that-is-not-a-terror)
* [Long texts](#long-texts)
* [After the function](#after-the-function)
* [Threads and the synchronization context](#threads-and-the-synchronization-context)

## When to use a mapError function
The overloads without a function read a problem details body (*RFC 9457*), the format of `Maple.Result.Extensions.AspNetCore` and of most ASP.NET Core APIs; see [Mapping Responses](mapping-responses.md#problem-details). An API that writes its errors in another shape needs a function that reads them:

```json
{ "code": "order.locked", "message": "The order is locked by another user." }
```

```csharp
public sealed record ApiError(string Code, string Message);
```

The body of an error response is read as a `TError` with `MapleResultHttpClientOptions.JsonSerializerOptions`, and passed to the function. The overloads with a function do not read problem details.

## Changing the builder
The function gets the body, the [context](#httperrorcontext) of the response, and an `ErrorBuilder` that already has the error of the status code: its category, the type `about:blank` and the phrase of the status code as its title. It changes what the body knows better:

```csharp
using Maple.Results;
using Maple.Results.Extensions.HttpClient;

var result = await response.ToResultFromJsonAsync<Order, ApiError>(
    (body, context, builder) =>
    {
        if (body is null)
            return;

        builder
            .WithDetail(Truncate(body.Message))
            .WithMetadata("code", Truncate(body.Code));
    },
    cancellationToken: cancellationToken);
```

For a 409 response with the body above, the error has the category `Conflict`, the title “Conflict”, the detail of the body, the metadata `code`, and the `HttpResponseStatus` item with the 409. `Truncate` keeps a text of the body within a length, and turns a blank one into `null`; see [Long texts](#long-texts). `ToResultAsync<TError>(…)` does the same for a response without a value (a `Result`).

## Returning the error
The other style returns the whole error. The function gets the body and the context, whose `DefaultCategory` and `DefaultTitle` are the category and the phrase of the status code:

```csharp
private static readonly ErrorUri OrderLocked = ErrorUri.Tag("tag:example.com,2026:errors:shop/orders/locked");

var result = await response.ToResultFromJsonAsync<Order, ApiError>(
    (body, context) => body?.Code == "order.locked"
        ? Error.Conflict(OrderLocked, "The order is locked.", Truncate(body.Message))
        : ErrorBuilder.Failure(ErrorUri.None, context.DefaultTitle)
            .WithCategory(context.DefaultCategory)
            .WithDetail(Truncate(body?.Message))
            .Build(),
    cancellationToken: cancellationToken);
```

The category of the result is the one of the returned error, which can differ from the one of the status code. A function that returns `null` throws an `InvalidOperationException`.

## Which style?
| | Changing the builder | Returning the error |
| --- | --- | --- |
| Signature | `Action<TError?, HttpErrorContext, ErrorBuilder>` | `Func<TError?, HttpErrorContext, Error>` |
| Starts from | the error of the status code | nothing: the function creates the error |
| Suits | a body that adds a detail, metadata or error details to what the status code says | a body whose code decides the type, the category and the title of the error, e.g., with errors defined as constants |

Both styles get the same context, and both errors get the same [items afterwards](#after-the-function).

## HttpErrorContext
| Member | What it holds |
| --- | --- |
| `Content` | The body as text, read once; also when it could not be read as a `TError`. Use it instead of reading the content of the response again. |
| `DefaultCategory` | The category of the status code (`MapStatus` or the default mapping). |
| `DefaultTitle` | The phrase of the status code (e.g., “Not Found”); “Unknown Error” for a code that is not registered. |
| `IsContentTruncated` | Whether the body is longer than `MaxErrorContentSize`, so that `Content` is only its start and the function gets `null` for the body. See [The size of an error body](mapping-responses.md#the-size-of-an-error-body). |
| `RequestUri` | The *URI* of the request, or `null`. It can hold credentials: see [The URI of the request](mapping-responses.md#the-uri-of-the-request) before you add it to an error. |
| `Response` | The response: its status code, headers, content headers and request. Its body has been read already. |
| `StatusCode` | The status code of the response. |

The same context is passed to `MapleResultHttpClientOptions.ConfigureError`.

## A body that is not a TError
A body that is empty, not *JSON*, not a `TError`, or longer than `MaxErrorContentSize` is not an error by itself: the function gets `null` (the default value of a value type), and can read the raw text in `context.Content`, e.g., the HTML page of a proxy. A body with the escape of a lone surrogate (e.g., `\ud800`) in a `string` is not a `TError` either, as *System.Text.Json* refuses it. Check for `null` before using the body:

```csharp
(body, context, builder) =>
{
    if (body is not null)
        builder.WithDetail(Truncate(body.Message));
    else if (Truncate(context.Content) is { } content)
        builder.WithMetadata("body", content);
}
```

The raw text is not filtered: like a member of problem details that the options do not name ([Members of the body](mapping-responses.md#members-of-the-body)), it can hold what the other service should have kept to itself. Store it only for a service that you trust, and cut it.

The function is not called for a success status code, and not when the content cannot be read: the result is the error `HttpClientErrors.UnreadableContent` then. A type that the `JsonSerializerOptions` have no metadata for throws a `NotSupportedException`; in a Native AOT application, name `TError` in the source-generated context (see [Native AOT](../../README.md#native-aot)).

## Long texts
The overloads without a function cut every text of a problem details body to `MaxErrorTextLength` characters ([The length of a text](mapping-responses.md#the-length-of-a-text)). The texts that a `mapError` function or `ConfigureError` sets are their own: the package does not change them. A body of another service is not trusted, so cut a text of the body before it goes into the error. A body can also send a blank text, which `WithTitle` and `WithDetail` of the core reject with an `ArgumentException`.

The examples of these guides and of the reference use this helper:

```csharp
// Cuts a text of the body to at most maxLength characters, without splitting a surrogate pair,
// and trims the white space that the cut leaves at the end. A blank text gives null,
// which WithDetail and WithMetadata accept; for a title, keep the default when it is null.
private static string? Truncate(string? text, int maxLength = 2048)
{
    if (text?.Length > maxLength)
    {
        var length = char.IsHighSurrogate(text[maxLength - 1])
            ? maxLength - 1
            : maxLength;

        text = text[..length].TrimEnd();
    }

    return string.IsNullOrWhiteSpace(text)
        ? null
        : text;
}
```

2048 is the default of `MaxErrorTextLength`, so a body gives the same lengths with a function as without one. A function that follows options of its own passes their value, e.g., `Truncate(body.Message, options.MaxErrorTextLength ?? int.MaxValue)`. A text that is not cut is kept as sent, with its control characters, as the reader of problem details keeps it.

The `With…` methods of the core have no length of their own: see [the design decision](../design-decisions.md#the-length-of-a-text-is-an-option-of-the-reader-not-a-rule-of-the-error).

## After the function
After the function, every error gets the items about the response, which replace items of the same types that the function set: the status code (`HttpResponseStatus`) and, on every 4xx and 5xx, the retry hint of the headers (`RetryAfter`), e.g., of `Retry-After` (see [Retry Hint](retry-hint.md)). Then `MapleResultHttpClientOptions.ConfigureError` runs, last.

An exception that the function throws is not caught: it is a bug of the function, not a failure of the response.

## Threads and the synchronization context
The methods read the content with `ConfigureAwait(false)`, as a library should, so a `mapError` function, `MapleResultHttpClientOptions.MapStatus`, `MapleResultHttpClientOptions.MapBaseUri` and `MapleResultHttpClientOptions.ConfigureError` may run on a thread-pool thread, without the `SynchronizationContext` of the caller. This holds in an application with a user interface too: WPF, Windows Forms, .NET MAUI or Blazor Server.

These functions only build the error. Do not access the elements of a user interface or other state bound to the context in them; read what they need from their arguments, and update the user interface after the `await`:

```csharp
var result = await response.ToResultFromJsonAsync<Order, ApiError>(MapError);

// Back on the context of the caller (e.g., the UI thread):
statusLabel.Text = result.TryGetError(out var error)
    ? error.Title
    : "Saved";
```

`ResultConfiguration.ContinueOnCapturedContext` of the core does not change this. It is the default of the delegates of the asynchronous extension methods of `Maple.Result` (e.g., `ThenAsync` or `MatchAsync`), not of the functions of this package. The code after `await response.ToResultAsync(…)` continues on the context of the caller, as after any `await`.
