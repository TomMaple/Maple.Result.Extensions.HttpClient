# MapleResultHttpClientOptions Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs" target="_blank">MapleResultHttpClientOptions.cs</a>

The settings of the mapping of an [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage) to a result.

```csharp
public sealed class MapleResultHttpClientOptions
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → MapleResultHttpClientOptions

## Remarks
Pass an instance to a method of [HttpResponseMessageExtensions](../../HttpResponseMessageExtensions/HttpResponseMessageExtensions.md), or set it on the request under [RequestOptionsKey](MapleResultHttpClientOptions_RequestOptionsKey.md), so that every response of that request uses it. A call without either uses [Default](MapleResultHttpClientOptions_Default.md). For a client of `IHttpClientFactory`, `AddMapleResult` of [MapleResultHttpClientBuilderExtensions](../../MapleResultHttpClientBuilderExtensions/MapleResultHttpClientBuilderExtensions.md) sets the options on every request of the client.

An instance is created with its parameterless constructor and the default settings. It can be changed until it is first used or [MakeReadOnly()](MapleResultHttpClientOptions_MakeReadOnly.md) is called; after that, the setters throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception), as those of [JsonSerializerOptions](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions) do. A read-only instance is safe to share between threads and requests. There is no global setting: create an instance once (e.g., in a static field) and reuse it.

## Properties
| Name | Description |
| ---- | ----------- |
| [ConfigureError](MapleResultHttpClientOptions_ConfigureError.md) | Gets or sets a function that changes every error before it is returned, e.g., to add the method of the request or a value that is parsed from a header of the response. |
| [Default](MapleResultHttpClientOptions_Default.md) | Gets the read-only instance with the default settings, used by a call that has no options of its own. |
| [ErrorKeyNamingPolicy](MapleResultHttpClientOptions_ErrorKeyNamingPolicy.md) | Gets or sets the naming policy that changes the names in the keys of the `errors` object of ASP.NET Core when they are turned into JSON Pointers. |
| [ExtensionsFromBody](MapleResultHttpClientOptions_ExtensionsFromBody.md) | Gets the members of a problem details body that are read as extension items of its error, e.g., a `QuotaDetails` of the application from the member `quota`. |
| [IncludeExceptionMessage](MapleResultHttpClientOptions_IncludeExceptionMessage.md) | Gets or sets a value that tells whether an error of `HttpClientErrors` stores the message of its exception, in its `ExceptionInfo` item. |
| [JsonSerializerOptions](MapleResultHttpClientOptions_JsonSerializerOptions.md) | Gets or sets the options that read the content of a response as *JSON*: the value of a successful result and the body of an error as a type of the caller. |
| [MapBaseUri](MapleResultHttpClientOptions_MapBaseUri.md) | Gets or sets a function that chooses the base *URI* against which a relative `type` or `instance` of a problem details body (e.g., `out-of-credit`) is resolved. |
| [MapStatus](MapleResultHttpClientOptions_MapStatus.md) | Gets or sets a function that chooses the category of an error from the status code of the response. |
| [MapSuccessProblemDetailsAsError](MapleResultHttpClientOptions_MapSuccessProblemDetailsAsError.md) | Gets or sets a value that tells whether a response with a success status code and a problem details body (`application/problem+json`) is an error. |
| [MaxErrorContentSize](MapleResultHttpClientOptions_MaxErrorContentSize.md) | Gets or sets the greatest size of the body of an error that is read, in bytes; a longer body is not parsed. |
| [MaxErrorPointersLength](MapleResultHttpClientOptions_MaxErrorPointersLength.md) | Gets or sets the greatest total length of the pointers that the error details of one body have, in characters; an error detail whose pointer does not fit is kept without it. |
| [MaxErrorTextLength](MapleResultHttpClientOptions_MaxErrorTextLength.md) | Gets or sets the greatest length of a text that is read from the body of an error, in characters; a longer text is cut. |
| [MaxHeaderMetadataLength](MapleResultHttpClientOptions_MaxHeaderMetadataLength.md) | Gets or sets the greatest length of a value that an entry of `MetadataFromHeaders` stores, in characters; a longer value is cut. |
| [MetadataFromBody](MapleResultHttpClientOptions_MetadataFromBody.md) | Gets the members of a problem details body that are kept as the metadata of its error, e.g., `orderId`. |
| [MetadataFromHeaders](MapleResultHttpClientOptions_MetadataFromHeaders.md) | Gets the headers of a response that are stored in the metadata of its error, e.g., the identifier that the server gave the request. |
| [RateLimitResets](MapleResultHttpClientOptions_RateLimitResets.md) | Gets the reset headers of the rate limits of an API that are read as the retry hint of an error, e.g., the `x-ratelimit-reset` of GitHub, each with its format and the header that says whether the limit is used up. |
| [RateLimitResetStatusCodes](MapleResultHttpClientOptions_RateLimitResetStatusCodes.md) | Gets the status codes of an error response on which the resets of `RateLimitResets` are read as its retry hint. |
| [RequestOptionsKey](MapleResultHttpClientOptions_RequestOptionsKey.md) | Gets the key under which an instance is stored in the options of a request, for the responses of that request. |
| [TimeProvider](MapleResultHttpClientOptions_TimeProvider.md) | Gets or sets the clock that gives the time when a response was received, from which a delay of its retry hint (e.g., of its `Retry-After` header) counts. |

## Methods
| Name | Description |
| ---- | ----------- |
| [GetDefaultCategory(HttpStatusCode)](MapleResultHttpClientOptions_GetDefaultCategory.md) | Returns the category that a status code of an error response is read as by default. |
| [MakeReadOnly()](MapleResultHttpClientOptions_MakeReadOnly.md) | Makes the instance read-only, so that it can be shared safely; calling it again does nothing. |

## Examples
```csharp
private static readonly MapleResultHttpClientOptions Options = new()
{
    ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase
};

var result = await response.ToResultFromJsonAsync<Order>(Options, cancellationToken);
```

## See Also
* [BodyMetadataFilter](../BodyMetadataFilter/BodyMetadataFilter.md)
* [HeaderMetadataCollection](../HeaderMetadataCollection/HeaderMetadataCollection.md)
* [HttpResponseMessageExtensions](../../HttpResponseMessageExtensions/HttpResponseMessageExtensions.md)
* [MapleResultHttpClientBuilderExtensions](../../MapleResultHttpClientBuilderExtensions/MapleResultHttpClientBuilderExtensions.md)
* [RateLimitResetStatusCodeCollection](../RateLimitResetStatusCodeCollection/RateLimitResetStatusCodeCollection.md)
* [Options and dependency injection](../../../guides/options-and-dependency-injection.md)
