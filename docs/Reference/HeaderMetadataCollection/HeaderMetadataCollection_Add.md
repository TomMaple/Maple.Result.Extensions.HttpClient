# HeaderMetadataCollection.Add(String, IEnumerable&lt;String&gt;) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HeaderMetadataCollection.cs#L127" target="_blank">HeaderMetadataCollection.cs</a>

Adds an entry: the first of the headers that a response has is stored in the metadata of its error under the key.

```csharp
public void Add(string key, params IEnumerable<string> headerNames);
```

### Parameters
#### `key` [String](https://learn.microsoft.com/dotnet/api/system.string)
The key of the metadata, in the style of the other keys (camel case, e.g., `requestId`). The keys ignore the case.

#### `headerNames` [IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable-1)&lt;[String](https://learn.microsoft.com/dotnet/api/system.string)&gt;
The names of the headers, e.g., `X-Request-ID`, in the order in which they are looked up; the names ignore the case. Several entries can name the same header. The names are given one by one or as a collection, which is read once and copied.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
`key` or `headerNames` is `null`.

#### [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)
`key` is empty or white space, starts or ends with white space, or matches (in any case) a member of problem details (e.g., `type`, `title`, `status`), a key of [HttpErrorMetadataKeys](../HttpErrorMetadataKeys.md), a key of the retry hint (`retryAfterSeconds`, `retryAfterDate`, `retryable`) or the key of another entry.

-or-

`headerNames` is empty, or one of the names is not a field name (a token of *RFC 9110*, section 5.1) or is, in any case, `Authorization`, `Proxy-Authorization`, `Cookie`, `Set-Cookie`, `Authentication-Info` or `Proxy-Authentication-Info`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the collection are read-only.

## Remarks
A mistake in the configuration is reported here, when the application starts, and not when a response is mapped. A header that carries credentials is never stored, as the metadata of an error is logged and written into problem details that other services read.

The names are copied: a change of the collection afterwards does not change the entry. See [HeaderMetadataCollection](HeaderMetadataCollection.md#remarks) for how a value is read.

## Examples
```csharp
services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options => options.MetadataFromHeaders.Add("requestId", "X-Request-ID", "Request-Id"));
```

```csharp
// The names can come from a collection, e.g., from the settings of the application.
IReadOnlyList<string> headerNames = settings.RequestIdHeaders;
options.MetadataFromHeaders.Add("requestId", headerNames);
```

## See Also
* [HeaderMetadataCollection](HeaderMetadataCollection.md)
* [Headers of the response](../../guides/mapping-responses.md#headers-of-the-response)
