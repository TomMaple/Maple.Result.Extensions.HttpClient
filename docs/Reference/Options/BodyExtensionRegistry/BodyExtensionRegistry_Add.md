# BodyExtensionRegistry.Add Methods
## Definition
Namespace: [Maple.Results.Extensions.HttpClient.Options](../namespace.md)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>

Adds an extension item that is read from a member of a problem details body.

## Overloads
| Name | Description |
| ---- | ----------- |
| [Add&lt;T&gt;()](#addt) | Adds a public item, which is read from the member that has its name, with its own method. |
| [Add&lt;T&gt;(String, Func&lt;JsonElement, T&gt;)](#addtstring-funcjsonelement-t) | Adds an item that a function creates from a member. |
| [Add&lt;T&gt;(String)](#addtstring) | Adds an item that is deserialized from a member. |

## Remarks
A member can be added once: it becomes one item. A mistake in the configuration is reported here, when the application starts, and not when a response is mapped. See [BodyExtensionRegistry](BodyExtensionRegistry.md#remarks) for the rules.


## Add&lt;T&gt;()
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/BodyExtensionRegistry.cs#L87" target="_blank">BodyExtensionRegistry.cs</a>

Adds a public item, which is read from the member that has its name ([MemberName](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtensionT/IPublicErrorExtensionT_MemberName.md)), with its own method ([TryReadValue](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtensionT/IPublicErrorExtensionT_TryReadValue.md)).

```csharp
public void Add<T>()
    where T : class, IPublicErrorExtension<T>;
```

### Type Parameters
#### `T`
The type of the item, an [IPublicErrorExtension&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtensionT/IPublicErrorExtensionT.md).

### Exceptions
#### [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)
The name of the item is not valid for a member (see [Add&lt;T&gt;(String)](#addtstring)) or was added already, or the item is [Metadata](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Metadata/Metadata.md).

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the registry are read-only.

### Remarks
The method gets a plain value for a text, a number, a `Boolean` or `null`, and a [JsonElement](https://learn.microsoft.com/dotnet/api/system.text.json.jsonelement) for an object or an array. An exception that it throws is not caught.

### Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.ExtensionsFromBody.Add<QuotaDetails>(); // reads the member “quota”, the MemberName of the item
```


## Add&lt;T&gt;(String, Func&lt;JsonElement, T&gt;)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/BodyExtensionRegistry.cs#L135" target="_blank">BodyExtensionRegistry.cs</a>

Adds an item that a function creates from a member.

```csharp
public void Add<T>(string memberName, Func<JsonElement, T?> map)
    where T : class, IErrorExtension<T>;
```

### Type Parameters
#### `T`
The type of the item, an [IErrorExtension&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtensionT/IErrorExtensionT.md).

### Parameters
#### `memberName` [String](https://learn.microsoft.com/dotnet/api/system.string)
The name of the member, e.g., `plan`.

#### `map` [Func](https://learn.microsoft.com/dotnet/api/system.func-2)&lt;[JsonElement](https://learn.microsoft.com/dotnet/api/system.text.json.jsonelement), T&gt;
The function: it gets the value of the member, which stays valid after the call, and returns the item, or `null` if the value is not one. The value comes from another service, so it can be of any kind; an exception that the function throws is not caught.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
`map` is `null`.

#### [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)
`memberName` is `null`, empty or white space, starts or ends with white space, matches (in any case) a standard member of problem details (e.g., `title`, `errors`) or was added already, or the item is [Metadata](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Metadata/Metadata.md).

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the registry are read-only.

### Remarks
The function runs while a response is mapped, maybe on several threads at once, as the options are shared: keep it free of side effects.

### Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.ExtensionsFromBody.Add("region", value => value.ValueKind == JsonValueKind.String
    ? new Region(value.GetString()!)
    : null);
```


## Add&lt;T&gt;(String)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/Options/BodyExtensionRegistry.cs#L114" target="_blank">BodyExtensionRegistry.cs</a>

Adds an item that is deserialized from a member, with [JsonSerializerOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_JsonSerializerOptions.md).

```csharp
public void Add<T>(string memberName)
    where T : class, IErrorExtension<T>;
```

### Type Parameters
#### `T`
The type of the item, an [IErrorExtension&lt;T&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtensionT/IErrorExtensionT.md).

### Parameters
#### `memberName` [String](https://learn.microsoft.com/dotnet/api/system.string)
The name of the member, e.g., `plan`.

### Exceptions
#### [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)
`memberName` is `null`, empty or white space, starts or ends with white space, matches (in any case) a standard member of problem details (e.g., `title`, `errors`) or was added already, or the item is [Metadata](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Metadata/Metadata.md).

#### [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)
The options of the registry are read-only.

### Remarks
A trimmed or Native AOT application needs the metadata of `T` in the options, as for any type that it reads: without it, mapping a response that has the member throws a [NotSupportedException](https://learn.microsoft.com/dotnet/api/system.notsupportedexception).

### Examples
```csharp
var options = new MapleResultHttpClientOptions();
options.ExtensionsFromBody.Add<BillingPlan>("plan");
```


## See Also
* [BodyExtensionRegistry](BodyExtensionRegistry.md)
* [Members as extension items](../../../guides/mapping-responses.md#members-as-extension-items)
