# BodyMetadataFilter.Add Methods
## Definition
Namespace: [Maple.Results.Extensions.HttpClient](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>

Adds an entry that accepts members of a problem details body, so that they are stored in the metadata of its error.

## Overloads
| Name | Description |
| ---- | ----------- |
| [Add(Func&lt;String, Boolean&gt;)](#addfuncstring-boolean) | Adds a function that tells whether a member is stored, from its name, e.g., `name => name.StartsWith("order")`, or `_ => true` for every member. |
| [Add(IEnumerable&lt;String&gt;)](#addienumerablestring) | Adds the names of members that are stored, e.g., `orderId`. |

## Remarks
Names and functions can be mixed: a member is stored when any entry accepts it, whatever the order in which the entries were added. Neither renames a member, and a function never sees a value. See [BodyMetadataFilter](BodyMetadataFilter.md#remarks) for the members that the package decides about itself.


## Add(Func&lt;String, Boolean&gt;)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/BodyMetadataFilter.cs#L126" target="_blank">BodyMetadataFilter.cs</a>

Adds a function that tells whether a member is stored, from its name, e.g., `name => name.StartsWith("order")`, or `_ => true` for every member.

```csharp
public void Add(Func<string, bool> predicate);
```

### Parameters
#### `predicate` [Func](https://learn.microsoft.com/dotnet/api/system.func-2)&lt;[String](https://learn.microsoft.com/dotnet/api/system.string), [Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)&gt;
The function: it gets the name of a member as the body spells it, and returns `true` to store the member. It is not asked about a standard member, a name that the core rejects as a key, or a key that the package reads itself or never reads from a body (see [Add(IEnumerable&lt;String&gt;)](#addienumerablestring)). An exception that it throws is not caught.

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
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/BodyMetadataFilter.cs#L103" target="_blank">BodyMetadataFilter.cs</a>

Adds the names of members that are stored, e.g., `orderId`.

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
One of the names is `null`, empty or white space, starts or ends with white space, matches (in any case) a member of problem details (e.g., `type`, `title`, `status`), or is a key that the package reads itself or never reads from a body: `traceId`, a key of the retry hint (`retryable`, `retryAfterSeconds`, `retryAfterDate`) or a key of [HttpErrorMetadataKeys](../HttpErrorMetadataKeys.md).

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


## See Also
* [BodyMetadataFilter](BodyMetadataFilter.md)
* [Members of the body](../../guides/mapping-responses.md#members-of-the-body)
