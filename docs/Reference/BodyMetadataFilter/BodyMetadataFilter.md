# BodyMetadataFilter Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/BodyMetadataFilter.cs" target="_blank">BodyMetadataFilter.cs</a>

The members of a problem details body that are stored in the metadata of its error: names, functions over the name, or both.

```csharp
public sealed class BodyMetadataFilter
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → BodyMetadataFilter

## Remarks
It is the [MetadataFromBody](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MetadataFromBody.md) of the options and is empty by default: a member that is not a standard one (`type`, `title`, `status`, `detail`, `instance`, `errors`, `detailTemplated`) is stored only because an entry accepts it, apart from the keys that the package reads itself: `traceId` always, and the retry hint (`retryable`, `retryAfterSeconds`, `retryAfterDate`) on the status codes of [RetryAfterStatusCodes](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RetryAfterStatusCodes.md). The keys of [HttpErrorMetadataKeys](../HttpErrorMetadataKeys.md) are never read from a member of their name: they describe the call of this client, or, for `problemStatusCode`, the `status` member of problem details of a success.

A member is kept when any entry accepts it, in whatever order the entries were added: a name matches it ignoring the case, and a function is asked with its name. `Add(_ => true)` keeps every member. A member keeps its own name as the key, and its value is read as a plain .NET value, with its texts cut to [MaxErrorTextLength](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorTextLength.md).

The body of another service is not trusted, and the metadata of an error goes wherever the error goes: into the logs, and into the problem details that a service writes when it passes the error on. A member under a name that no entry knows (e.g., the `exception` of the developer exception page of ASP.NET Core, with the headers of the request) is therefore dropped.

An instance is created by its options, and it becomes read-only together with them; after that, [Add](BodyMetadataFilter_Add.md) throws an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception).

## Methods
| Name | Description |
| ---- | ----------- |
| [Add(Func&lt;String, Boolean&gt;)](BodyMetadataFilter_Add.md#addfuncstring-boolean) | Adds a function that tells whether a member is stored, from its name. |
| [Add(IEnumerable&lt;String&gt;)](BodyMetadataFilter_Add.md#addienumerablestring) | Adds the names of members that are stored, e.g., `orderId`. |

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
* [MapleResultHttpClientOptions.MetadataFromBody](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MetadataFromBody.md)
* [MapleResultHttpClientOptions.MaxErrorTextLength](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorTextLength.md)
* [Members of the body](../../guides/mapping-responses.md#members-of-the-body)
