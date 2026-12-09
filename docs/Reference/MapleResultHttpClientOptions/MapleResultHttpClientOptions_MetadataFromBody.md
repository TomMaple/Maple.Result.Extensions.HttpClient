# MapleResultHttpClientOptions.MetadataFromBody Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/MapleResultHttpClientOptions.cs#L327" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets the members of a problem details body that are stored in the metadata of its error, e.g., `orderId`.

```csharp
public BodyMetadataFilter MetadataFromBody { get; }
```

### Property Value
[BodyMetadataFilter](../BodyMetadataFilter/BodyMetadataFilter.md)

The names and the functions over the name that accept a member. Empty by default.

## Remarks
Apart from `traceId` and the retry hint (on [RetryAfterStatusCodes](MapleResultHttpClientOptions_RetryAfterStatusCodes.md)), which are read by default, no member that is not a standard one is stored unless an entry accepts it; [BodyMetadataFilter](../BodyMetadataFilter/BodyMetadataFilter.md#remarks) has the rules. A member that needs more (e.g., another key, or a value that is parsed) is read in [ConfigureError](MapleResultHttpClientOptions_ConfigureError.md) from [HttpErrorContext.Content](../HttpErrorContext/HttpErrorContext_Content.md).

The filter becomes read-only together with this instance: [Add](../BodyMetadataFilter/BodyMetadataFilter_Add.md) then throws an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception). The filter of [Default](MapleResultHttpClientOptions_Default.md) cannot be changed.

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
* [Members of the body](../../guides/mapping-responses.md#members-of-the-body)
