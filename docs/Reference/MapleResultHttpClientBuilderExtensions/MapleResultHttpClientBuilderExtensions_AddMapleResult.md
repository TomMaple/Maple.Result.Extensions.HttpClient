# MapleResultHttpClientBuilderExtensions.AddMapleResult Methods
## Definition
Namespace: [Microsoft.Extensions.DependencyInjection](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>

Maps the responses of a client of [IHttpClientFactory](https://learn.microsoft.com/dotnet/api/system.net.http.ihttpclientfactory) with the [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md) of the registration.

## Overloads
| Name | Description |
| ---- | ----------- |
| [AddMapleResult(IHttpClientBuilder, Action&lt;MapleResultHttpClientOptions&gt;)](#addmapleresultihttpclientbuilder-actionmapleresulthttpclientoptions) | Maps the responses of the client with new options that the `configure` function sets. |
| [AddMapleResult(IHttpClientBuilder, Func&lt;IServiceProvider, MapleResultHttpClientOptions&gt;)](#addmapleresultihttpclientbuilder-funciserviceprovider-mapleresulthttpclientoptions) | Maps the responses of the client with the options that the `createOptions` function returns, e.g., options built from other services. |
| [AddMapleResult(IHttpClientBuilder)](#addmapleresultihttpclientbuilder) | Maps the responses of the client with [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). |

## Remarks
Each overload adds a message handler that stores the options on each request under [RequestOptionsKey](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), unless the request has options there already, and notes when the response arrives, from which a delay of its `Retry-After` header counts. The options are created once (for each service provider), when the first client is created, and are made read-only. Call one overload once for a client: with more, the options of the first one are used, as its handler runs first.


## AddMapleResult(IHttpClientBuilder, Action&lt;MapleResultHttpClientOptions&gt;)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/MapleResultHttpClientBuilderExtensions.cs#L91" target="_blank">MapleResultHttpClientBuilderExtensions.cs</a>

Maps the responses of the client with new options that the `configure` function sets.

```csharp
public static IHttpClientBuilder AddMapleResult(this IHttpClientBuilder builder, Action<MapleResultHttpClientOptions> configure);
```

### Parameters
#### `builder` [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder)
The builder of the client.

#### `configure` [Action](https://learn.microsoft.com/dotnet/api/system.action-1)&lt;[MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)&gt;
The function that sets the options; it runs once (for each service provider), when the first client is created.

### Returns
#### [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder)
The `builder`, to chain further calls.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `builder` or the `configure` function is `null`.

### Remarks
The function runs when a client is created, not here: an exception that it throws is thrown then, and so is an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception) if the options cannot be made read-only (see [MakeReadOnly()](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

### Examples
```csharp
services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase);
```


## AddMapleResult(IHttpClientBuilder, Func&lt;IServiceProvider, MapleResultHttpClientOptions&gt;)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/MapleResultHttpClientBuilderExtensions.cs#L115" target="_blank">MapleResultHttpClientBuilderExtensions.cs</a>

Maps the responses of the client with the options that the `createOptions` function returns, e.g., options built from other services.

```csharp
public static IHttpClientBuilder AddMapleResult(this IHttpClientBuilder builder, Func<IServiceProvider, MapleResultHttpClientOptions> createOptions);
```

### Parameters
#### `builder` [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder)
The builder of the client.

#### `createOptions` [Func](https://learn.microsoft.com/dotnet/api/system.func-2)&lt;[IServiceProvider](https://learn.microsoft.com/dotnet/api/system.iserviceprovider), [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)&gt;
The function that returns the options, from the service provider; it runs once (for each service provider), when the first client is created. The options become read-only, so an instance can also be shared with other clients.

### Returns
#### [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder)
The `builder`, to chain further calls.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `builder` or the `createOptions` function is `null`.

### Remarks
When a client is created, an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception) is thrown if the function returns `null`, or if the options cannot be made read-only (see [MakeReadOnly()](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

### Examples
```csharp
services.AddHttpClient<OrdersClient>()
    .AddMapleResult(serviceProvider => serviceProvider.GetRequiredService<MapleResultHttpClientOptions>());
```


## AddMapleResult(IHttpClientBuilder)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/MapleResultHttpClientBuilderExtensions.cs#L65" target="_blank">MapleResultHttpClientBuilderExtensions.cs</a>

Maps the responses of the client with [Default](../MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md).

```csharp
public static IHttpClientBuilder AddMapleResult(this IHttpClientBuilder builder);
```

### Parameters
#### `builder` [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder)
The builder of the client.

### Returns
#### [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder)
The `builder`, to chain further calls.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `builder` is `null`.

### Remarks
Without this method, a response of the client is mapped with the same options; the method states the choice where the client is registered. Its handler still notes when the response arrives, with the `TimeProvider` of the service provider.

### Examples
```csharp
services.AddHttpClient("orders").AddMapleResult();
```


## See Also
* [MapleResultHttpClientBuilderExtensions](MapleResultHttpClientBuilderExtensions.md)
* [MapleResultHttpClientOptions](../MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
* [For a client: AddMapleResult](../../guides/options-and-dependency-injection.md#for-a-client-addmapleresult)
