# HttpClientErrors Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpClientErrors.cs" target="_blank">HttpClientErrors.cs</a>

The errors that this package creates itself, when the content of a response cannot be turned into a result or a request ends without a response; each nested class holds the type ([TypeUri](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TypeUri.md)) and the title ([Title](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_Title.md)) of one error.

```csharp
public static class HttpClientErrors
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HttpClientErrors

## Remarks
An error mapped from an error response has the type that its body names, or `about:blank`; these errors are the failures on the side of the client. Compare [Error.TypeUri](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TypeUri.md) with the type of an error to recognise it, e.g., `error.TypeUri == HttpClientErrors.UnreadableContent.Uri`.

The types are *URI Tags* (*RFC 4151*) and a contract, so they never change. The title of a type is the same for every occurrence (*RFC 9457*, section 3.1.3); what differs is in [Detail](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_Detail.md) and the [extension items](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_Extensions.md).

Like every error of a method for a response, the errors of the content get what the package stores about the response (the [HttpResponseStatus](../ErrorExtensions/HttpResponseStatus/HttpResponseStatus.md) item, the retry hint and the headers that the options name) and the changes of [ConfigureError](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md). The errors of a request without a response (from [HttpResponseMessageTaskExtensions](../HttpResponseMessageTaskExtensions/HttpResponseMessageTaskExtensions.md)) have no response, so they get neither.

| Error | Category | When | Extension items |
| --- | --- | --- | --- |
| [InvalidSuccessContent](HttpClientErrors.InvalidSuccessContent.md) | `Critical` | A success status code with content that is not a value of `T`: none, the *JSON* value `null`, or *JSON* that cannot be deserialized. | [ExceptionInfo](../ErrorExtensions/ExceptionInfo/ExceptionInfo.md) when the content could not be deserialized; its message with [IncludeExceptionMessage](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md). |
| [RequestFailed](HttpClientErrors.RequestFailed.md) | `Unavailable` | A request ended without a response, with an `HttpRequestException` (e.g., no connection). | [ExceptionInfo](../ErrorExtensions/ExceptionInfo/ExceptionInfo.md), and [HttpRequestFailure](../ErrorExtensions/HttpRequestFailure/HttpRequestFailure.md) unless it is `Unknown`; [Retryable(false)](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/Retryable/Retryable.md) for three kinds; the message of the exception with [IncludeExceptionMessage](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md). |
| [RequestTimedOut](HttpClientErrors.RequestTimedOut.md) | `Timeout` | A request ended without a response, with the timeout of the client. | [ExceptionInfo](../ErrorExtensions/ExceptionInfo/ExceptionInfo.md); its message with [IncludeExceptionMessage](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md). |
| [UnreadableContent](HttpClientErrors.UnreadableContent.md) | `Unavailable` | Reading the content failed, after the status code and the headers arrived (e.g., the connection was dropped). | [ExceptionInfo](../ErrorExtensions/ExceptionInfo/ExceptionInfo.md), and [HttpRequestFailure](../ErrorExtensions/HttpRequestFailure/HttpRequestFailure.md) when the exception has a kind; the message of the exception with [IncludeExceptionMessage](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_IncludeExceptionMessage.md). |

The detail of these errors is a fixed text for each case, never the message of the exception, which can name the types of the caller, repeat a part of the content, or name the host and the port.

## Classes
| Name | Description |
| ---- | ----------- |
| [HttpClientErrors.InvalidSuccessContent](HttpClientErrors.InvalidSuccessContent.md) | The response has a success status code, but its content is not a value of the expected type. |
| [HttpClientErrors.RequestFailed](HttpClientErrors.RequestFailed.md) | The request ended without a response, with an `HttpRequestException`. |
| [HttpClientErrors.RequestTimedOut](HttpClientErrors.RequestTimedOut.md) | The request ended without a response, with the timeout of the client. |
| [HttpClientErrors.UnreadableContent](HttpClientErrors.UnreadableContent.md) | The status code and the headers of the response arrived, but reading its content failed. |

## Examples
```csharp
if (error.TypeUri == HttpClientErrors.UnreadableContent.Uri)
{
    // the connection dropped while the body was read: retry
}
```

## See Also
* [ExceptionInfo](../ErrorExtensions/ExceptionInfo/ExceptionInfo.md)
* [HttpRequestFailure](../ErrorExtensions/HttpRequestFailure/HttpRequestFailure.md)
* [The errors of this package](../../guides/mapping-responses.md#the-errors-of-this-package)
* [Requests without a response](../../guides/requests-without-a-response.md)
