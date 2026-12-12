# HttpClientErrors.RequestFailed Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs" target="_blank">HttpClientErrors.cs</a>

The request ended without a response, with an [HttpRequestException](https://learn.microsoft.com/dotnet/api/system.net.http.httprequestexception) (e.g., the name of the host could not be resolved, or no connection could be established).

```csharp
public static class HttpClientErrors.RequestFailed
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HttpClientErrors.RequestFailed

## Remarks
A `ToResultAsync` method on the task of a request ([HttpResponseMessageTaskExtensions](../HttpResponseMessageTaskExtensions/HttpResponseMessageTaskExtensions.md)) returns it when the task fails with an `HttpRequestException`; a `mapError` function and [ConfigureError](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md) do not run, as there is no response. The error has the category `Unavailable`: the failure is transient, as *Microsoft.Extensions.Http.Resilience* treats every `HttpRequestException`.

The detail is a fixed text for the [HttpRequestError](https://learn.microsoft.com/dotnet/api/system.net.http.httprequesterror) of the exception, whose name is stored under [HttpMetadataKeys.HttpRequestError](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Http/HttpMetadataKeys.md) of the core; `Unknown` gives neither. The full name of the type of the exception is under [HttpErrorMetadataKeys.ExceptionType](../HttpErrorMetadataKeys.md). The message of the exception is not the detail, as it can name the host and the port (“No such host is known. (orders.internal:443)”): it is stored under [HttpErrorMetadataKeys.ExceptionMessage](../HttpErrorMetadataKeys.md) only with [IncludeExceptionMessage](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md).

| `httpRequestError` | Detail | Retryable |
| --- | --- | --- |
| `NameResolutionError` | The name of the host could not be resolved. | yes |
| `ConnectionError` | A connection to the server could not be established. | yes |
| `SecureConnectionError` | A secure connection to the server could not be established. | yes |
| `ProxyTunnelError` | A tunnel through the proxy could not be established. | yes |
| `ResponseEnded` | The response ended before it was complete. | yes |
| `InvalidResponse` | The response is not valid HTTP. | yes |
| `HttpProtocolError` | An HTTP/2 or HTTP/3 protocol error occurred. | yes |
| `UserAuthenticationError` | The authentication failed. | yes |
| `ConfigurationLimitExceeded` | The response exceeded a limit that is configured for the client. | no |
| `VersionNegotiationError` | The requested version of HTTP could not be negotiated. | no |
| `ExtendedConnectNotSupported` | The server does not support the extended CONNECT method. | no |
| `Unknown` | none | yes |

The three kinds that .NET reports only for a cause that the same request meets again store `retryable: false` (the format of *Maple.Result.Extensions.Resilience.Abstractions*, read with `IsRetryable`); the others are retryable by their category.

An `HttpRequestException` with a status code and `HttpRequestError.Unknown` (e.g., of `EnsureSuccessStatusCode` in a handler) is not this error: the server answered, so it becomes the error of that status code. A status code next to another `HttpRequestError` (e.g., 407 with `ProxyTunnelError`) is the one of a proxy or an authentication, and is not stored.

## Properties
| Name | Value | Description |
| ---- | ----- | ----------- |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs#L173" target="_blank">Uri</a> | `tag:mapledev.engineer,2026-03-03:errors:result/http-client/request-failed` | The type of the error, an [ErrorUri](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorUri/ErrorUri.md). |

## Fields
| Name | Value | Description |
| ---- | ----- | ----------- |
| <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs#L178" target="_blank">Title</a> | `"The HTTP request failed without a response."` | The title of the error, a `String` constant. |

## Examples
```csharp
var result = await httpClient.GetAsync($"orders/{id}", cancellationToken)
    .ToResultAsync<Order>(cancellationToken: cancellationToken);

if (result.TryGetError(out var error)
    && error.TypeUri == HttpClientErrors.RequestFailed.Uri
    && error.TryGetMetadata<string>(HttpMetadataKeys.HttpRequestError, out var requestError))
{
    logger.LogWarning("No response from the order service: {HttpRequestError}.", requestError);
}
```

## See Also
* [HttpClientErrors](HttpClientErrors.md)
* [HttpClientErrors.RequestTimedOut](HttpClientErrors.RequestTimedOut.md)
* [Requests without a response](../../guides/requests-without-a-response.md)
