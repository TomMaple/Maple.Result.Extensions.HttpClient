# MapleResultHttpClientOptions.MetadataFromBody Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L468" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets the members of a problem details body that are kept as the metadata of its error, e.g., `orderId`.

```csharp
public BodyMetadataFilter MetadataFromBody { get; }
```

### Property Value
[BodyMetadataFilter](../BodyMetadataFilter/BodyMetadataFilter.md)

The names, the functions over the name and the types that accept a member. Empty by default.

## Remarks
Apart from `traceId` and the retry hint (`retryAfter` and `retryable`), which are read by default, a member that is not a standard one is dropped unless an entry accepts it; [BodyMetadataFilter](../BodyMetadataFilter/BodyMetadataFilter.md#remarks) has the rules. A member that the code reads as an extension item is added to [ExtensionsFromBody](MapleResultHttpClientOptions_ExtensionsFromBody.md). A member that needs more (e.g., another key, or a value that is parsed) is read in [ConfigureError](MapleResultHttpClientOptions_ConfigureError.md) from [HttpErrorContext.Content](../../HttpErrorContext/HttpErrorContext_Content.md).

The filter becomes read-only together with this instance: [Add](../BodyMetadataFilter/BodyMetadataFilter_Add.md), [Clear()](../BodyMetadataFilter/BodyMetadataFilter_Clear.md) and [Remove(String)](../BodyMetadataFilter/BodyMetadataFilter_Remove.md) then throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception). The filter of [Default](MapleResultHttpClientOptions_Default.md) cannot be changed.

## Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.MetadataFromBody.Add("balance", "accounts");
options.MetadataFromBody.Add(name => name.StartsWith("x-", StringComparison.Ordinal));

var result = await response.ToResultAsync(options, cancellationToken);
if (result.TryGetError(out var error)
    && error.TryGetMetadata<int>("balance", out var balance))
{
    Console.WriteLine($"The balance is {balance}.");
}
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [BodyMetadataFilter](../BodyMetadataFilter/BodyMetadataFilter.md)
* [Members as metadata](../../../guides/mapping-responses.md#members-as-metadata)
