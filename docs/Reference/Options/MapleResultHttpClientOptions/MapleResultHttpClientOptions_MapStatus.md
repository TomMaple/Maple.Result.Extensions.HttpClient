# MapleResultHttpClientOptions.MapStatus Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L218" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets or sets a function that chooses the category of an error from the status code of the response.

```csharp
public Func<HttpStatusCode, ErrorCategory?>? MapStatus { get; set; }
```

### Property Value
[Func](https://learn.microsoft.com/dotnet/api/system.func-2)&lt;[HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode), [Nullable](https://learn.microsoft.com/dotnet/api/system.nullable-1)&lt;[ErrorCategory](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorCategory.md)&gt;&gt;

The function, or `null` (the default) to use [GetDefaultCategory(HttpStatusCode)](MapleResultHttpClientOptions_GetDefaultCategory.md) for every status code.

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The value is set on a read-only instance.

## Remarks
When the function returns `null`, [GetDefaultCategory(HttpStatusCode)](MapleResultHttpClientOptions_GetDefaultCategory.md) decides, so it has to name only the status codes that it reads differently. It is not called for a success status code. The status code of the response decides the category; the `status` member of a problem details body is not read (it is advisory, *RFC 9457*, section 3.1.2). The exception is problem details of a success, which [MapSuccessProblemDetailsAsError](MapleResultHttpClientOptions_MapSuccessProblemDetailsAsError.md) maps to an error: the function then gets the `status` member of the body, when it is an error code (400 to 599).

A value that is not a defined [ErrorCategory](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorCategory.md) makes the method that maps the response throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception), and an exception that the function throws is not caught. It may run on a thread-pool thread, without the [SynchronizationContext](https://learn.microsoft.com/dotnet/api/system.threading.synchronizationcontext) of the caller (see [HttpResponseMessageExtensions](../../HttpResponseMessageExtensions/HttpResponseMessageExtensions.md#remarks)).

## Examples
```csharp
var options = new MapleResultHttpClientOptions
{
    MapStatus = statusCode => statusCode == HttpStatusCode.NotFound
        ? ErrorCategory.Failure
        : null
};
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [The category of a status code](../../../guides/mapping-responses.md#the-category-of-a-status-code)
