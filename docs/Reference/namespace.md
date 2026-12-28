# Maple.Results.Extensions.HttpClient Namespace
Provides the extension methods that map an [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage) of `HttpClient` to a [Result](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Result/Result.md) or a [Result&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ResultT/ResultT.md) of [Maple.Result](https://github.com/TomMaple/Maple.Result): the value of a successful response, and an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) read from a problem details body (*RFC 9457*) or from an error body of the caller for any other status code.

```csharp
using Maple.Results.Extensions.HttpClient;
```

## Classes
| Name | Description |
| ---- | ----------- |
| [HttpClientErrors](HttpClientErrors/HttpClientErrors.md) | The errors that this package creates itself, when the content of a response cannot be turned into a result or a request ends without a response. |
| [HttpClientErrors.InvalidSuccessContent](HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md) | The error of a response with a success status code whose content is not a value of the expected type. |
| [HttpClientErrors.RequestFailed](HttpClientErrors/HttpClientErrors.RequestFailed.md) | The error of a request that ended without a response, with an `HttpRequestException`. |
| [HttpClientErrors.RequestTimedOut](HttpClientErrors/HttpClientErrors.RequestTimedOut.md) | The error of a request that ended without a response, with the timeout of the client. |
| [HttpClientErrors.UnreadableContent](HttpClientErrors/HttpClientErrors.UnreadableContent.md) | The error of a response whose content could not be read. |
| [HttpErrorContext](HttpErrorContext/HttpErrorContext.md) | What a function that maps or configures an error may need about the response, besides its body read as a type. |
| [HttpResponseMessageExtensions](HttpResponseMessageExtensions/HttpResponseMessageExtensions.md) | Extension methods that map an `HttpResponseMessage` to a `Result` or a `Result<T>`. |
| [HttpResponseMessageTaskExtensions](HttpResponseMessageTaskExtensions/HttpResponseMessageTaskExtensions.md) | Extension methods that map the task of a request to a `Result` or a `Result<T>`: its response, and a failure without a response. |

## Microsoft.Extensions.DependencyInjection
The extension methods of [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder) are in the namespace of the other methods that register a client, so that no `using` directive is needed where clients are registered.

| Name | Description |
| ---- | ----------- |
| [MapleResultHttpClientBuilderExtensions](MapleResultHttpClientBuilderExtensions/MapleResultHttpClientBuilderExtensions.md) | Extension methods that give a client of `IHttpClientFactory` the `MapleResultHttpClientOptions` that its responses are mapped with. |

## See Also
* [Maple.Results.Extensions.HttpClient.ErrorExtensions namespace](ErrorExtensions/namespace.md), for the extension items of an error
* [Maple.Results.Extensions.HttpClient.Options namespace](Options/namespace.md), for the settings of the mapping
* [Mapping responses](../guides/mapping-responses.md)
* [Custom error bodies](../guides/custom-error-bodies.md)
* [Options and dependency injection](../guides/options-and-dependency-injection.md)
* [Retry hint](../guides/retry-hint.md)
* [Requests without a response](../guides/requests-without-a-response.md)
* [Maple.Results namespace](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/namespace.md), in the core package
* [Maple.Results.Extensions.Resilience.Abstractions namespace](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/namespace.md), for the retry hint
