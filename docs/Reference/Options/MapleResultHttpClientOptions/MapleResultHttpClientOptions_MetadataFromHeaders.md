# MapleResultHttpClientOptions.MetadataFromHeaders Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L485" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets the headers of a response that are stored in the metadata of its error, e.g., the identifier that the server gave the request.

```csharp
public HeaderMetadataCollection MetadataFromHeaders { get; }
```

### Property Value
[HeaderMetadataCollection](../HeaderMetadataCollection/HeaderMetadataCollection.md)

The entries: each has the key of the metadata and the names of one or more headers. Empty by default.

## Remarks
Apart from the headers that are read by default (e.g., `Retry-After` and `retry-after-ms` for the retry hint), no header is stored unless an entry names it. An entry stores the first of its headers that has a value, as a [String](https://learn.microsoft.com/dotnet/api/system.string) of at most [MaxHeaderMetadataLength](MapleResultHttpClientOptions_MaxHeaderMetadataLength.md) characters, on every error that is mapped from a response; [HeaderMetadataCollection](../HeaderMetadataCollection/HeaderMetadataCollection.md#remarks) has the rules. A header that needs more than its text (e.g., a value that is parsed, or one that depends on the status code) is read in [ConfigureError](MapleResultHttpClientOptions_ConfigureError.md).

The entries become read-only together with this instance: [Add(String, IEnumerable&lt;String&gt;)](../HeaderMetadataCollection/HeaderMetadataCollection_Add.md), [Clear()](../HeaderMetadataCollection/HeaderMetadataCollection_Clear.md) and [Remove(String)](../HeaderMetadataCollection/HeaderMetadataCollection_Remove.md) then throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception). The entries of [Default](MapleResultHttpClientOptions_Default.md) cannot be changed.

## Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.MetadataFromHeaders.Add("requestId", "X-Request-ID", "Request-Id");
options.MetadataFromHeaders.Add("correlationId", "X-Correlation-ID", "Correlation-ID");

var result = await response.ToResultAsync(options, cancellationToken);
if (result.TryGetError(out var error)
    && error.TryGetMetadata<string>("requestId", out var requestId))
{
    Console.WriteLine($"The request {requestId} failed.");
}
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [HeaderMetadataCollection](../HeaderMetadataCollection/HeaderMetadataCollection.md)
* [Headers of the response](../../../guides/mapping-responses.md#headers-of-the-response)
* [Response Headers](../../../guides/response-headers.md)
