# ErrorHttpExtensions Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/ErrorHttpExtensions.cs" target="_blank">ErrorHttpExtensions.cs</a>

Extension methods of [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) that read what this package stores about the HTTP response of an error.

```csharp
public static class ErrorHttpExtensions
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → ErrorHttpExtensions

## Remarks
The retry hint of the headers (e.g., `Retry-After`) is read with the extension methods of *Maple.Result.Extensions.Resilience.Abstractions*, e.g., [TryGetRetryAfter](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/ErrorResilienceExtensions/ErrorResilienceExtensions_TryGetRetryAfter.md) and [IsRetryable](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/ErrorResilienceExtensions/ErrorResilienceExtensions_IsRetryable.md).

The members are declared in a C# 14 extension block (`extension(Error error)`). They compile to the static extension methods shown on their pages, which every C# version and other .NET languages can call.

## Methods
| Name | Description |
| ---- | ----------- |
| [TryGetHttpStatusCode(Error, HttpStatusCode)](ErrorHttpExtensions_TryGetHttpStatusCode.md) | Gets the HTTP status code of the response that the error was mapped from. |

## See Also
* [HttpErrorMetadataKeys](../HttpErrorMetadataKeys.md)
* [Reading the hint](../../guides/retry-hint.md#reading-the-hint)
