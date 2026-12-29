# Goals
1. Follow standards where possible:
	1. Problem details ([RFC 9457](https://www.rfc-editor.org/rfc/rfc9457)) as the error body, read as *Reading problem details* of the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#reading-problem-details) of the core describes it, so an error written by `Maple.Result.Extensions.AspNetCore` comes back equal, with the members that the options name: the metadata of another service is not passed on unless it is asked for.
	1. The meaning of the HTTP status codes ([RFC 9110](https://www.rfc-editor.org/rfc/rfc9110)): the status code of the response decides the category of the error, as the table of the core maps it, and the `status` member of a body is advisory; the title of an error is the phrase of its status code, not the reason phrase of the response.
	1. The values build on their standards: *URI* references resolved as [RFC 3986](https://www.rfc-editor.org/rfc/rfc3986#section-5) resolves them, *JSON Pointers* ([RFC 6901](https://www.rfc-editor.org/rfc/rfc6901)) for the error details, and the `Retry-After` header ([RFC 9110, section 10.2.3](https://www.rfc-editor.org/rfc/rfc9110#section-10.2.3)) as the retry hint of the Resilience abstractions.
1. Tolerant reader, strict result:
	1. A body of another service is untrusted: a member that is missing, invalid or of the wrong type leaves that part of the error as the status code gives it, and reading a body never throws.
	1. The error that comes out is always valid: it is built with the `ErrorBuilder` of the core, and what the core rejects is dropped.
	1. The common other shapes are read too: the `errors` object of ASP.NET Core, with its keys converted to *JSON Pointers*.
1. No silent mistakes:
	1. Only a failure of the content becomes an error (content that cannot be read, and content of a successful response that is not a value), and on the task of a request, a failure without a response (an `HttpRequestException` and the timeout of the client); a bug in a function of the caller, another cancellation and a type without JSON metadata stay exceptions.
	1. The entries about the response (the status code, the retry hint) are set after the body, so a body cannot change them, and the function of the caller (`ConfigureError`) runs last.
	1. The retry hint of the headers is read on every error status code, and the one of a body always: the error keeps what the server said, and the code that retries decides what to do with it. Only the resets of rate limits, which APIs send on every response, are read on some status codes.
1. Easy to use:
	1. One call maps a response: `ToResultAsync()` for problem details, `ToResultFromJsonAsync<T>()` for a value.
	1. A custom error body needs one function, in one of two styles, with one context of the response.
	1. The options are set once, per call, per request or per client of `IHttpClientFactory`, and are read-only once used; there is no global setting.
1. Runs on modern .NET:
	1. Supports *Native AOT* and trimming: the package has no reflection of its own, reads problem details with `JsonDocument`, and reads the types of the caller through the `JsonTypeInfo` of the options.
	1. The members are declared in C# 14 extension blocks, and they compile to static extension methods that every C# version and other .NET languages can call.
1. Few dependencies: `Maple.Result`, `Maple.Result.Extensions.Resilience.Abstractions` (no *Polly*) and `Microsoft.Extensions.Http`, all AOT-compatible.

What the package leaves out or does differently on purpose, and why, is in the [design decisions](design-decisions.md).
