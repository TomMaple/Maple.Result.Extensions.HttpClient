# Maple.Results.Extensions.HttpClient.Options Namespace
Provides the settings of the mapping of an [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage) to a result: [MapleResultHttpClientOptions](MapleResultHttpClientOptions/MapleResultHttpClientOptions.md) and the types of its collections.

```csharp
using Maple.Results.Extensions.HttpClient.Options;
```

A client that sets its options in a function of [AddMapleResult](../MapleResultHttpClientBuilderExtensions/MapleResultHttpClientBuilderExtensions_AddMapleResult.md) does not name these types, so it needs the `using` directive only for [RateLimitResetFormat](RateLimitResetFormat.md).

## Classes
| Name | Description |
| ---- | ----------- |
| [BodyExtensionRegistry](BodyExtensionRegistry/BodyExtensionRegistry.md) | The members of a problem details body that are read as extension items of the error. |
| [BodyMetadataFilter](BodyMetadataFilter/BodyMetadataFilter.md) | The members of a problem details body that are kept as the metadata of its error: names, functions over the name, and types. |
| [HeaderMetadataCollection](HeaderMetadataCollection/HeaderMetadataCollection.md) | The headers of a response that are stored in the metadata of its error: each entry has the key of the metadata and the names of one or more headers. |
| [MapleResultHttpClientOptions](MapleResultHttpClientOptions/MapleResultHttpClientOptions.md) | The settings of the mapping of an `HttpResponseMessage` to a result. |
| [RateLimitReset](RateLimitReset/RateLimitReset.md) | An entry of `MapleResultHttpClientOptions.RateLimitResets`: a reset header of a rate limit, its format, and the header that says whether the limit is used up. |
| [RateLimitResetCollection](RateLimitResetCollection/RateLimitResetCollection.md) | The reset headers of the rate limits of an API that are read as the retry hint of an error, each with its format and the header that says whether the limit is used up. |
| [RetryAfterStatusCodeCollection](RetryAfterStatusCodeCollection/RetryAfterStatusCodeCollection.md) | The status codes of an error response whose retry hint is read: its headers `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After`, the resets of `RateLimitResets`, and the members `retryAfter` and `retryable` of its body. |

## Enums
| Name | Description |
| ---- | ----------- |
| [RateLimitResetFormat](RateLimitResetFormat.md) | The format of the value of a reset header of a rate limit: the same header name means different things in different APIs, so the options of a client name it. |

## See Also
* [Maple.Results.Extensions.HttpClient namespace](../namespace.md)
* [Options and dependency injection](../../guides/options-and-dependency-injection.md)
