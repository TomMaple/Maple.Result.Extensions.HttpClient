# MapleResultHttpClientOptions.MapBaseUri Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L228" target="_blank">MapleResultHttpClientOptions.cs</a>

Gets or sets a function that chooses the base *URI* against which a relative `type` or `instance` of a problem details body (e.g., `out-of-credit`) is resolved.

```csharp
public Func<Uri, Uri?>? MapBaseUri { get; set; }
```

### Property Value
[Func](https://learn.microsoft.com/dotnet/api/system.func-2)&lt;[Uri](https://learn.microsoft.com/dotnet/api/system.uri), [Uri](https://learn.microsoft.com/dotnet/api/system.uri)&gt;

The function, or `null` (the default) to resolve against the *URI* of the request, without its username, password and query.

### Exceptions
#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The value is set on a read-only instance.

## Remarks
The function gets the *URI* of the request without its username, password and query, which can be credentials, and returns an absolute *URI*. The scheme, the host, the port and the path of that *URI* become a part of the error, which is logged and sent on: set the function when one of them is not for others, e.g., a token in the path or the name of an internal host. With `null` as its result, the reference is not resolved and counts as invalid: such a `type` is `about:blank`, and such an `instance` is `null`. Return `null` for this, not `about:blank`: that is an absolute *URI*, so the reference is resolved against it (e.g., to `about:out-of-credit`). See [The base of a relative URI](../../../guides/mapping-responses.md#the-base-of-a-relative-uri) for more such bases.

It is called for each relative reference that does not start with `/`, when the *URI* of the request is known. An absolute *URI* and a reference that starts with `/` are kept as sent.

A relative *URI* as its result makes the method that maps the response throw an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception), and an exception that the function throws is not caught. It may run on a thread-pool thread, without the [SynchronizationContext](https://learn.microsoft.com/dotnet/api/system.threading.synchronizationcontext) of the caller (see [HttpResponseMessageExtensions](../../HttpResponseMessageExtensions/HttpResponseMessageExtensions.md#remarks)).

## Examples
```csharp
// The path of this API has a token: resolve against the root.
var options = new MapleResultHttpClientOptions { MapBaseUri = uri => new Uri(uri, "/") };
```

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [The base of a relative URI](../../../guides/mapping-responses.md#the-base-of-a-relative-uri)
