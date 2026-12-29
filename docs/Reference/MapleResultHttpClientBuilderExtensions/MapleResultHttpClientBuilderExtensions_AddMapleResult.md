# MapleResultHttpClientBuilderExtensions.AddMapleResult Methods
## Definition
Namespace: [Microsoft.Extensions.DependencyInjection](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection)<br>
Assembly: Maple.Result.Extensions.HttpClient.dll<br>

Maps the responses of a client of [IHttpClientFactory](https://learn.microsoft.com/dotnet/api/system.net.http.ihttpclientfactory) with the [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md) of the registration.

## Overloads
| Name | Description |
| ---- | ----------- |
| [AddMapleResult(IHttpClientBuilder, Action&lt;MapleResultHttpClientOptions&gt;)](#addmapleresultihttpclientbuilder-actionmapleresulthttpclientoptions) | Maps the responses of the client with options that the `configure` function sets, starting from those of an earlier call for the client (e.g., in `ConfigureHttpClientDefaults`). |
| [AddMapleResult(IHttpClientBuilder, Func&lt;IServiceProvider, MapleResultHttpClientOptions&gt;)](#addmapleresultihttpclientbuilder-funciserviceprovider-mapleresulthttpclientoptions) | Maps the responses of the client with the options that the `createOptions` function returns, e.g., options built from other services. |
| [AddMapleResult(IHttpClientBuilder)](#addmapleresultihttpclientbuilder) | Maps the responses of the client with [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md). |

## Remarks
Each overload adds a message handler, in place of the one of an earlier call, that stores the options on each request under [RequestOptionsKey](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_RequestOptionsKey.md), unless the request has options there already, and notes when the response arrives, from which a delay of its retry hint (e.g., `Retry-After`) counts. The options are created once (for each service provider), when the first client is created, and are made read-only. With more than one call for a client, the last one wins, also over one in `ConfigureHttpClientDefaults`; a function that sets the options starts from those of the earlier call (see [Options and Dependency Injection](../../guides/options-and-dependency-injection.md#the-defaults-of-every-client)).


## AddMapleResult(IHttpClientBuilder, Action&lt;MapleResultHttpClientOptions&gt;)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/MapleResultHttpClientBuilderExtensions.cs#L110" target="_blank">MapleResultHttpClientBuilderExtensions.cs</a>

Maps the responses of the client with options that the `configure` function sets, starting from those of an earlier call for the client (e.g., in `ConfigureHttpClientDefaults`).

```csharp
public static IHttpClientBuilder AddMapleResult(this IHttpClientBuilder builder, Action<MapleResultHttpClientOptions> configure);
```

### Parameters
#### `builder` [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder)
The builder of the client.

#### `configure` [Action](https://learn.microsoft.com/dotnet/api/system.action-1)&lt;[MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)&gt;
The function that sets the options, on a copy of the options of an earlier call for the client or on new options; it runs once (for each service provider), when the first client is created.

### Returns
#### [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder)
The `builder`, to chain further calls.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `builder` or the `configure` function is `null`.

### Remarks
The function runs when a client is created, not here: an exception that it throws is thrown then, and so is an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception) if the options cannot be made read-only (see [MakeReadOnly()](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

The last call for a client wins, also over a call in `ConfigureHttpClientDefaults`: its handler replaces the one of an earlier call, where the last call adds it. The function starts from a copy of the options of the earlier call (or from new options), so it sets only what differs, changes the entries of the collections, and can call a function of the earlier options (e.g., [MapStatus](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MapStatus.md)). The options of the earlier call stay unchanged.

### Examples
```csharp
services.AddHttpClient<OrdersClient>(client => client.BaseAddress = new Uri("https://orders.example.com"))
    .AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase);
```


## AddMapleResult(IHttpClientBuilder, Func&lt;IServiceProvider, MapleResultHttpClientOptions&gt;)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/MapleResultHttpClientBuilderExtensions.cs#L152" target="_blank">MapleResultHttpClientBuilderExtensions.cs</a>

Maps the responses of the client with the options that the `createOptions` function returns, e.g., options built from other services.

```csharp
public static IHttpClientBuilder AddMapleResult(this IHttpClientBuilder builder, Func<IServiceProvider, MapleResultHttpClientOptions> createOptions);
```

### Parameters
#### `builder` [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder)
The builder of the client.

#### `createOptions` [Func](https://learn.microsoft.com/dotnet/api/system.func-2)&lt;[IServiceProvider](https://learn.microsoft.com/dotnet/api/system.iserviceprovider), [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)&gt;
The function that returns the options, from the service provider; it runs once (for each service provider), when the first client is created. The options become read-only, so an instance can also be shared with other clients.

### Returns
#### [IHttpClientBuilder](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.ihttpclientbuilder)
The `builder`, to chain further calls.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `builder` or the `createOptions` function is `null`.

### Remarks
When a client is created, an [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception) is thrown if the function returns `null`, or if the options cannot be made read-only (see [MakeReadOnly()](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_MakeReadOnly.md)).

The last call for a client wins, also over a call in `ConfigureHttpClientDefaults`: its handler replaces the one of an earlier call, where the last call adds it. These options replace those of an earlier call as a whole.

### Examples
```csharp
services.AddHttpClient<OrdersClient>()
    .AddMapleResult(serviceProvider => serviceProvider.GetRequiredService<MapleResultHttpClientOptions>());
```


## AddMapleResult(IHttpClientBuilder)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/src/Maple.Result.Extensions.HttpClient/MapleResultHttpClientBuilderExtensions.cs#L74" target="_blank">MapleResultHttpClientBuilderExtensions.cs</a>

Maps the responses of the client with [Default](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions_Default.md).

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

The last call for a client wins, also over a call in `ConfigureHttpClientDefaults`: its handler replaces the one of an earlier call, where the last call adds it. These options replace those of an earlier call as a whole. After `AddMapleResult` with options in `ConfigureHttpClientDefaults`, this method gives one client the default options again.

### Examples
```csharp
services.AddHttpClient("orders").AddMapleResult();
```


## See Also
* [MapleResultHttpClientBuilderExtensions](MapleResultHttpClientBuilderExtensions.md)
* [MapleResultHttpClientOptions](../Options/MapleResultHttpClientOptions/MapleResultHttpClientOptions.md)
* [For a client: AddMapleResult](../../guides/options-and-dependency-injection.md#for-a-client-addmapleresult)
