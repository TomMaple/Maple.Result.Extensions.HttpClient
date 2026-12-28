# ExceptionInfo Constructor
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/ExceptionInfo.cs#L38" target="_blank">ExceptionInfo.cs</a>

Initializes a new instance of the [ExceptionInfo](ExceptionInfo.md) record.

```csharp
public sealed record ExceptionInfo(string TypeName, string? Message) : IErrorExtension<ExceptionInfo>;
```

### Parameters
#### `TypeName` [String](https://learn.microsoft.com/dotnet/api/system.string)
The full name of the type of the exception, e.g., `System.Text.Json.JsonException`.

#### `Message` [String](https://learn.microsoft.com/dotnet/api/system.string)
The message of the exception, or `null`.


### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
`TypeName` is `null`.

## Remarks
The package creates the item itself. Application code creates one for an error of its own that should look like one of this package, e.g., in a test.

## See Also
* [ExceptionInfo](ExceptionInfo.md)
