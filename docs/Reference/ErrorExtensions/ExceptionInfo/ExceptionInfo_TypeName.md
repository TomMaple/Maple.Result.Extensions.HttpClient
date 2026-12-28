# ExceptionInfo.TypeName Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.ErrorExtensions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorExtensions/ExceptionInfo.cs#L57" target="_blank">ExceptionInfo.cs</a>

Gets the full name of the type of the exception.

```csharp
public string TypeName { get; }
```

### Property Value
[String](https://learn.microsoft.com/dotnet/api/system.string)

The name, e.g., `System.Text.Json.JsonException`; never `null`.

## See Also
* [ExceptionInfo](ExceptionInfo.md)
