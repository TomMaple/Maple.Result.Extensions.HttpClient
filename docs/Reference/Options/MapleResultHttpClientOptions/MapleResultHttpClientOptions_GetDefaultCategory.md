# MapleResultHttpClientOptions.GetDefaultCategory(HttpStatusCode) Method
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/MapleResultHttpClientOptions.cs#L514" target="_blank">MapleResultHttpClientOptions.cs</a>

Returns the category that a status code of an error response is read as by default.

```csharp
public static ErrorCategory GetDefaultCategory(HttpStatusCode statusCode);
```

### Parameters
#### `statusCode` [HttpStatusCode](https://learn.microsoft.com/dotnet/api/system.net.httpstatuscode)
The status code of the response.

### Returns
#### [ErrorCategory](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorCategory.md)
The category.

## Remarks
| Status code | Category |
| --- | --- |
| 400, 413, 414, 431 | `Validation` |
| 401 | `Unauthenticated` |
| 403 | `PermissionDenied` |
| 404, 410 | `NotFound` |
| 408, 504 | `Timeout` |
| 409, 412, 423 | `Conflict` |
| 429 | `LimitExceeded` |
| 501 | `NotImplemented` |
| 502, 503 | `Unavailable` |
| 500, any other 5xx, and an invalid code (0–99, 600–999) | `Critical` |
| 422 and any other 1xx, 2xx, 3xx or 4xx | `Failure` |

This is the mapping of the [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#category-and-status) of *Maple.Result*. A server error is never read as `Failure`, which is an expected error. A code outside 100–599 is invalid, and a client processes it as a 5xx (*RFC 9110*, section 15): implementations use 600–999 for statuses that are not HTTP ones, e.g., the errors of a library. [MapStatus](MapleResultHttpClientOptions_MapStatus.md) can read some codes differently; this method does not call it.

## See Also
* [MapleResultHttpClientOptions](MapleResultHttpClientOptions.md)
* [The category of a status code](../../../guides/mapping-responses.md#the-category-of-a-status-code)
