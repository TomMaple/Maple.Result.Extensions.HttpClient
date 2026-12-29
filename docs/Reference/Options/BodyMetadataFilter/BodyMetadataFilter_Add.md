# BodyMetadataFilter.Add Methods
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>

Adds an entry that accepts members of a problem details body, so that they are kept as the metadata of its error.

## Overloads
| Name | Description |
| ---- | ----------- |
| [Add(Func&lt;String, Boolean&gt;)](#addfuncstring-boolean) | Adds a function that tells whether a member is kept, from its name, e.g., `name => name.StartsWith("order")`, or `_ => true` for every member. |
| [Add(IEnumerable&lt;String&gt;)](#addienumerablestring) | Adds the names of members that are kept, e.g., `orderId`. |
| [Add&lt;T&gt;(String)](#addtstring) | Adds a member whose value is stored in the metadata as a `T`. |

## Remarks
Names, functions and types can be mixed: a member is kept when any entry accepts it, whatever the order in which the entries were added, and an entry with a type wins. None renames a member, and a function never sees a value. See [BodyMetadataFilter](BodyMetadataFilter.md#remarks) for the members that the package decides about itself.


## Add(Func&lt;String, Boolean&gt;)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/BodyMetadataFilter.cs#L112" target="_blank">BodyMetadataFilter.cs</a>

Adds a function that tells whether a member is kept, from its name, e.g., `name => name.StartsWith("order")`, or `_ => true` for every member.

```csharp
public void Add(Func<string, bool> predicate);
```

### Parameters
#### `predicate` [Func](https://learn.microsoft.com/dotnet/api/system.func-2)&lt;[String](https://learn.microsoft.com/dotnet/api/system.string), [Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)&gt;
The function: it gets the name of a member as the body spells it, and returns `true` to keep the member. It is not asked about a standard member (in any case), a name that is blank or has white space at its ends, `traceId`, a retry hint that is read or dropped, or a member that another entry or [ExtensionsFromBody](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_ExtensionsFromBody.md) names. An exception that it throws is not caught.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
`predicate` is `null`.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the filter are read-only.

### Remarks
The function runs for every member of every body that no name accepts, while the response is mapped: keep it fast and free of side effects. It may run on several threads at once, as the options are shared.

### Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.MetadataFromBody.Add(name => name.StartsWith("x-", StringComparison.Ordinal));
```


## Add(IEnumerable&lt;String&gt;)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/BodyMetadataFilter.cs#L88" target="_blank">BodyMetadataFilter.cs</a>

Adds the names of members that are kept, e.g., `orderId`.

```csharp
public void Add(params IEnumerable<string> memberNames);
```

### Parameters
#### `memberNames` [IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable-1)&lt;[String](https://learn.microsoft.com/dotnet/api/system.string)&gt;
The names of the members, given one by one or as a collection, which is read once; the names ignore the case. A name that is added twice is kept once, and no name adds nothing. The names are checked and added one by one: when one is not valid, the names before it stay added.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
`memberNames` is `null`.

#### [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)
One of the names is `null`, empty or white space, starts or ends with white space, or matches (in any case) a standard member of problem details (e.g., `type`, `title`, `status`).

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the filter are read-only.

### Remarks
A mistake in the configuration is reported here, when the application starts, and not when a response is mapped. A name matches a member in any case, and the metadata key is the name as the body spells it.

### Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.MetadataFromBody.Add("balance", "accounts");
```

```csharp
// The names can come from a collection, e.g., from the settings of the application.
IReadOnlyList<string> memberNames = settings.ErrorMembers;
options.MetadataFromBody.Add(memberNames);
```


## Add&lt;T&gt;(String)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/BodyMetadataFilter.cs#L140" target="_blank">BodyMetadataFilter.cs</a>

Adds a member whose value is stored in the metadata as a `T`, deserialized with [JsonSerializerOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md).

```csharp
public void Add<T>(string memberName);
```

### Type Parameters
#### `T`
The type of the value, e.g., a class of the application.

### Parameters
#### `memberName` [String](https://learn.microsoft.com/dotnet/api/system.string)
The name of the member, e.g., `address`; it ignores the case.

### Exceptions
#### [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)
`memberName` is not valid (see [Add(IEnumerable&lt;String&gt;)](#addienumerablestring)), or was added with a type already.

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the filter are read-only.

### Remarks
[TryGetMetadata&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/MetadataExtensions/MetadataExtensions_TryGetMetadata.md) returns the value. A value that cannot be deserialized, and `null`, stay a raw member of the error, as if only the name had been added. The entry wins over a name and a function that accept the member too.

A trimmed or Native AOT application needs the metadata of `T` in the options, as for any type that it reads: without it, mapping a response that has the member throws a [NotSupportedException](https://learn.microsoft.com/dotnet/api/system.notsupportedexception).

### Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.MetadataFromBody.Add<Address>("address");

var result = await response.ToResultAsync(options, cancellationToken);
if (result.TryGetError(out var error)
    && error.TryGetMetadata<Address>("address", out var address))
{
    Console.WriteLine(address.City);
}
```


## See Also
* [BodyMetadataFilter](BodyMetadataFilter.md)
* [Members as metadata](../../../guides/mapping-responses.md#members-as-metadata)
