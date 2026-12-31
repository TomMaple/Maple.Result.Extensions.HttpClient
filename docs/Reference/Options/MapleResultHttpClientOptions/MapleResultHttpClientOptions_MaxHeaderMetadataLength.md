# MapleResultHttpClientOptions.MaxHeaderMetadataLength Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L440" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets or sets the greatest length of a value that an entry of [MetadataFromHeaders](MapleResultHttpClientOptions_MetadataFromHeaders.md) stores, in characters (`char` values); a longer value is cut.

```csharp
public int? MaxHeaderMetadataLength { get; set; }
```

### Property Value
[Nullable](https://learn.microsoft.com/dotnet/api/system.nullable-1)&lt;[Int32](https://learn.microsoft.com/dotnet/api/system.int32)&gt;

The length, or `null` for no limit; the default is 1024.

### Exceptions
#### [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)
The value is zero or negative.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The value is set on a read-only instance.

## Remarks
A header of a response is not trusted, and the metadata of an error is logged and written into problem details: the limit keeps a server from filling them. The default is 1024 characters, which holds an identifier and also a longer header that an application stores as text, e.g., a challenge of `WWW-Authenticate` or a `Link`. The headers of one response are limited by the handler too ([SocketsHttpHandler.MaxResponseHeadersLength](https://learn.microsoft.com/dotnet/api/system.net.http.socketshttphandler.maxresponseheaderslength), 64 KB by default). A cut does not split a surrogate pair, and white space that it leaves at the end is trimmed.

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [HeaderMetadataCollection](../HeaderMetadataCollection/HeaderMetadataCollection.md)
* [Headers of the response](../../../guides/mapping-responses.md#headers-of-the-response)
