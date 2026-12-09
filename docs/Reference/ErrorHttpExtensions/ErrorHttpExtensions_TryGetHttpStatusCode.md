# ErrorHttpExtensions.TryGetHttpStatusCode(Error, HttpStatusCode) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorHttpExtensions.cs#L53" target="_blank">ErrorHttpExtensions.cs</a>

Gets the HTTP status code of the response that the error was mapped from, stored under [HttpMetadataKeys.HttpStatusCode](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Http/HttpMetadataKeys.md) of the core.

```csharp
public static bool TryGetHttpStatusCode(this Error error, out HttpStatusCode statusCode);
```

### Parameters
#### `error` [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md)
The error.

#### `statusCode` [HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)
When this method returns, the status code if the error has one; otherwise, the default value (`0`).

### Returns
#### [Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)
`true` if the error has a status code; otherwise, `false`.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `error` is `null`.

## Remarks
The key is found whatever its case. The value is written as an `Int32`; because a number comes back from JSON in whatever type the deserializer chose, any integral type and a `Decimal`, `Double` or `Single` without a fraction are read as well. The number has to be from 0 to 999, the range of an [HttpResponseMessage](https://learn.microsoft.com/dotnet/api/system.net.http.httpresponsemessage); any other value (e.g., a text) counts as absent.

An error that was not mapped from a response (e.g., one created by the application) has no status code.

## Examples
```csharp
if (error.TryGetHttpStatusCode(out var statusCode)
    && statusCode == HttpStatusCode.Conflict)
{
    // reload the resource and try again
}
```

## See Also
* [ErrorHttpExtensions](ErrorHttpExtensions.md)
* [HttpErrorMetadataKeys](../HttpErrorMetadataKeys.md)
