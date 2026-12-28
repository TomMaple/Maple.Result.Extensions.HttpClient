# HttpErrorContext.IsContentTruncated Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorContext.cs#L116" target="_blank">HttpErrorContext.cs</a>

Gets a value indicating whether the body is longer than [MapleResultHttpClientOptions.MaxErrorContentSize](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorContentSize.md), so that [Content](HttpErrorContext_Content.md) is only its start.

```csharp
public bool IsContentTruncated { get; }
```

### Property Value
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

## Remarks
A body that was cut is not parsed: the error is the one of the status code, as for a response without a body, and a `mapError` function gets `null` (or the default value) for the body. Its headers are still read.

## Examples
```csharp
var options = new MapleResultHttpClientOptions
{
    ConfigureError = (context, builder) =>
    {
        if (context.IsContentTruncated)
            builder.WithMetadata("bodyTruncated", true);
    }
};
```

## See Also
* [HttpErrorContext](HttpErrorContext.md)
* [MapleResultHttpClientOptions.MaxErrorContentSize](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorContentSize.md)
