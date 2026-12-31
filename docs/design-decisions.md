# Design decisions
What the package leaves out or does differently on purpose, why, and what to use instead. The [goals](goals.md) are the principles behind these decisions, and the [design decisions of the core](https://github.com/TomMaple/Maple.Result/blob/main/docs/design-decisions.md) apply here too (e.g., one error per result, and no exception inside an error).

A decision here can be revisited: open a discussion with the case that it does not cover. Adding a member or an option later breaks nobody, while removing one, or changing what an existing call returns, is a breaking change, so the package starts without it when in doubt.

## Contents
* [Scope](#scope)
* [Errors](#errors)
* [Problem details](#problem-details)
* [Custom error bodies](#custom-error-bodies)
* [The value of a successful response](#the-value-of-a-successful-response)
* [Options](#options)
* [Headers](#headers)
* [The retry hint](#the-retry-hint)
* [Platform and dependencies](#platform-and-dependencies)

## Scope
### The package maps a response; it does not send requests
`ToResultAsync` and `ToResultFromJsonAsync<T>` map an `HttpResponseMessage` that the caller already has. There are no send helpers on `HttpClient` (e.g., `GetResultAsync<T>(uri)`): sending stays with `HttpClient`, with its own overloads, options and handlers, and the package does not have to repeat them.

```csharp
using var response = await httpClient.GetAsync($"orders/{id}", cancellationToken);
var order = await response.ToResultFromJsonAsync<Order>(cancellationToken: cancellationToken);
```

### A failure before there is a response is an error on the task of the request
Called on a response, `ToResultAsync` has nothing to map when there is none: no connection, a name that cannot be resolved, a TLS failure or the timeout of the client throw the exception of `HttpClient`. Called on the task of the request (`await httpClient.GetAsync(…).ToResultAsync()`), an `HttpRequestException` becomes `RequestFailed` and the timeout becomes `RequestTimedOut`, as Refit, RestSharp and the result packages with send helpers on `HttpClient` turn these failures into a value too. The response is then disposed, as the caller never gets it. No send helpers on `HttpClient`: the task keeps every way to send a request.

Only these two are recognised, by type and by the inner `TimeoutException` that `HttpClient` documents. Every other exception propagates, also every other cancellation and the rejections of a resilience pipeline (an open circuit, a rate limiter): a hook for them is investigated in TomMaple/Maple.Result.Extensions.Resilience#33, and recognising Polly by the names of its types would tie the package to it.

The detail is a fixed text for each `HttpRequestError`, as the message of the exception names the host and the port. Three kinds have the item `Retryable(false)`, as .NET reports them only for a cause that the same request meets again. The handler of `AddMapleResult` remembers the options of the request for an exception that passes through it (from an exception filter, so the exception is not caught), so that an error without a response gets the options of its client, as one with a response does.

### A cancellation is never an error
An `OperationCanceledException` of the caller’s `cancellationToken` propagates: the caller asked to stop, and an error would be handled as a failure of the service.

### The response is not disposed
The caller owns the response and disposes it (`using var response = …`), as with any `HttpResponseMessage`. The package may not be the last code that reads it, e.g., its headers.

### Only a failure of the content or of the request becomes an error
Content that cannot be read (the connection drops after the headers, or a compressed body is corrupt) is the error `HttpClientErrors.UnreadableContent`, and content of a successful response that is not a value is `HttpClientErrors.InvalidSuccessContent`; on the task of a request, a failure without a response is `RequestFailed` or `RequestTimedOut` (above). Everything else stays an exception:

* **An exception of a function of the caller** (`mapError`, `MapStatus`, `MapBaseUri`, `ConfigureError`): it is a bug in the code of the caller, and as an error it would look like a failure of the server and hide the bug. In 0.12, a catch-all turned it into a deserialization error.
* **A disposed response** (`ObjectDisposedException`): a bug in the code of the caller.
* **A corrupt compressed body that `HttpClient` buffers** (`InvalidDataException`, or `InvalidOperationException` for *Brotli*): it is thrown before there is a response, and its type can be the one of a bug in the code of the caller, e.g., a request message that was already sent.
* **A type without *JSON* metadata** (`NotSupportedException`): a mistake in the set-up of a Native AOT application, which a test finds.

When the package reads the body, an `InvalidOperationException` means a corrupt *Brotli* body only at the read from the stream, so it is caught there and becomes an `InvalidDataException`, as for the other formats. The reader of the stream does it, below the serializer: the serializer reads the body piece by piece, and an `InvalidOperationException` of a converter of the caller is thrown between the reads.

See [Exceptions](guides/mapping-responses.md#exceptions).

## Errors
### The status code decides the category, not the body
The category comes from the status code of the response. The `status` member of problem details is not read: it is advisory (*RFC 9457*, section 3.1.2), and a gateway may pass on the body of an upstream service with another code. A body that says more changes the type, the title, the detail and the rest of the error. To read a status code differently, set `MapStatus`. See [The category of a status code](guides/mapping-responses.md#the-category-of-a-status-code). The exception is [problem details of a success](#problem-details-of-a-success-are-an-error), whose status code has nothing to map.

### The default mapping is the table of the core
The status codes map to the categories as the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#category-and-status) of the core maps them, so an error written by `Maple.Result.Extensions.AspNetCore` comes back with its category. The package has no table of its own.

### A 422 is `Failure`, not `Validation`
The core writes `Failure` as a 422, so a 422 is read back as `Failure`, the expected error of the domain. The status code alone cannot say more: a 422 is content that the server “was unable to process” (*RFC 9110*, section 15.5.21), which is a validation error for many APIs and a rule that rejected a valid request (e.g., *RFC 5789*, section 2.2) for others. Other libraries read every 422 as a validation error. Choose the category per API instead; [A 422: `Failure` or `Validation`](guides/mapping-responses.md#a-422-failure-or-validation) has the recipes:

```csharp
services.AddHttpClient<OrdersClient>()
    .AddMapleResult(options => options.MapStatus = statusCode => statusCode == HttpStatusCode.UnprocessableContent
        ? ErrorCategory.Validation
        : null);
```

### An invalid status code is `Critical`
A code outside 100–599 is read as `Critical`, not `Failure`: a client processes it as a 5xx (*RFC 9110*, section 15), and implementations use 600–999 for the errors of a library, not for an expected error. `MapStatus` can read it differently.

### Content of a successful response that is not a value is `Critical`
A 2xx whose content is empty, the *JSON* value `null`, or not a `T` is the error `HttpClientErrors.InvalidSuccessContent` of the category `Critical` (with [`ToResultFromJsonOrDefaultAsync<T>`](#an-absent-value-is-asked-for-by-the-call), only content that is not a `T`). The other service broke the contract of its API, or `T` is wrong: neither is an expected error (`Failure`) that the client of a service could fix. A service that passes the error on answers with a 500, not with a 422 that blames its own client. Recognise the error by its type, `HttpClientErrors.InvalidSuccessContent.Uri`.

### The title is never the body or the reason phrase
An error without a title of its own gets the phrase of its status code (e.g., “Not Found”), from a fixed table. The reason phrase of the response is not used, as HTTP/2 and HTTP/3 have none and a server can send any text. The body is not used either: a body that is not problem details can be a whole HTML page of a proxy, and the title is a short summary that is the same for every occurrence of a type (*RFC 9457*, section 3.1.3). The text of the body is in `HttpErrorContext.Content`.

### No message of an exception in the error, unless asked for
The detail of an error of `HttpClientErrors` is a fixed text, e.g., “The response ended before it was complete.” or “The content is not valid JSON for the expected type (line 1, byte 21).”. The message of the exception is not the detail: the message of a `JsonException` names the .NET type of the caller (“…for type 'Acme.Internal.OrderDto'…”) and can repeat a part of the content, and the message of an exception of `HttpClient` can name the host and the port. The detail travels, into the logs and into the problem details of a service that passes the error on. The type of the exception is always stored, in the `ExceptionInfo` item; the message is stored there only with `MapleResultHttpClientOptions.IncludeExceptionMessage`. The item is never written into a response, but a log and a serializer for another .NET process write it. See [The errors of this package](guides/mapping-responses.md#the-errors-of-this-package).

### The position in the content is counted from 1
The detail of content that is not a `T` gives the line and the byte where the reading stopped, counted from 1, as an editor counts them. *System.Text.Json* counts from 0, so its message (with `IncludeExceptionMessage`) says `LineNumber: 0 | BytePositionInLine: 20` for “line 1, byte 21”. The position is in the detail, not in a value of its own, so nothing is added to the contract.

## Problem details
### Only the format of Maple.Result 3.0
Problem details are read as the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#reading-problem-details) of the core describes them. Nothing is special for payloads of 2.x services: `detailTemplated` is read with the names of the core (`templateId`, `params`), not with the `messageId` of 2.x.

### Only the members that the options name are kept
A member that is not a standard one is kept only when the options name it, except `traceId`, which is always read. The body of another service is not trusted, and what an error holds goes into logs and into the problem details that a service writes when it passes the error on: the developer exception page of ASP.NET Core answers with the headers of the request, `Authorization` and `Cookie` included. RFC 9457 (section 3.2) lets a client ignore the extensions that it does not know. An entry of `MetadataFromBody` is a name, in any case, or a function over the name (never the value); a member is kept when any entry accepts it. `Add(_ => true)` keeps every member, for a service that the application trusts. A member is not renamed: another key is set in `ConfigureError`. See [Members of the body](guides/mapping-responses.md#members-of-the-body).

### What the package stores is in items, not in metadata
The status code, the kind of a failed request and the exception describe the call of this client. They are [extension items](https://github.com/TomMaple/Maple.Result/blob/main/docs/guides/errors.md#extension-items) with types of their own: `HttpResponseStatus`, `HttpRequestFailure` and `ExceptionInfo` ([#138](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/138)).

* **A body cannot pass for them.** As entries of the metadata, they shared their names with the members of a body: an `httpStatusCode` that another service sent (e.g., of its own failed call) had to be refused, whatever the options said. An item is found by its type, so every name of a member is free, and no name is reserved for this package.
* **They stay inside.** They are internal items, which a package that writes a response never writes: which exception a service got from its own client is not for the callers of that service. A service that wants to say it adds it as metadata in `ConfigureError`.
* **They have types:** an `HttpStatusCode` and an `HttpRequestError`, not a number or a text that a reader has to convert.
* **They are in this package, not in the core:** only this package creates them, and a package that writes a response does not have to know them, as it writes no internal item.

### The options have two lists for the members of a body
`ExtensionsFromBody` names the members that become items, and `MetadataFromBody` those that become metadata. The two are read in different ways (`TryGet<T>()` by the type, `TryGetMetadata<T>()` by the key), and only one of them can hold a function over the names, as a function cannot say a type. A member that both name becomes the item only: two copies of a value can differ after one is changed or removed.

There is no overload with a `Type` argument: it needs reflection, which a Native AOT application does not have, and the types are known when the options are written.

### A member keeps its JSON until it is asked for
A member that `MetadataFromBody` accepts by its name is a raw member of the error, as the core defines it: `GetMetadata()` and `TryGetMetadata<T>()` read it, a public item with that name is read from it when it is asked for, and removing the metadata value or the item removes the member. Only a name with a type (`Add<T>(name)`) is stored as a value of the metadata, as its type is known here. When two members differ only in case, the last one in the document is kept, as the core reads them.

A member that cannot be read as its type stays a raw member. Dropping it would hide that the other service sent something else than expected, and throwing would replace the error of the response.

### The retry hint of a body is always read
`retryAfter` and `retryable` of a body are read on every status code: they are a part of the problem, so they are about the error, e.g., a 422 with `"retryable": true` while the service is being deployed, or a `false` on a 404 that `MapStatus` maps to `Unavailable`. The header is different, as *HTTP* gives it its meaning through the status code ([The headers are read on every error status code](#the-headers-are-read-on-every-error-status-code)). An entry of the options with one of these names changes nothing there; it only keeps a value that is no hint (e.g., `"retryAfter": 120`). `MetadataFromHeaders` refuses both names as a key, as a text from a header would pass for the hint in the response of a service that passes the error on.

### The keys of ASP.NET Core keep their case
The keys of the `errors` object of ASP.NET Core are the names of the .NET properties (`Items[0].Name`), not those of the *JSON* input. They become *JSON Pointers* segment by segment (`/Items/0/Name`) and keep their case, as the package cannot know the naming policy of the server. Set `ErrorKeyNamingPolicy` (e.g., `JsonNamingPolicy.CamelCase`) for the APIs that use one. See [The errors of ASP.NET Core](guides/mapping-responses.md#the-errors-of-aspnet-core).

### The texts of an error body are cut, not cleaned
Every text of an error body that becomes part of the error (the `title`, the `detail`, the details of `errors`, the parameters of a template, the texts in metadata) is cut to `MaxErrorTextLength` characters, 2048 by default, so a body cannot make every log line of the error megabytes long; `null` is no limit. Apart from the cut, a text is kept as sent: control characters are not removed, as a line break in a detail is meant, and escaping is a matter of the code that writes the text out (a logger, a page). The identifiers (`type`, `instance`, pointers) are not cut, as a cut one would be wrong (the pointers have a [limit of their own](#the-pointers-of-an-error-body-have-a-total-length)), and the value of a successful response is never cut. A header is cleaned, as it is a single line by its format (see [A header is stored as text](#a-header-is-stored-as-text)).

### The length of a text is an option of the reader, not a rule of the error
`MaxErrorTextLength` and `MaxHeaderMetadataLength` limit what the package reads from a response, where the text of another service enters an error. The `With…` methods of the core have no length parameter, and they cut nothing by default:
* The core never changes what it is given (it does not trim a detail either). A default would cut the texts of the application without a sign, and an error that a service writes on purpose would not come back equal.
* The core has no global setting, so a default could only be changed on every call.
* A value of `WithMetadata` can be any object, which the core cannot cut.
* A parameter would add about ten overloads to `Error` and `ErrorBuilder` for what one helper does before the call.

The texts that a `mapError` function or `ConfigureError` sets are not cut either: the function owns them. [Long texts](guides/custom-error-bodies.md#long-texts) shows a helper that cuts a text of the body, and the examples use it. The core decided the same for the *URI*s: [no maximum length in `ErrorUri`](https://github.com/TomMaple/Maple.Result/blob/main/docs/design-decisions.md#no-maximum-length-in-erroruri).

### The body of an error is limited by default, the body of a success is not
The body of an error is read up to `MaxErrorContentSize`, 1 MiB by default. It is read for a few short texts, and a proxy with a large HTML page is the common case of a large one. A limit that came after the release would change what an existing call returns, so it is there from 3.0. The body of a success has no limit by default: its size is a matter of the caller, who knows the size of a `T` ([#102](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/102)).

* **A body over the limit is not parsed.** The error is the one of the status code, and `HttpErrorContext.Content` keeps the start of the body for a log. Cutting the text and then parsing it would make a valid problem document over the limit never parse, and a part of a body is not the body.
* **Bytes, counted while reading.** `Content-Length` can be missing (a chunked body) or describe the encoded body, which a handler removes with the encoding when it decompresses.
* **The limit of `HttpClient` is not enough.** `MaxResponseContentBufferSize` (2 GB by default) is one limit for every body, it does not apply with `HttpCompletionOption.ResponseHeadersRead`, and a body over it fails the request before there is a response, so the error of the status code is lost. `ToResultAsync` cannot read it either: it has the response, not the client. The guides name it as the limit of the whole body ([The limit of HttpClient](guides/mapping-responses.md#the-limit-of-httpclient)).
* **No limits on the structure of the body.** The size bounds the depth and the number of items and members; `MaxErrorTextLength` cuts each text. The pointers are the exception, as the error repeats them (see below).

### The pointers of an error body have a total length
The `errors` object of ASP.NET Core has a key once for all its messages, but each message becomes an error detail with the pointer of the key. So the size of the body does not bound the size of the error: a body of 40 KB with a key of 20,000 characters and 5,000 messages made an error of 100 million characters when it was written, and reading a body of 1 MiB took 12 seconds, as the core checks the pointer of every detail. `MaxErrorPointersLength` limits the total for one body, 1 048 576 characters by default; a detail over it is kept without its pointer.

* **The total, not the length of one pointer.** Many messages under a key of 2,048 characters, a length that a limit for each pointer would allow, still make an error about 500 times the size of the body.
* **The pointer is dropped, not cut, and the message stays.** A part of a pointer points to something else, and an error detail without a pointer is valid: an invalid pointer is dropped the same way.
* **An option of its own, not `MaxErrorContentSize`.** An application that lowers the size of the body to a few KB would lose pointers of ordinary validation errors, where one key has several messages.
* **The array of *RFC 9457* counts too,** so that the option has one meaning. Each of its pointers is in the body itself, so with the default options it never reaches the limit.

Sondor.Http has the same rule (`MaxErrorBodyBytes`, 64 KiB, a cut body is not parsed); 1 MiB leaves room for a long list of validation errors.

### A body of another service never throws
A member that is missing, invalid or of the wrong type leaves that part of the error as the status code gives it; a body that is not *JSON* (e.g., the HTML page of a proxy) is not parsed. The error is built with the validating `ErrorBuilder` of the core, and what the core rejects is dropped (e.g., an `instance` of `about:blank`, which has a meaning only as a type), so the error that comes out is always valid.

### A lone surrogate is a value that is not valid
*JSON* allows the escape of a lone surrogate (e.g., `\ud800`), which is not valid Unicode, and *RFC 8259* (section 8.2) calls what software does with it unpredictable. *System.Text.Json* parses it, and throws when the text or the name is read, compared or written. The package treats such a text as any other value that is not valid, and nothing throws ([#143](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/143)).

* **The same rule in every package.** The core and `Maple.Result.Extensions.Resilience.Abstractions` do not read such a text either, so a value means the same whichever of them reads it.
* **It is not repaired.** Newtonsoft.Json reads `U+FFFD` in its place, but then an error has a text that the service did not send. `HttpErrorContext.Content` keeps the body as sent.
* **What is valid is kept.** Only the text, the member or the parameter with the lone surrogate is left out: a damaged detail does not cost the title, the type and the error details of the response.
* **An object or an array that is kept for the application is left out as a whole.** It is read later, by an item, a type or the code of the application, and would throw there.
* **It is checked, not caught.** A body can have any number of such texts, and an exception for each one would make it slow to read ([CWE-400](https://cwe.mitre.org/data/definitions/400.html)).
* **The types of the caller are read by *System.Text.Json*,** which refuses such a text for a `string`: a `TError` is `null`, and the value of a success is `InvalidSuccessContent`, as for any other content that is not of the type.

### Problem details of a success are an error
A response with a success status and `application/problem+json` is an error by default; `MapSuccessProblemDetailsAsError` set to `false` reads it as a success, as the status code says ([#56](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/56)). Light.PortableResults treats it as a failure by default; CoreEx, ManagedCode.Communication and Sondor.Http read problem details only with an error status. See [Problem details of a success](guides/mapping-responses.md#problem-details-of-a-success).

* **On by default.** A server that sends this media type states that the body is a problem; read as a success, the problem becomes an empty value, the silent mistake that this package is there to prevent. The check is strict, so a false alarm needs a server that sends problem details as the value of a success, which is rare and can turn it off. 3.0 is the only release where the default can change without breaking its callers.
* **Only the media type decides.** `application/json` and the other `+json` types are those of a normal success, whose members often have the names of problem details (a task with a `title` and a `status`); reading the content to decide would turn such a success into an error. None of the libraries compared reads the content to decide.
* **The `status` member of the body plays the part of the status code.** The status line says “success”, so it has nothing to map: an error code of the body (400 to 599) gives the category and the title, and decides whether the headers of the retry hint are read. Without one, the error is a `Failure` with a fixed title: the media type says that the body is a problem, and the phrase of the success status code (“OK”) would contradict it.
* **Both status codes are stored,** in the `HttpResponseStatus` item. `StatusCode` stays what was received, and `ProblemStatusCode` is the `status` of the body whenever it is a status code, also a success one, so a body that contradicts itself shows. An error response has no `ProblemStatusCode`: its status code decides.

## Custom error bodies
### Two styles of a `mapError` function
One style changes the builder that the package has filled from the status code (`Action<TError?, HttpErrorContext, ErrorBuilder>`); the other returns the whole error (`Func<TError?, HttpErrorContext, Error>`). They differ in the number of parameters, so a lambda binds to exactly one of them. Each gets one `HttpErrorContext` instead of the positional status, headers and content of the overloads of 0.12. See [Which style?](guides/custom-error-bodies.md#which-style).

### A body that is not a `TError` is not an error
The function gets `null`, and the raw text is in `HttpErrorContext.Content`, so it can read an HTML page of a proxy or a plain-text message. The response is still an error response, and its status code still gives the category. See [A body that is not a TError](guides/custom-error-bodies.md#a-body-that-is-not-a-terror).

## The value of a successful response
### The methods that read a value say *JSON* in their name
`ToResultFromJsonAsync<T>` and `ToResultFromJsonOrDefaultAsync<T>` read the content of a success as *JSON*. Their names follow `ReadFromJsonAsync` and `GetFromJsonAsync` of .NET ([#118](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/118)). `ToResultAsync()` maps the status and reads nothing from a success, so it has no format to name. 0.12 called the methods with a value `ToResultAsync<T>`, a name that leaves the format to be known. Other content gets readers that name their format as well (text, bytes, a stream: [#57](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/57)), and a rename after the release would be a breaking change.

### The content of a success is always read as *JSON*
`T` never changes the format: a `string` is a *JSON* string, and content that is not *JSON* is `InvalidSuccessContent` for every `T`, also the text `hello` of a `text/plain` response and an empty text. 0.12 returned any body as a `string` and took the quotes off one that had them, which cannot tell the text `"x"` from the *JSON* string `"x"`; one method with two meanings is the cost of reading both.

Plain text has no reader in the package yet ([#111](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/111)). Map the status with `ToResultAsync()` on the response, and read the content with .NET; a connection that drops is then an exception of `HttpClient`, not `UnreadableContent`. On the task of a request there is no way, as the response is disposed there.

```csharp
using var response = await httpClient.GetAsync("version", cancellationToken);
var result = await response.ToResultAsync(cancellationToken: cancellationToken);
if (result.TryGetError(out var error))
    return error;

var version = await response.Content.ReadAsStringAsync(cancellationToken);
```

### The media type of a success is not checked
The content of a success is read as *JSON* whatever its `Content-Type` says, and also without one: the status code decides, apart from [problem details of a success](#problem-details-of-a-success-are-an-error). Servers send *JSON* under other media types (e.g., GitHub serves a raw `.json` file as `text/plain`, and the iTunes Search API answers with `text/javascript`), and `ReadFromJsonAsync` of .NET, Refit and Flurl do not check the media type either; RestSharp chooses by it and falls back to the first character of the content. Only the character set of `Content-Type` is followed.

There is no option that refuses a media type: none of these libraries has one, it would break such servers, and content that is not *JSON* fails in the parser anyway. To see the media type in the error, name `Content-Type` in `MetadataFromHeaders`.

### Any *JSON* value is a `T`, also a value type
A *JSON* text is any value, not only an object or an array (*RFC 8259*, section 2), so `42`, `true` or `"abc"` alone is valid *JSON*. `T` has no constraint: an `int`, a `bool`, a `Guid` or a struct of the caller is read as *System.Text.Json* reads it. A constraint to reference types would also refuse `int?`, which [`ToResultFromJsonOrDefaultAsync<T>`](#an-absent-value-is-asked-for-by-the-call) needs to tell an absent value from `0`.

### No enum names without quotes
An enum is read as *JSON*: a number, or a name in quotes with `JsonStringEnumConverter`. 0.12 also read a bare name (`Shipped`), which is not *JSON*.

### An absent value is asked for by the call
`ToResultFromJsonOrDefaultAsync<T>` reads a 204, a 205, a response without content and the *JSON* value `null` as a success with the default value of `T`, and returns a `Result<T?>` ([#53](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/53)). The successful result of `ToResultFromJsonAsync<T>` always has a value. See [An absent value](guides/mapping-responses.md#an-absent-value).

* **A method of its own.** A parameter or an option cannot change the return type from `T` to `T?`, and a `Result<T?>` for `ToResultFromJsonAsync<T>` would make every caller check for `null`, and turn a broken response of a service that always sends a value into a success. Of the libraries compared, CoreEx, Trellis.Http and Remora.Rest let the call ask for an absent value, never an option of a client.
* **`Result<T?>`, not an optional type.** The core has none, and `Result<T>.FromValue` permits `null` for a nullable `T`.
* **The default value, as LINQ.** `OrDefault` says what `FirstOrDefault` says: `<int>` gives `0` for an absent value, the same as for a body of `0`, and `<int?>` gives `null`, so the two can be told apart. A name that promises `null` would be wrong for a value type.
* **A 404 is an error.** A 404 of a proxy, of a wrong base address or of a route that does not exist would read as “none” for every request. An endpoint whose 404 means “none” is recognised by the caller, e.g., by its problem type, with `Else` of the core.
* **A 204 and a 205 are absent by their status.** Neither has content (*RFC 9110*), so a body that a server sends all the same is not read; for `ToResultFromJsonAsync<T>` they are `InvalidSuccessContent` with the detail of no content.

## Options
### No global setting
The settings are an options object, `MapleResultHttpClientOptions`, passed per call, set on a request, or registered for a client with `AddMapleResult`. 0.12 had a static setting that changed every call in the process, also those of libraries that the application uses. Create an instance once (e.g., in a static field) and reuse it.

### The last registration of a client wins, and builds on the earlier one
`AddMapleResult` in `ConfigureHttpClientDefaults` and again for a client gives the client its own options, as `ConfigureHttpClient` does in .NET, and as the settings of a client win over the defaults in Flurl and Riptide: the general settings first, then the specific ones. The handler of the last call replaces the one of an earlier call (`ConfigureAdditionalHttpMessageHandlers`), so a client has one handler, which notes the time of the response once.

A function that sets the options starts from a copy of the options of the earlier call, as a `Configure` of the options of .NET runs after `ConfigureAll` on the same instance: the client sets only what differs. Two finished instances are not merged property by property, as that would need to know which properties were set (a limit of 2048 and `false` are also the defaults), and a rule for each collection and each function. `AddMapleResult()` and a function that returns the options replace the earlier options as a whole. A client that needs all but one entry of the defaults does not have to repeat the others: the collections have `Remove` and `Clear`, which change only its copy.

### The options become read-only once used
An instance can be changed until it is first used or `MakeReadOnly()` is called, as `JsonSerializerOptions` can. A read-only instance is safe to share between threads and requests, and no call sees a setting change half-way.

## Headers
### Only the headers that the options name are stored
No header is stored unless an entry of `MetadataFromHeaders` names it. There is no setting for all headers, no pattern and no function over the names: credentials travel under names that no list knows (e.g., `X-Api-Key`), so only a list of what to keep can be safe.

`MetadataFromBody` takes a function over the names of the members, and headers do not, on purpose. The members of a problem details body are what the service wrote about the error. The headers of a response are mostly what servers, proxies and CDNs add about the connection (e.g., `Server`, `Via`, `Strict-Transport-Security`): a function that accepts all of them gives 15 to 30 entries on every error, and tells whoever reads a passed-on error what runs behind the service. Tokens and session data travel in headers on purpose (e.g., `X-Subject-Token` of OpenStack Keystone in a response), under names that the list of credential headers cannot know. And the name of a header is no metadata key: HTTP/2 and HTTP/3 send it in lower case, the `X-` prefix is deprecated (*RFC 6648*), and one key reads several headers. Headers with a prefix are read in `ConfigureError`, where the rule is code of the application; [Headers of the response](guides/mapping-responses.md#headers-of-the-response) shows how. See [Headers of the response](guides/mapping-responses.md#headers-of-the-response).

### Credentials are never stored
`MetadataFromHeaders.Add` throws for `Authorization`, `Proxy-Authorization`, `Cookie`, `Set-Cookie`, `Authentication-Info` and `Proxy-Authentication-Info`, in any case, so the mistake is found when the application starts, not in a log. The metadata of an error is logged and written into problem details that other services read.

### A header is stored as text
The value is a `string`, never a number or a `bool`: an identifier such as `007` stays as it is, and the type of an entry does not change from one response to the next. Several lines of a header are joined with a comma and a space (*RFC 9110*, section 5.3). The value is not trusted: control characters are removed, and it is cut to `MaxHeaderMetadataLength` characters (1024 by default, which holds a challenge of `WWW-Authenticate` or a `Link`; 256 would cut them; `null` is no limit).

### The method and the URI of the request are not stored
The URI is never stored, also not behind an option: its path and query can hold identifiers and secrets, and the logging of `HttpClient` leaves the query out since .NET 9. Add what is safe in `ConfigureError`, e.g., `context.Response.RequestMessage?.Method`, or read `HttpErrorContext.RequestUri`. Headers of the request and trailers are not read either.

A relative `type` or `instance` of a body is the one place where a part of the *URI* gets into the error, as such a reference has a meaning only together with it. It is resolved without the username, the password and the query of the *URI*, which can be credentials (e.g., an API key). By *RFC 3986* (section 5.2.2), a reference with only a fragment (`#out-of-credit`) keeps the query of the base; here it does not. The host and the path stay, as a relative reference cannot be resolved without them; `MapBaseUri` is for a request where they are not for others.

* **Resolved by default, not dropped or kept as sent.** By *RFC 9457* (section 3.1.1), the `type` identifies the problem after it is resolved, and the format of the core says the same. The `ErrorUri` of the core accepts only a relative reference with the full path (`/…`), and a service that passes the error on would give any other one a new meaning.
* **A function that returns the base, not a choice of the components to clear.** A secret is usually one segment of a path, an internal host has to be replaced rather than cleared, and without a scheme and a host there is no base.
* **The function gets the *URI* without the credentials,** so that one which changes only the path cannot bring them back by mistake.
* **One function for the `type` and the `instance`,** as a document has one base (*RFC 3986*, section 5.1). With a function for each, a caller who hides the host or the path would have to set both.
* **`about:blank` from the function is the same as `null`.** It has no path to resolve against, and .NET would give a *URI* without a meaning (e.g., `about:out-of-credit`).

### No correlation ID by default, and no API of its own
No header is read for a correlation ID unless an entry names it: the names differ between services, and neither `Maple.Result` nor its packages define such a key. The guides show two entries, `requestId` (`X-Request-ID`, `Request-Id`) and `correlationId` (`X-Correlation-ID`, `Correlation-ID`), which keep the ID of one request apart from that of the whole chain. Neither is `traceId`, the member that ASP.NET Core adds to its problem details for its own request.

### Nothing is forwarded or sent
The handler of `AddMapleResult` adds no header to a request: what to send belongs to the application. The package does not reference `Microsoft.AspNetCore.HeaderPropagation`, which needs the shared framework of ASP.NET Core, while this package also runs in console applications, .NET MAUI and Blazor WebAssembly. See [Forwarding headers](guides/options-and-dependency-injection.md#forwarding-headers).

### No option that sends `Accept`
A server may choose the format of an error by the `Accept` header of the request, but the package has no option that adds `application/problem+json` to it:

* **No rule fits every server.** ASP.NET Core needs the type added to those of the caller, with any quality value; Laravel reads only the first type, so it has to be *JSON*.
* **It can break a request that succeeds.** A request without `Accept` takes any type. With `application/problem+json` alone, a server that checks `Accept` strictly answers 406, and with `application/json` too, it still does so for an endpoint that returns another type (e.g., *CSV*).
* **It is a line or two of the application,** which knows the types that it asks for. See [Asking for problem details](guides/options-and-dependency-injection.md#asking-for-problem-details).

### No telemetry of its own
The package sends no `traceparent`, `tracestate` or `baggage`, and has no `ActivitySource` or `Meter`: `HttpClient` already creates the `Activity` of the request, sends its trace context, and records its metrics. `tracestate` and `baggage` of a response are not stored either, as they hold the data of vendors and of the application, which can be large or personal.

## The retry hint
### The headers are read on every error status code
The error keeps what the server said, and the code that retries decides what to do with it. `Retry-After` is therefore read on every 4xx and 5xx: *RFC 9110* defines it for any follow-up request (section 10.2.3), and a server that sends it with an error says on purpose that a later request may succeed. An earlier version read it only on a list of status codes, to which the options could add. The list lost the answer of the server on every other code, and the reason for adding 500 to it (the server sends the header on purpose) holds for any other error status code too. The price is that a 400, a 409 or a 412 with the header is retryable, as a hint makes any error retryable; `builder.Remove<RetryAfter>()` in `ConfigureError` leaves the hint out. `IsRetryable` cannot check the status code, as the Resilience abstractions know nothing of *HTTP*, and the longest wait that is acceptable belongs to the retry pipeline. The header is not read for every error, as an error can come from another status code too, where it does not speak of a retry. On a 3xx it times a redirect. On a success it times the check of an operation: a `202` without a body, read as a `T`, is the error `InvalidSuccessContent`, and with a hint a retry pipeline could start again the operation that the server has accepted. See [Why on every error status code?](guides/retry-hint.md#why-on-every-error-status-code) and [#147](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/147).

### A reset of a rate limit is read only on some status codes
The resets of `RateLimitResets` keep a list, `RateLimitResetStatusCodes`: APIs send these headers on every response, so nothing says that the server means a retry. When the last allowed request gets a 404 with `x-ratelimit-remaining: 0`, reading the reset would make an ordinary 404 retryable. The list starts with 408, 413, 429, 502, 503 and 504, and not with 500, which does not say that a limit is used up. An API that answers a used up limit with another code (e.g., GitHub with a 403) is named by the options, and a code below 400 throws. The six codes are entries as any other, so `Remove` and `Clear` take them off too, for a service that sends the headers of an ordinary response with one of them. See [The status codes of a reset](guides/retry-hint.md#the-status-codes-of-a-reset).

### A delay keeps the moment it counts from
A delay (`Retry-After: 120`) counts from the moment the response was received (*RFC 9110*, section 10.2.3), so the hint stores that moment plus the delay as well as the delay. With the delay alone, a second retry pipeline or a service that passes the hint on would wait the full time again. The clock is read once, before the body, so the time of reading the body is not added to the wait. See [When the delay starts](guides/retry-hint.md#when-the-delay-starts).

### A date is corrected with `Date`
A date of `Retry-After` is on the clock of the server, and so is the `Date` header of the same response, so the date minus `Date` is a wait that needs no shared clock. It is counted from when the response was received, as a delay is, and stored as a date: the hint says what the server sent, and a `Delay` would say that it sent seconds. The correction is always on, as in *Google.Apis*; nothing was found that needs it off, and `ConfigureError` can still store the date as it is. A response with an `Age` comes from a cache, whose `Date` is that of the origin: it is not corrected, as the AWS SDKs ignore `Date` for their clock then. A date before `Date` is no special case: the stored date has passed, and the wait is zero; comparing the date with the clock of this machine to decide would mix the two clocks. The date in a `retryAfter` member of a body is not corrected: it may come from another server than the one that wrote `Date`. See [A date and the clock of the server](guides/retry-hint.md#a-date-and-the-clock-of-the-server) and [#64](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/64).

### The headers in milliseconds before `Retry-After`
`retry-after-ms` and `x-ms-retry-after-ms` are read by default, on every 4xx and 5xx, in the order of *Azure.Core*: `retry-after-ms`, `x-ms-retry-after-ms`, then `Retry-After`, and after them the resets of `RateLimitResets`, in the order of `Add`. They are not a standard, but their meaning is one: a delay in milliseconds, read before `Retry-After` by *Azure.Core* and by the SDKs of OpenAI and Anthropic. A fraction is read as those SDKs read it, and a header that cannot be parsed passes on to the next one (*Azure.Core* reads whole milliseconds only, and skips `x-ms-retry-after-ms` after a `retry-after-ms` that it cannot parse). The hint keeps the fraction of a second: whole seconds are the rule of `Retry-After` only, and `1500` rounded up to 2 seconds would wait longer than the server asked. Only a part of a tick (100 ns) is rounded up, so the hint is never earlier than asked. They are read by default since 3.0.0: added later, they would change what an existing call stores. See [A delay in milliseconds](guides/retry-hint.md#a-delay-in-milliseconds).

### A reset of a rate limit is read only when the options name it, and `x-should-retry` as a recipe
`X-RateLimit-Reset` and its kin are not read by guessing: the reset is a Unix time in some APIs, seconds from now or a date in others, so `RateLimitResets` is empty by default and an entry names the header, its format (`UnixTime`, `Seconds`, `Date` or `GoDuration`) and its remaining header. There are no presets of APIs: the guide has a table with the line to add for each, which costs one line and does not tie a release to an API that changes. A reset is read only when its remaining header is `0` (or the entry names none): on any other response the reset says when the window ends, not how long to wait, and a 403 of GitHub with requests left is not a rate limit; a remaining header that is missing, has two values or is not a whole number does not count. It is read after `Retry-After`, which says how long to wait for this response, and the first entry that counts and can be read wins, as among the other headers: a retry that comes too early gets another 429 with the hint of the limit still used up, while the latest reset would wait too long when a limit that does not block shows `0` (Anthropic rounds its remaining tokens to the nearest thousand). A Unix time and a date are corrected with `Date`, as a date of `Retry-After` is; seconds and a duration count from when the response was received. See [Rate limits](guides/retry-hint.md#rate-limits) and [#120](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/120). `x-should-retry` and `Stripe-Should-Retry` stay a recipe with `ConfigureError` ([The server says whether to retry](guides/retry-hint.md#the-server-says-whether-to-retry)): only a few APIs send them, under different names.

### The hint goes through the Resilience abstractions, without Polly
The hint is the `RetryAfter` item of `Maple.Result.Extensions.Resilience.Abstractions`, whose only dependency is `Maple.Result`. The package does not reference `Maple.Result.Extensions.Resilience`, which brings *Polly* and `Microsoft.Extensions.Resilience`. No detail template is added, and a template of the body is not changed: the hint is an item of its own.

## Platform and dependencies
### .NET 10 only
The package targets `net10.0` only; .NET 8 is no longer supported. Its members are declared in C# 14 extension blocks, which compile to static extension methods that every C# version and other .NET languages can call.

### No overloads for `JsonTypeInfo<T>`, and no `RequiresUnreferencedCode`
Native AOT and trimming need no special API: problem details are read with `JsonDocument`, and the types of the caller through `JsonSerializerOptions.GetTypeInfo` of the options. An AOT application sets a source-generated `TypeInfoResolver` on `MapleResultHttpClientOptions.JsonSerializerOptions`, once. See [Native AOT](../README.md#native-aot).

### The handler of `IHttpClientFactory` is in this package
`AddMapleResult` needs `Microsoft.Extensions.Http`, as `IHttpClientBuilder` and `AddHttpMessageHandler` are there; no abstractions package has them. `Microsoft.Extensions.Http` is AOT-compatible, and its major version follows .NET, so it comes with the target framework. `AddMapleResult` is in the namespace `Microsoft.Extensions.DependencyInjection`, as the other extension methods of `IHttpClientBuilder` are.

### The namespace is `Maple.Results.Extensions.HttpClient`
The namespace follows the core’s `Maple.Results` (see [the reason there](https://github.com/TomMaple/Maple.Result/blob/main/docs/design-decisions.md#the-namespace-is-mapleresults-not-maple)); the package ID and the assembly name stay `Maple.Result.Extensions.HttpClient`.

The settings are in `Maple.Results.Extensions.HttpClient.Options`, and the extension items in `Maple.Results.Extensions.HttpClient.ErrorExtensions`. The code that only maps a response needs neither, and a client that sets its options with `AddMapleResult(options => …)` does not name their types.
