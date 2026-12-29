# RateLimitResetCollection.Remove(String) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitResetCollection.cs#L146" target="_blank">RateLimitResetCollection.cs</a>

Removes the entry of a reset header, e.g., to add it again with another format; it is read after the other entries then.

```csharp
public bool Remove(string headerName);
```

### Parameters
#### `headerName` [String](https://learn.microsoft.com/dotnet/api/system.string)
The name of the reset header, e.g., `x-ratelimit-reset`; it ignores the case.

### Returns
#### [Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)
`true` if the entry was removed; `false` if no entry has the reset header.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
`headerName` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the collection are read-only.

## Remarks
The first reset that counts is the hint, so the order of the entries matters.

## Examples
A client whose service sends seconds where the defaults expect a Unix time:

```csharp
services
    .AddHttpClient("orders")
    .AddMapleResult(options =>
    {
        options.RateLimitResets.Remove("x-ratelimit-reset");
        options.RateLimitResets.Add("x-ratelimit-reset", RateLimitResetFormat.Seconds, "x-ratelimit-remaining");
    });
```

## See Also
* [RateLimitResetCollection](RateLimitResetCollection.md)
* [Clear()](RateLimitResetCollection_Clear.md)
* [The defaults of every client](../../../guides/options-and-dependency-injection.md#the-defaults-of-every-client)
