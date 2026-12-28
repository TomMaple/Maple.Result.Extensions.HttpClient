# HttpErrorContext.DefaultCategory Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorContext.cs#L84" target="_blank">HttpErrorContext.cs</a>

Gets the category that the status code of the response maps to.

```csharp
public ErrorCategory DefaultCategory { get; }
```

### Property Value
[ErrorCategory](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorCategory.md)

## Remarks
It is the result of [MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md), or of [GetDefaultCategory(HttpStatusCode)](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_GetDefaultCategory.md) when that function is not set or returns `null`. A success status code is never passed to the function: for the errors of a response with a success status code (see [HttpClientErrors](../HttpClientErrors/HttpClientErrors.md)), this is `Failure`.

For problem details of a success ([MapSuccessProblemDetailsAsError](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapSuccessProblemDetailsAsError.md)), the [ProblemStatusCode](HttpErrorContext_ProblemStatusCode.md) maps instead when it is an error code (400 to 599); otherwise, this is `Failure`.

## See Also
* [HttpErrorContext](HttpErrorContext.md)
