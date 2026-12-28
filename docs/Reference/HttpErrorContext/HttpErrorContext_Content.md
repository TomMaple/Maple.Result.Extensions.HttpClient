# HttpErrorContext.Content Property
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/HttpErrorContext.cs#L66" target="_blank">HttpErrorContext.cs</a>

Gets the body of an error response as text, read once.

```csharp
public string Content { get; }
```

### Property Value
[String](https://learn.microsoft.com/dotnet/api/system.string)

The text of the body; empty when there is none.

## Remarks
It is the raw text, also when it could not be read as the type of the error body: a `mapError` function that gets `null` can read the body here (e.g., an HTML page of a proxy or a plain-text message). It is empty when the response has no body, when reading it failed ([HttpClientErrors.UnreadableContent](../HttpClientErrors/HttpClientErrors.UnreadableContent.md)), and for a response with a success status code, whose content is not read as text ([HttpClientErrors.InvalidSuccessContent](../HttpClientErrors/HttpClientErrors.InvalidSuccessContent.md)). Use this text instead of reading the content of the [Response](HttpErrorContext_Response.md) again.

A body over [MapleResultHttpClientOptions.MaxErrorContentSize](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MaxErrorContentSize.md) is read only up to that size: this is then its start, without a character that the limit splits, and [IsContentTruncated](HttpErrorContext_IsContentTruncated.md) is `true`.

## See Also
* [HttpErrorContext](HttpErrorContext.md)
* [IsContentTruncated](HttpErrorContext_IsContentTruncated.md)
