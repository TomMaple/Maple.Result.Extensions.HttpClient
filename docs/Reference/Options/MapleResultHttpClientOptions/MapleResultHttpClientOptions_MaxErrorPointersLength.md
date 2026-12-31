# MapleResultHttpClientOptions.MaxErrorPointersLength Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L374" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets or sets the greatest total length of the pointers that the error details of one body have, in characters (`char` values); an error detail whose pointer does not fit is kept without it.

```csharp
public int? MaxErrorPointersLength { get; set; }
```

### Property Value
[Nullable](https://learn.microsoft.com/dotnet/api/system.nullable-1)&lt;[Int32](https://learn.microsoft.com/dotnet/api/system.int32)&gt;

The length, or `null` for no limit; the default is 1 048 576.

### Exceptions
#### [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)
The value is zero or negative.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The value is set on a read-only instance.

## Remarks
The `errors` object of ASP.NET Core has a key once for all its messages, while each message becomes an [ErrorDetail](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorDetail/ErrorDetail.md) with the pointer of the key. The pointer is repeated wherever the error is written (e.g., a log), so without a limit a small body with a long key and many messages makes an error that is many times larger, up to more than the memory holds. Use `null` only for a service that you trust.

The pointers are counted in the order of the body, for this object and for the array of *RFC 9457*. A pointer is never cut, as a part of it would point to something else: `ErrorDetail.PropertyPointer` is `null` when the pointer would exceed the limit, and a shorter one after it can still fit. The messages are all kept.

## Examples
```csharp
// 64 Ki characters, e.g., for a service with few messages in an error.
var options = new MapleResultHttpClientOptions { MaxErrorPointersLength = 64 * 1024 };
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [MaxErrorContentSize](MapleResultHttpClientOptions_MaxErrorContentSize.md)
* [MaxErrorTextLength](MapleResultHttpClientOptions_MaxErrorTextLength.md)
* [The length of the pointers](../../../guides/mapping-responses.md#the-length-of-the-pointers)
