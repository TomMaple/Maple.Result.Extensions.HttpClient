# HttpErrorContext Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorContext.cs" target="_blank">HttpErrorContext.cs</a>

What a function that maps or configures an error may need about the response, besides its body read as a type.

```csharp
public sealed class HttpErrorContext
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HttpErrorContext

## Remarks
It is passed to the `mapError` functions of the `ToResultAsync` methods of [HttpResponseMessageExtensions](../HttpResponseMessageExtensions/HttpResponseMessageExtensions.md) and to [ConfigureError](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md). The package creates it: it has no public constructor.

## Properties
| Name | Description |
| ---- | ----------- |
| [Content](HttpErrorContext_Content.md) | Gets the body of an error response as text, read once. |
| [DefaultCategory](HttpErrorContext_DefaultCategory.md) | Gets the category that the status code of the response maps to. |
| [DefaultTitle](HttpErrorContext_DefaultTitle.md) | Gets the phrase of the status code of the response (e.g., “Not Found”), the title of an error that has no title of its own. |
| [IsContentTruncated](HttpErrorContext_IsContentTruncated.md) | Gets a value indicating whether the body is longer than `MapleResultHttpClientOptions.MaxErrorContentSize`, so that `Content` is only its start. |
| [ProblemStatusCode](HttpErrorContext_ProblemStatusCode.md) | Gets the `status` member of problem details of a response with a success status code, which `MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError` maps to an error. |
| [RequestUri](HttpErrorContext_RequestUri.md) | Gets the *URI* of the request of the response, or `null` when the response has no request or the request has no *URI*. |
| [Response](HttpErrorContext_Response.md) | Gets the response: its status code, headers, content headers and request. |
| [StatusCode](HttpErrorContext_StatusCode.md) | Gets the status code of the response. |

## Examples
```csharp
var result = await response.ToResultAsync<Order, ApiError>(
    (body, context, builder) =>
    {
        if (body is not null)
            builder.WithDetail(Truncate(body.Message));
        else if (Truncate(context.Content) is { } content)
            builder.WithMetadata("body", content);
    },
    cancellationToken: cancellationToken);
```

`Truncate` keeps a text of the body within a length, and turns a blank one into `null`; see [Long texts](../../guides/custom-error-bodies.md#long-texts).

## See Also
* [HttpResponseMessageExtensions.ToResultAsync](../HttpResponseMessageExtensions/HttpResponseMessageExtensions_ToResultAsync.md)
* [HttpErrorContext](../../guides/custom-error-bodies.md#httperrorcontext), in the guide of custom error bodies
