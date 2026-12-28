# MapleResultHttpClientOptions.ConfigureError Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L76" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets or sets a function that changes every error before it is returned, e.g., to add the method of the request or a value that is parsed from a header of the response.

```csharp
public Action<HttpErrorContext, ErrorBuilder>? ConfigureError { get; set; }
```

### Property Value
[Action](https://learn.microsoft.com/dotnet/api/system.action-2)&lt;[HttpErrorContext](../../HttpErrorContext/HttpErrorContext.md), [ErrorBuilder](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder.md)&gt;

The function, or `null` (the default) for none.

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The value is set on a read-only instance.

## Remarks
It runs last: after the body was mapped and after the [HttpResponseStatus](../../ErrorExtensions/HttpResponseStatus/HttpResponseStatus.md) item, the retry hint and the entries of [MetadataFromHeaders](MapleResultHttpClientOptions_MetadataFromHeaders.md) were added, so what it sets is kept. It runs for every error that a method returns for a response, also for the errors of [HttpClientErrors](../../HttpClientErrors/HttpClientErrors.md). An exception that it throws is not caught. It may run on a thread-pool thread, without the [SynchronizationContext](https://learn.microsoft.com/dotnet/api/system.threading.synchronizationcontext) of the caller (see [HttpResponseMessageExtensions](../../HttpResponseMessageExtensions/HttpResponseMessageExtensions.md#remarks)).

## Examples
```csharp
var options = new MapleResultHttpClientOptions
{
    ConfigureError = (context, builder) =>
    {
        // The package stores nothing about the request; an application that wants its method adds it.
        var method = context.Response.RequestMessage?.Method;
        if (method is not null)
            builder.WithMetadata("httpMethod", method.Method);
    }
};
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [HttpErrorContext](../../HttpErrorContext/HttpErrorContext.md)
* [What every error gets](../../../guides/mapping-responses.md#what-every-error-gets)
