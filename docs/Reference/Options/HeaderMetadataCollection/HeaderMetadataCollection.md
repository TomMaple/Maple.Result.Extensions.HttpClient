# HeaderMetadataCollection Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/HeaderMetadataCollection.cs" target="_blank">HeaderMetadataCollection.cs</a>

The headers of a response that are stored in the metadata of its error: each entry has the key of the metadata and the names of one or more headers.

```csharp
public sealed class HeaderMetadataCollection : IReadOnlyCollection<KeyValuePair<string, IReadOnlyList<string>>>
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → HeaderMetadataCollection

Implements [IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable-1)&lt;[KeyValuePair](https://learn.microsoft.com/dotnet/api/system.collections.generic.keyvaluepair-2)&lt;[String](https://learn.microsoft.com/dotnet/api/system.string), [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist-1)&lt;[String](https://learn.microsoft.com/dotnet/api/system.string)&gt;&gt;&gt;, [IReadOnlyCollection](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlycollection-1)&lt;[KeyValuePair](https://learn.microsoft.com/dotnet/api/system.collections.generic.keyvaluepair-2)&lt;[String](https://learn.microsoft.com/dotnet/api/system.string), [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist-1)&lt;[String](https://learn.microsoft.com/dotnet/api/system.string)&gt;&gt;&gt;, [IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.ienumerable)

## Remarks
It is the [MetadataFromHeaders](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MetadataFromHeaders.md) of the options and is empty by default: a header is stored only because an entry names it. There is no setting for all headers, and the headers of the request are never read. An entry is read on every error that is mapped from a response, also on the errors of [HttpClientErrors](../../HttpClientErrors/HttpClientErrors.md).

An entry stores the first of its headers that has a value, as a [String](https://learn.microsoft.com/dotnet/api/system.string), e.g., to be read with [TryGetMetadata&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/MetadataExtensions/MetadataExtensions_TryGetMetadata.md) of the core. A name is looked up in the headers of the response ([HttpResponseMessage.Headers](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage.headers)) and then in the headers of its content; the trailers are not read. The value is the one of the field (*RFC 9110*, section 5.3): the lines of a header that was sent several times are joined with a comma and a space, and the text is never read as a number or a `bool`.

A value of a response is not trusted: control characters are removed, white space at both ends is trimmed, and the text is cut to [MaxHeaderMetadataLength](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxHeaderMetadataLength.md) characters. A header that has no value after that counts as missing. The entry is set after the body was mapped, so it replaces a member of the body with the same key (in any case), and before [ConfigureError](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ConfigureError.md) runs.

An instance is created by its options, and it becomes read-only together with them; after that, the methods that change it throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception). Enumerating the collection gives the entries in the order in which they were added.

## Properties
| Name | Description |
| ---- | ----------- |
| [Count](HeaderMetadataCollection_Count.md) | Gets the number of entries. |

## Methods
| Name | Description |
| ---- | ----------- |
| [Add(String, IEnumerable&lt;String&gt;)](HeaderMetadataCollection_Add.md) | Adds an entry: the first of the headers that a response has is stored in the metadata of its error under the key. |
| [Clear()](HeaderMetadataCollection_Clear.md) | Removes every entry, so that no header is stored. |
| [GetEnumerator()](HeaderMetadataCollection_GetEnumerator.md) | Returns an enumerator of the entries, in the order in which they were added: the key of the metadata and the names of its headers. |
| [Remove(String)](HeaderMetadataCollection_Remove.md) | Removes the entry with the key. |

## Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.MetadataFromHeaders.Add("requestId", "X-Request-ID", "Request-Id");
options.MetadataFromHeaders.Add("correlationId", "X-Correlation-ID", "Correlation-ID");

var result = await response.ToResultFromJsonAsync<Order>(options, cancellationToken);
if (result.TryGetError(out var error)
    && error.TryGetMetadata<string>("requestId", out var requestId))
{
    Console.WriteLine($"The request {requestId} failed.");
}
```

```csharp
// A collection initializer adds the entries too.
private static readonly MapleResultHttpClientOptions Options = new()
{
    MetadataFromHeaders =
    {
        { "requestId", "X-Request-ID", "Request-Id" },
        { "errorCode", "x-ms-error-code" }
    }
};
```

## See Also
* [MapleResultHttpClientOptions.MetadataFromHeaders](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MetadataFromHeaders.md)
* [MapleResultHttpClientOptions.MaxHeaderMetadataLength](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxHeaderMetadataLength.md)
* [Headers of the response](../../../guides/mapping-responses.md#headers-of-the-response)
