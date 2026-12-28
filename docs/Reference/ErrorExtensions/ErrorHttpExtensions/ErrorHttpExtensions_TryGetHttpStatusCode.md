# ErrorHttpExtensions.TryGetHttpStatusCode(Error, HttpStatusCode) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/ErrorHttpExtensions.cs#L37" target="_blank">ErrorHttpExtensions.cs</a>

Gets the HTTP status code of the response that the error was mapped from: the [StatusCode](../HttpResponseStatus/HttpResponseStatus_StatusCode.md) of its [HttpResponseStatus](../HttpResponseStatus/HttpResponseStatus.md) item.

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
* [HttpResponseStatus](../HttpResponseStatus/HttpResponseStatus.md)
