# RateLimitReset Class
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/RateLimitReset.cs" target="_blank">RateLimitReset.cs</a>

An entry of [MapleResultHttpClientOptions.RateLimitResets](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RateLimitResets.md): a reset header of a rate limit, its format, and the header that says whether the limit is used up.

```csharp
public sealed class RateLimitReset
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → RateLimitReset

## Remarks
An entry is created by [Add(String, RateLimitResetFormat, String)](../RateLimitResetCollection/RateLimitResetCollection_Add.md), which checks it, and cannot be changed.

## Properties
| Name | Description |
| ---- | ----------- |
| [Format](RateLimitReset_Format.md) | Gets the format of the value of the reset header. |
| [HeaderName](RateLimitReset_HeaderName.md) | Gets the name of the reset header, e.g., `x-ratelimit-reset`. |
| [RemainingHeaderName](RateLimitReset_RemainingHeaderName.md) | Gets the name of the header with what is left of the limit, e.g., `x-ratelimit-remaining`, or `null`. |

## See Also
* [RateLimitResetCollection](../RateLimitResetCollection/RateLimitResetCollection.md)
