# BodyMetadataFilter Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/BodyMetadataFilter.cs" target="_blank">BodyMetadataFilter.cs</a>

The members of a problem details body that are kept as the metadata of its error: names, functions over the name, and types.

```csharp
public sealed class BodyMetadataFilter
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → BodyMetadataFilter

## Remarks
It is the [MetadataFromBody](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MetadataFromBody.md) of the options and is empty by default: a member that is not a standard one (`type`, `title`, `status`, `detail`, `instance`, `errors`, `detailTemplated`) is dropped unless an entry accepts it. The exceptions are `traceId`, which is always kept; a member that [ExtensionsFromBody](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ExtensionsFromBody.md) reads as an item; and the retry hint (`retryAfter` and `retryable`), which becomes items, whatever the entries accept.

A member is kept when any entry accepts it, in whatever order the entries were added: a name matches it ignoring the case, and a function is asked with its name. `Add(_ => true)` keeps every member. It becomes a raw member of the error ([RawMembers](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorExtensionCollection/ErrorExtensionCollection_RawMembers.md)), with its own name: a text, a number, a `Boolean` or `null` as a plain .NET value, and an object or an array as a [JsonElement](https://learn.microsoft.com/dotnet/api/system.text.json.jsonelement). Its texts are cut to [MaxErrorTextLength](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorTextLength.md). [GetMetadata](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/MetadataExtensions/MetadataExtensions_GetMetadata.md) and [TryGetMetadata](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/MetadataExtensions/MetadataExtensions_TryGetMetadata.md) read it, and so does [Error.TryGet](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGet.md) for a public item with that name.

The body of another service is not trusted, and the metadata of an error goes wherever the error goes: into the logs, and into the problem details that a service writes when it passes the error on. A member under a name that no entry knows (e.g., the `exception` of the developer exception page of ASP.NET Core, with the headers of the request) is therefore dropped.

An instance is created by its options, and it becomes read-only together with them; after that, the methods that change it throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception).

## Methods
| Name | Description |
| ---- | ----------- |
| [Add(Func&lt;String, Boolean&gt;)](BodyMetadataFilter_Add.md#addfuncstring-boolean) | Adds a function that tells whether a member is kept, from its name. |
| [Add(IEnumerable&lt;String&gt;)](BodyMetadataFilter_Add.md#addienumerablestring) | Adds the names of members that are kept, e.g., `orderId`. |
| [Add&lt;T&gt;(String)](BodyMetadataFilter_Add.md#addtstring) | Adds a member whose value is stored in the metadata as a `T`. |
| [Clear()](BodyMetadataFilter_Clear.md) | Removes every entry: the names, the types and the functions. |
| [Remove(String)](BodyMetadataFilter_Remove.md) | Removes the name of a member, whether it was added with a type, without one, or both. |

## Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.MetadataFromBody.Add("balance", "accounts");
options.MetadataFromBody.Add(name => name.StartsWith("x-", StringComparison.Ordinal));

var result = await response.ToResultFromJsonAsync<Order>(options, cancellationToken);
if (result.TryGetError(out var error)
    && error.TryGetMetadata<int>("balance", out var balance))
{
    Console.WriteLine($"The balance is {balance}.");
}
```

```csharp
// Every member, for a service of your own whose errors are read in full.
services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options => options.MetadataFromBody.Add(_ => true));
```

## See Also
* [BodyExtensionRegistry](../BodyExtensionRegistry/BodyExtensionRegistry.md)
* [MapleResultHttpClientOptions.MetadataFromBody](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MetadataFromBody.md)
* [MapleResultHttpClientOptions.MaxErrorTextLength](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorTextLength.md)
* [Members as metadata](../../../guides/mapping-responses.md#members-as-metadata)
