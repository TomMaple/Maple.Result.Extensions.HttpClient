# Custom Error Bodies

How to map an error body that is not problem details: the two styles of a `mapError` function, the context of the response that it gets, and the thread that it runs on.

## Contents
* [When to use a mapError function](#when-to-use-a-maperror-function)
* [Changing the builder](#changing-the-builder)
* [Returning the error](#returning-the-error)
* [Which style?](#which-style)
* [HttpErrorContext](#httperrorcontext)
* [A body that is not a TError](#a-body-that-is-not-a-terror)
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

var result = await response.ToResultAsync<Order, ApiError>(
    (body, context, builder) =>
    {
        if (body is null)
            return;

        builder
            .WithDetail(body.Message)
            .WithMetadata("code", body.Code);
    },
    cancellationToken: cancellationToken);
```

For a 409 response with the body above, the error has the category `Conflict`, the title “Conflict”, the detail of the body and the metadata `code` and `httpStatusCode`. `ToResultAsync<TError>(…)` does the same for a response without a value (a `Result`).

## Returning the error
The other style returns the whole error. The function gets the body and the context, whose `DefaultCategory` and `DefaultTitle` are the category and the phrase of the status code:

```csharp
private static readonly ErrorUri OrderLocked = ErrorUri.Tag("tag:example.com,2026:orders.locked");

var result = await response.ToResultAsync<Order, ApiError>(
    (body, context) => body?.Code == "order.locked"
        ? Error.Conflict(OrderLocked, "The order is locked.", body.Message)
        : ErrorBuilder.Failure(ErrorUri.None, context.DefaultTitle)
            .WithCategory(context.DefaultCategory)
            .WithDetail(body?.Message)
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

Both styles get the same context, and both errors get the same [entries afterwards](#after-the-function).

## HttpErrorContext
| Member | What it holds |
| --- | --- |
| `Content` | The body as text, read once; also when it could not be read as a `TError`. Use it instead of reading the content of the response again. |
| `DefaultCategory` | The category of the status code (`MapStatus` or the default mapping). |
| `DefaultTitle` | The phrase of the status code (e.g., “Not Found”); “Unknown Error” for a code that is not registered. |
| `RequestUri` | The *URI* of the request, or `null`. |
| `Response` | The response: its status code, headers, content headers and request. Its body has been read already. |
| `StatusCode` | The status code of the response. |

The same context is passed to `MapleResultHttpClientOptions.ConfigureError`.

## A body that is not a TError
A body that is empty, not *JSON*, or not a `TError` is not an error by itself: the function gets `null` (the default value of a value type), and can read the raw text in `context.Content`, e.g., the HTML page of a proxy. Check for `null` before using the body:

```csharp
(body, context, builder) =>
{
    if (body is not null)
        builder.WithDetail(body.Message);
    else if (context.Content.Length > 0)
        builder.WithMetadata("body", context.Content);
}
```

The function is not called for a success status code, and not when the content cannot be read: the result is the error `HttpClientErrors.UnreadableContent` then. A type that the `JsonSerializerOptions` have no metadata for throws a `NotSupportedException`; in a Native AOT application, name `TError` in the source-generated context (see [Native AOT](../../README.md#native-aot)).

## After the function
After the function, every error gets the entries about the response, which replace what the function stored under the same keys: the status code (`httpStatusCode`) and, on the status codes of `RetryAfterStatusCodes` (408, 413, 429, 502, 503 and 504 by default), the retry hint of a `Retry-After` header (see [Retry Hint](retry-hint.md)). Then `MapleResultHttpClientOptions.ConfigureError` runs, last.

An exception that the function throws is not caught: it is a bug of the function, not a failure of the response.

## Threads and the synchronization context
`ToResultAsync` reads the content with `ConfigureAwait(false)`, as a library should, so a `mapError` function, `MapleResultHttpClientOptions.MapStatus` and `MapleResultHttpClientOptions.ConfigureError` may run on a thread-pool thread, without the `SynchronizationContext` of the caller. This holds in an application with a user interface too: WPF, Windows Forms, .NET MAUI or Blazor Server.

These functions only build the error. Do not access the elements of a user interface or other state bound to the context in them; read what they need from their arguments, and update the user interface after the `await`:

```csharp
var result = await response.ToResultAsync<Order, ApiError>(MapError);

// Back on the context of the caller (e.g., the UI thread):
statusLabel.Text = result.TryGetError(out var error)
    ? error.Title
    : "Saved";
```

`ResultConfiguration.ContinueOnCapturedContext` of the core does not change this. It is the default of the delegates of the asynchronous extension methods of `Maple.Result` (e.g., `ThenAsync` or `MatchAsync`), not of the functions of this package. The code after `await response.ToResultAsync(…)` continues on the context of the caller, as after any `await`.
