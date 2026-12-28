# Maple.Results.Extensions.HttpClient Namespace
Provides the extension methods that map an [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage) of `HttpClient` to a [Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md) or a [Result&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md) of [Maple.Result](https://github.com/TomMaple/Maple.Result): the value of a successful response, and an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) read from a problem details body (*RFC 9457*) or from an error body of the caller for any other status code.

```csharp
using Maple.Results.Extensions.HttpClient;
```

## Classes
| Name | Description |
| ---- | ----------- |
| [BodyExtensionRegistry](BodyExtensionRegistry/BodyExtensionRegistry.md) | The members of a problem details body that are read as extension items of the error. |
| [BodyMetadataFilter](BodyMetadataFilter/BodyMetadataFilter.md) | The members of a problem details body that are kept as the metadata of its error: names, functions over the name, and types. |
| [ErrorHttpExtensions](ErrorHttpExtensions/ErrorHttpExtensions.md) | Extension methods of [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) that read what this package stores about the HTTP response of an error. |
| [ExceptionInfo](ExceptionInfo/ExceptionInfo.md) | The exception that an error of this package was created from. |
| [HeaderMetadataCollection](HeaderMetadataCollection/HeaderMetadataCollection.md) | The headers of a response that are stored in the metadata of its error: each entry has the key of the metadata and the names of one or more headers. |
| [HttpClientErrors](HttpClientErrors/HttpClientErrors.md) | The errors that this package creates itself, when the content of a response cannot be turned into a result or a request ends without a response. |
| [HttpClientErrors.InvalidSuccessContent](HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md) | The error of a response with a success status code whose content is not a value of the expected type. |
| [HttpClientErrors.RequestFailed](HttpClientErrors/HttpClientErrors.RequestFailed.md) | The error of a request that ended without a response, with an `HttpRequestException`. |
| [HttpClientErrors.RequestTimedOut](HttpClientErrors/HttpClientErrors.RequestTimedOut.md) | The error of a request that ended without a response, with the timeout of the client. |
| [HttpClientErrors.UnreadableContent](HttpClientErrors/HttpClientErrors.UnreadableContent.md) | The error of a response whose content could not be read. |
| [HttpErrorContext](HttpErrorContext/HttpErrorContext.md) | What a function that maps or configures an error may need about the response, besides its body read as a type. |
| [HttpRequestFailure](HttpRequestFailure/HttpRequestFailure.md) | The kind of failure that .NET reports for a request without a response, or for content that could not be read. |
| [HttpResponseMessageExtensions](HttpResponseMessageExtensions/HttpResponseMessageExtensions.md) | Extension methods that map an `HttpResponseMessage` to a `Result` or a `Result<T>`. |
| [HttpResponseMessageTaskExtensions](HttpResponseMessageTaskExtensions/HttpResponseMessageTaskExtensions.md) | Extension methods that map the task of a request to a `Result` or a `Result<T>`: its response, and a failure without a response. |
| [HttpResponseStatus](HttpResponseStatus/HttpResponseStatus.md) | The status code of the HTTP response that an error was mapped from. |
| [MapleResultHttpClientOptions](MapleResultHttpClientOptions/MapleResultHttpClientOptions.md) | The settings of the mapping of an `HttpResponseMessage` to a result. |
| [RateLimitReset](RateLimitReset/RateLimitReset.md) | An entry of `MapleResultHttpClientOptions.RateLimitResets`: a reset header of a rate limit, its format, and the header that says whether the limit is used up. |
| [RateLimitResetCollection](RateLimitResetCollection/RateLimitResetCollection.md) | The reset headers of the rate limits of an API that are read as the retry hint of an error, each with its format and the header that says whether the limit is used up. |
| [RetryAfterStatusCodeCollection](RetryAfterStatusCodeCollection/RetryAfterStatusCodeCollection.md) | The status codes of an error response whose retry hint is read: its headers `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After`, the resets of `RateLimitResets`, and the members `retryAfter` and `retryable` of its body. |

## Enums
| Name | Description |
| ---- | ----------- |
| [RateLimitResetFormat](RateLimitResetFormat.md) | The format of the value of a reset header of a rate limit: the same header name means different things in different APIs, so the options of a client name it. |

## Microsoft.Extensions.DependencyInjection
The extension methods of [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder) are in the namespace of the other methods that register a client, so that no `using` directive is needed where clients are registered.

| Name | Description |
| ---- | ----------- |
| [MapleResultHttpClientBuilderExtensions](MapleResultHttpClientBuilderExtensions/MapleResultHttpClientBuilderExtensions.md) | Extension methods that give a client of `IHttpClientFactory` the `MapleResultHttpClientOptions` that its responses are mapped with. |

## See Also
* [Mapping responses](../guides/mapping-responses.md)
* [Custom error bodies](../guides/custom-error-bodies.md)
* [Options and dependency injection](../guides/options-and-dependency-injection.md)
* [Retry hint](../guides/retry-hint.md)
* [Requests without a response](../guides/requests-without-a-response.md)
* [Maple.Results namespace](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/namespace.md), in the core package
* [Maple.Results.Extensions.Resilience.Abstractions namespace](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/namespace.md), for the retry hint
