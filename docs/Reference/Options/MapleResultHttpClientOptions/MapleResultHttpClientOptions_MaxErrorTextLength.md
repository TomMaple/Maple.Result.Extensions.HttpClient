# MapleResultHttpClientOptions.MaxErrorTextLength Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L411" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets or sets the greatest length of a text that is read from the body of an error, in characters (`char` values); a longer text is cut.

```csharp
public int? MaxErrorTextLength { get; set; }
```

### Property Value
[Nullable](https://learn.microsoft.com/dotnet/api/system.nullable-1)&lt;[Int32](https://learn.microsoft.com/dotnet/api/system.int32)&gt;

The length, or `null` for no limit; the default is 2048.

### Exceptions
#### [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)
The value is zero or negative.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The value is set on a read-only instance.

## Remarks
It applies to every text of a problem details body that becomes a part of the error: the `title`, the `detail`, the detail of each item of `errors`, the parameters of a template, and every text inside another member that is kept (e.g., `traceId`, or a text in an object that [MetadataFromBody](MapleResultHttpClientOptions_MetadataFromBody.md) accepts or [ExtensionsFromBody](MapleResultHttpClientOptions_ExtensionsFromBody.md) names), at any depth. It does not apply to the value of a successful response, to the text of the body in [HttpErrorContext.Content](../../HttpErrorContext/HttpErrorContext_Content.md), or to the names of members and the identifiers (`type`, `instance`, a pointer, the identifier of a template).

The body of another service is not trusted, and the error is logged and written into problem details: the limit keeps a server from filling them. A cut does not split a surrogate pair, and white space that it leaves at the end is trimmed; a `title` or a `detail` that is blank after the cut counts as missing. Control characters are kept, as *JSON* allows them in a text (e.g., a line break in a detail).

## Examples
```csharp
// No limit, e.g., for a service of your own.
var options = new MapleResultHttpClientOptions { MaxErrorTextLength = null };
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [MaxErrorContentSize](MapleResultHttpClientOptions_MaxErrorContentSize.md)
* [MaxErrorPointersLength](MapleResultHttpClientOptions_MaxErrorPointersLength.md)
* [MaxHeaderMetadataLength](MapleResultHttpClientOptions_MaxHeaderMetadataLength.md)
* [The length of a text](../../../guides/mapping-responses.md#the-length-of-a-text)
