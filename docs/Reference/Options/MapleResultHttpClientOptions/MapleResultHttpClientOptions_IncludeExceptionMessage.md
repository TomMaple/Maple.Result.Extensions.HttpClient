# MapleResultHttpClientOptions.IncludeExceptionMessage Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L156" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets or sets a value that tells whether an error of [HttpClientErrors](../../HttpClientErrors/HttpClientErrors.md) stores the message of its exception, in its [ExceptionInfo](../../ErrorExtensions/ExceptionInfo/ExceptionInfo.md) item.

```csharp
public bool IncludeExceptionMessage { get; set; }
```

### Property Value
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

`true` to store the message; the default is `false`.

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The value is set on a read-only instance.

## Remarks
The detail of such an error is a fixed text, and the type of the exception is always stored ([ExceptionInfo.TypeName](../../ErrorExtensions/ExceptionInfo/ExceptionInfo_TypeName.md)). The message says more, e.g., the path in the content where the reading stopped, but it is not safe to pass on: the message of a [JsonException](https://learn.microsoft.com/dotnet/api/system.text.json.jsonexception) names the expected .NET type and can repeat a part of the content, and the message of an exception of [HttpClient](https://learn.microsoft.com/dotnet/api/system.net.http.httpclient) can name the host and the port. The item is internal, so a service that passes the error on does not write it into its response, but it is in the logs and in what is sent to another .NET process.

Only the message of the exception that was mapped is stored, not those of its inner exceptions; an empty message is not.

## Examples
```csharp
// While debugging the contract of an API: keep the message of the deserializer.
services.AddHttpClient<OrdersClient>()
    .AddMapleResult(options => options.IncludeExceptionMessage = builder.Environment.IsDevelopment());
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [HttpClientErrors](../../HttpClientErrors/HttpClientErrors.md)
* [The errors of this package](../../../guides/mapping-responses.md#the-errors-of-this-package)
