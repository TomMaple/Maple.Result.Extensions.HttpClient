# MapleResultHttpClientOptions.MaxErrorContentSize Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L302" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets or sets the greatest size of the body of an error that is read, in bytes; a longer body is not parsed.

```csharp
public int? MaxErrorContentSize { get; set; }
```

### Property Value
[Nullable](https://learn.microsoft.com/dotnet/api/system.nullable-1)&lt;[Int32](https://learn.microsoft.com/dotnet/api/system.int32)&gt;

The size, or `null` for no limit; the default is 1 048 576 (1 MiB).

### Exceptions
#### [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)
The value is zero or negative.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The value is set on a read-only instance.

## Remarks
The body of another service is not trusted, and a proxy can answer with a large error page. The read stops one byte after the limit: a longer body gives the error of the status code alone, as a response without a body does, and [HttpErrorContext.IsContentTruncated](../../HttpErrorContext/HttpErrorContext_IsContentTruncated.md) is `true`. The headers are still read (the retry hint, [MetadataFromHeaders](MapleResultHttpClientOptions_MetadataFromHeaders.md)), [ConfigureError](MapleResultHttpClientOptions_ConfigureError.md) runs, and a `mapError` function gets `null` for the body. [HttpErrorContext.Content](../../HttpErrorContext/HttpErrorContext_Content.md) holds the start of the body.

The bytes are counted as the stream of the content gives them: after a decompression of the handler, before the decoding of the character set. `Content-Length` is not used. It does not apply to the body of a success, apart from problem details that [MapSuccessProblemDetailsAsError](MapleResultHttpClientOptions_MapSuccessProblemDetailsAsError.md) maps to an error: a longer one is then an error without a status.

By default ([HttpCompletionOption.ResponseContentRead](https://learn.microsoft.com/dotnet/api/system.net.http.httpcompletionoption)), [HttpClient](https://learn.microsoft.com/dotnet/api/system.net.http.httpclient) has buffered the whole body before it is mapped, up to its own limit for every body, [HttpClient.MaxResponseContentBufferSize](https://learn.microsoft.com/dotnet/api/system.net.http.httpclient.maxresponsecontentbuffersize): this limit then keeps the text and what is read from it small. With `HttpCompletionOption.ResponseHeadersRead`, it stops the read itself. See [The size of an error body](../../../guides/mapping-responses.md#the-size-of-an-error-body).

## Examples
```csharp
// 64 KiB, e.g., for a service whose errors are short.
var options = new MapleResultHttpClientOptions { MaxErrorContentSize = 64 * 1024 };
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [MaxErrorPointersLength](MapleResultHttpClientOptions_MaxErrorPointersLength.md)
* [MaxErrorTextLength](MapleResultHttpClientOptions_MaxErrorTextLength.md)
* [HttpErrorContext.IsContentTruncated](../../HttpErrorContext/HttpErrorContext_IsContentTruncated.md)
* [The size of an error body](../../../guides/mapping-responses.md#the-size-of-an-error-body)
