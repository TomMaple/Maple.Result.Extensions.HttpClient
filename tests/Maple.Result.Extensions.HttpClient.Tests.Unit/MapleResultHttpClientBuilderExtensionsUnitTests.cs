// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Handlers;
using Maple.Results.Extensions.HttpClient.Options;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;
using Maple.Results.Extensions.Resilience.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit;

/// <summary>
/// A client of IHttpClientFactory with AddMapleResult, with a fake primary handler: its options travel with every request.
/// </summary>
public sealed class MapleResultHttpClientBuilderExtensionsUnitTests
{
    #region consts

    private const string ClientName = "orders";
    private const string OtherClientName = "invoices";
    private const string RequestUri = "https://api.example.com/orders/42";
    private static readonly DateTimeOffset RetryAt = new(2026, 10, 21, 7, 28, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset ReceivedAt = new(2026, 10, 21, 7, 26, 0, TimeSpan.Zero);

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region AddMapleResult()

    [Fact]
    public void AddMapleResult_NullBuilder_ThrowsArgumentNullException()
    {
        // Arrange
        IHttpClientBuilder builder = null!;

        // Act
        var exception = Record.Exception(() => builder.AddMapleResult());

        // Assert
        var argumentNullException = exception.ShouldBeOfType<ArgumentNullException>();
        argumentNullException.ParamName.ShouldBe("builder");
    }

    [Fact]
    public void AddMapleResult_Builder_ReturnsTheBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var builder = services.AddHttpClient(ClientName);

        // Act
        var result = builder.AddMapleResult();

        // Assert
        result.ShouldBeSameAs(builder);
    }

    [Fact]
    public async Task AddMapleResult_Request_HasTheDefaultOptions()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProvider(builder => builder.AddMapleResult());
        var httpClient = CreateClient(serviceProvider);

        // Act
        using var response = await httpClient.GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.ShouldBeSameAs(MapleResultHttpClientOptions.Default);
    }

    #endregion

    #region AddMapleResult(Action<MapleResultHttpClientOptions>)

    [Fact]
    public void AddMapleResult_ConfigureWithNullBuilder_ThrowsArgumentNullException()
    {
        // Arrange
        IHttpClientBuilder builder = null!;

        // Act
        var exception = Record.Exception(() => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase));

        // Assert
        var argumentNullException = exception.ShouldBeOfType<ArgumentNullException>();
        argumentNullException.ParamName.ShouldBe("builder");
    }

    [Fact]
    public void AddMapleResult_NullConfigure_ThrowsArgumentNullException()
    {
        // Arrange
        var services = new ServiceCollection();
        var builder = services.AddHttpClient(ClientName);
        Action<MapleResultHttpClientOptions> configure = null!;

        // Act
        var exception = Record.Exception(() => builder.AddMapleResult(configure));

        // Assert
        var argumentNullException = exception.ShouldBeOfType<ArgumentNullException>();
        argumentNullException.ParamName.ShouldBe("configure");
    }

    [Fact]
    public void AddMapleResult_Configure_ReturnsTheBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var builder = services.AddHttpClient(ClientName);

        // Act
        var result = builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase);

        // Assert
        result.ShouldBeSameAs(builder);
    }

    [Fact]
    public async Task AddMapleResult_Configure_OptionsReachToResultAsync()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProvider(builder => builder.AddMapleResult(options => options.MapStatus = MapNotFoundToFailure));
        var httpClient = CreateClient(serviceProvider);
        using var response = await httpClient.GetAsync(RequestUri, CancellationToken);

        // Act
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
    }

    [Fact]
    public async Task AddMapleResult_Configure_OptionsAreReadOnly()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProvider(builder => builder.AddMapleResult(options => options.MapStatus = MapNotFoundToFailure));
        var httpClient = CreateClient(serviceProvider);
        using var response = await httpClient.GetAsync(RequestUri, CancellationToken);
        var options = GetRequestOptions(response);

        // Act
        var exception = Record.Exception(() => options.MapStatus = null);

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task AddMapleResult_Configure_IsNotCalledBeforeAClientIsCreated()
    {
        // Arrange
        var callCount = 0;

        // Act
        await using var serviceProvider = CreateServiceProvider(builder => builder.AddMapleResult(_ => callCount++));

        // Assert
        callCount.ShouldBe(0);
    }

    [Fact]
    public async Task AddMapleResult_ConfigureAndManyClientsAndRequests_IsCalledOnceAndGivesOneInstance()
    {
        // Arrange
        var callCount = 0;
        await using var serviceProvider = CreateServiceProvider(builder => builder.AddMapleResult(_ => callCount++));
        var firstClient = CreateClient(serviceProvider);
        var secondClient = CreateClient(serviceProvider);

        // Act
        using var firstResponse = await firstClient.GetAsync(RequestUri, CancellationToken);
        using var secondResponse = await firstClient.GetAsync(RequestUri, CancellationToken);
        using var thirdResponse = await secondClient.GetAsync(RequestUri, CancellationToken);

        // Assert
        callCount.ShouldBe(1);

        var options = GetRequestOptions(firstResponse);
        GetRequestOptions(secondResponse).ShouldBeSameAs(options);
        GetRequestOptions(thirdResponse).ShouldBeSameAs(options);
    }

    // The example of the issue (#30): a typed client, and a lambda that is an Action<MapleResultHttpClientOptions>.
    [Fact]
    public async Task AddMapleResult_TypedClient_OptionsReachToResultAsync()
    {
        // Arrange
        var services = new ServiceCollection();
        services
            .AddHttpClient<OrdersClient>(httpClient => httpClient.BaseAddress = new Uri("https://orders.example.com"))
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(CreateValidationProblemResponse))
            .AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase);

        await using var serviceProvider = services.BuildServiceProvider();
        var ordersClient = serviceProvider.GetRequiredService<OrdersClient>();

        // Act
        var result = await ordersClient.GetOrderAsync(CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.GetErrorDetails().ShouldBe([new ErrorDetail("/items/0/name", "Required.")]);
    }

    #endregion

    #region AddMapleResult(Func<IServiceProvider, MapleResultHttpClientOptions>)

    [Fact]
    public void AddMapleResult_CreateOptionsWithNullBuilder_ThrowsArgumentNullException()
    {
        // Arrange
        IHttpClientBuilder builder = null!;

        // Act
        var exception = Record.Exception(() => builder.AddMapleResult(_ => new MapleResultHttpClientOptions()));

        // Assert
        var argumentNullException = exception.ShouldBeOfType<ArgumentNullException>();
        argumentNullException.ParamName.ShouldBe("builder");
    }

    [Fact]
    public void AddMapleResult_NullCreateOptions_ThrowsArgumentNullException()
    {
        // Arrange
        var services = new ServiceCollection();
        var builder = services.AddHttpClient(ClientName);
        Func<IServiceProvider, MapleResultHttpClientOptions> createOptions = null!;

        // Act
        var exception = Record.Exception(() => builder.AddMapleResult(createOptions));

        // Assert
        var argumentNullException = exception.ShouldBeOfType<ArgumentNullException>();
        argumentNullException.ParamName.ShouldBe("createOptions");
    }

    [Fact]
    public void AddMapleResult_CreateOptions_ReturnsTheBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var builder = services.AddHttpClient(ClientName);

        // Act
        var result = builder.AddMapleResult(_ => new MapleResultHttpClientOptions());

        // Assert
        result.ShouldBeSameAs(builder);
    }

    [Fact]
    public async Task AddMapleResult_CreateOptions_RequestHasTheInstanceReadOnly()
    {
        // Arrange
        var expected = new MapleResultHttpClientOptions();
        await using var serviceProvider = CreateServiceProvider(builder => builder.AddMapleResult(_ => expected));
        var httpClient = CreateClient(serviceProvider);

        // Act
        using var response = await httpClient.GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.ShouldBeSameAs(expected);

        var exception = Record.Exception(() => expected.MapStatus = null);
        exception.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task AddMapleResult_CreateOptions_GetsTheServiceProvider()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton(JsonNamingPolicy.SnakeCaseLower);
        services
            .AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(CreateNotFoundResponse))
            .AddMapleResult(serviceProvider => new MapleResultHttpClientOptions
            {
                ErrorKeyNamingPolicy = serviceProvider.GetRequiredService<JsonNamingPolicy>()
            });

        await using var serviceProvider = services.BuildServiceProvider();
        var httpClient = CreateClient(serviceProvider);

        // Act
        using var response = await httpClient.GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.ErrorKeyNamingPolicy.ShouldBeSameAs(JsonNamingPolicy.SnakeCaseLower);
    }

    [Fact]
    public async Task AddMapleResult_CreateOptionsReturnsNull_ThrowsInvalidOperationExceptionWhenTheClientIsCreated()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProvider(builder => builder.AddMapleResult(_ => null!));

        // Act
        var exception = Record.Exception(() => CreateClient(serviceProvider));

        // Assert
        var invalidOperationException = exception.ShouldBeOfType<InvalidOperationException>();
        invalidOperationException.Message.ShouldContain("createOptions");
    }

    [Fact]
    public async Task AddMapleResult_CreateOptionsAndTwoServiceProviders_IsCalledOncePerServiceProvider()
    {
        // Arrange
        var createdOptions = new List<MapleResultHttpClientOptions>();
        var services = new ServiceCollection();
        services
            .AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(CreateNotFoundResponse))
            .AddMapleResult(_ => CreateAndRecordOptions(createdOptions));

        await using var firstServiceProvider = services.BuildServiceProvider();
        await using var secondServiceProvider = services.BuildServiceProvider();

        // Act
        using var firstResponse = await CreateClient(firstServiceProvider).GetAsync(RequestUri, CancellationToken);
        using var secondResponse = await CreateClient(firstServiceProvider).GetAsync(RequestUri, CancellationToken);
        using var thirdResponse = await CreateClient(secondServiceProvider).GetAsync(RequestUri, CancellationToken);

        // Assert
        createdOptions.Count.ShouldBe(2);
        GetRequestOptions(firstResponse).ShouldBeSameAs(createdOptions[0]);
        GetRequestOptions(secondResponse).ShouldBeSameAs(createdOptions[0]);
        GetRequestOptions(thirdResponse).ShouldBeSameAs(createdOptions[1]);
    }

    #endregion

    #region the options of a request

    [Fact]
    public async Task AddMapleResult_RequestWithOptions_KeepsTheOptionsOfTheRequest()
    {
        // Arrange
        await using var serviceProvider =
            CreateServiceProvider(builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase));

        var httpClient = CreateClient(serviceProvider);
        var requestOptions = new MapleResultHttpClientOptions { MapStatus = MapNotFoundToFailure };
        using var request = new HttpRequestMessage(HttpMethod.Get, RequestUri);
        request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, requestOptions);

        // Act
        using var response = await httpClient.SendAsync(request, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.ShouldBeSameAs(requestOptions);

        var result = await response.ToResultAsync(cancellationToken: CancellationToken);
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
    }

    [Fact]
    public async Task AddMapleResult_TwoNamedClients_KeepTheirOwnOptions()
    {
        // Arrange
        var services = new ServiceCollection();
        services
            .AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(CreateNotFoundResponse))
            .AddMapleResult(options => options.MapStatus = MapNotFoundToFailure);

        services
            .AddHttpClient(OtherClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(CreateNotFoundResponse))
            .AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase);

        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);
        using var otherResponse = await CreateClient(serviceProvider, OtherClientName).GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.MapStatus.ShouldBe(MapNotFoundToFailure);
        options.ErrorKeyNamingPolicy.ShouldBeNull();

        var otherOptions = GetRequestOptions(otherResponse);
        otherOptions.MapStatus.ShouldBeNull();
        otherOptions.ErrorKeyNamingPolicy.ShouldBeSameAs(JsonNamingPolicy.CamelCase);
    }

    [Fact]
    public async Task AddMapleResult_Send_SetsTheOptions()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProvider(builder => builder.AddMapleResult(options => options.MapStatus = MapNotFoundToFailure));
        var httpClient = CreateClient(serviceProvider);
        using var request = new HttpRequestMessage(HttpMethod.Get, RequestUri);

        // Act
        using var response = httpClient.Send(request, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.MapStatus.ShouldBe(MapNotFoundToFailure);
    }

    #endregion

    #region two registrations (the last one wins)

    // ConfigureHttpClientDefaults runs before the configuration of a client, so the registration of the client comes last.
    [Fact]
    public async Task AddMapleResult_DefaultsAndClient_RequestHasTheOptionsOfTheClient()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase),
            builder => builder.AddMapleResult(options => options.MapStatus = MapNotFoundToFailure));

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.MapStatus.ShouldBe(MapNotFoundToFailure);

        var result = await response.ToResultAsync(cancellationToken: CancellationToken);
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Failure);
    }

    // The function of the client changes a copy of the options of the defaults, so it sets only what differs.
    [Fact]
    public async Task AddMapleResult_DefaultsAndClientWithConfigure_StartsFromTheOptionsOfTheDefaults()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase),
            builder => builder.AddMapleResult(options => options.MapStatus = MapNotFoundToFailure));

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.ErrorKeyNamingPolicy.ShouldBeSameAs(JsonNamingPolicy.CamelCase);
        options.MapStatus.ShouldBe(MapNotFoundToFailure);
    }

    [Fact]
    public async Task AddMapleResult_DefaultsAndClientWithConfigure_AddsToTheCollectionsOfTheDefaults()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(options =>
            {
                options.MetadataFromBody.Add("orderId");
                options.MetadataFromHeaders.Add("correlationId", "X-Correlation-ID");
            }),
            builder => builder.AddMapleResult(options =>
            {
                options.MetadataFromBody.Add("customerId");
                options.MetadataFromHeaders.Add("requestId", "X-Request-ID");
            }));

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.MetadataFromBody.Accepts("orderId").ShouldBeTrue();
        options.MetadataFromBody.Accepts("customerId").ShouldBeTrue();
        options.MetadataFromHeaders.Select(entry => entry.Key).ShouldBe(["correlationId", "requestId"]);
    }

    // The client changes its own copy, so the defaults and the other clients keep their entries.
    [Fact]
    public async Task AddMapleResult_ClientThatRemovesEntriesOfTheDefaults_LeavesThemToTheOtherClients()
    {
        // Arrange
        var services = new ServiceCollection();
        services.ConfigureHttpClientDefaults(builder => builder
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(CreateNotFoundResponse))
            .AddMapleResult(AddEntriesToEveryCollection));

        services
            .AddHttpClient(ClientName)
            .AddMapleResult(options =>
            {
                options.ExtensionsFromBody.Remove("quota");
                options.MetadataFromBody.Remove("orderId");
                options.MetadataFromHeaders.Remove("requestId");
                options.RateLimitResets.Remove("x-ratelimit-reset");
                options.RateLimitResetStatusCodes.Remove(HttpStatusCode.BadGateway);
            });

        services.AddHttpClient(OtherClientName);
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);
        using var otherResponse = await CreateClient(serviceProvider, OtherClientName).GetAsync(RequestUri, CancellationToken);

        // Assert
        AssertHasTheEntries(GetRequestOptions(response), false);
        AssertHasTheEntries(GetRequestOptions(otherResponse), true);
    }

    [Fact]
    public async Task AddMapleResult_ClientThatClearsTheCollectionsOfTheDefaults_LeavesThemToTheOtherClients()
    {
        // Arrange
        var services = new ServiceCollection();
        services.ConfigureHttpClientDefaults(builder => builder
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(CreateNotFoundResponse))
            .AddMapleResult(AddEntriesToEveryCollection));

        services
            .AddHttpClient(ClientName)
            .AddMapleResult(options =>
            {
                options.ExtensionsFromBody.Clear();
                options.MetadataFromBody.Clear();
                options.MetadataFromHeaders.Clear();
                options.RateLimitResets.Clear();
                options.RateLimitResetStatusCodes.Clear();
            });

        services.AddHttpClient(OtherClientName);
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);
        using var otherResponse = await CreateClient(serviceProvider, OtherClientName).GetAsync(RequestUri, CancellationToken);

        // Assert
        AssertHasTheEntries(GetRequestOptions(response), false);
        AssertHasTheEntries(GetRequestOptions(otherResponse), true);
    }

    // The options of the client start from a copy of those of the defaults, which start with this code when they are new.
    [Fact]
    public async Task AddMapleResult_DefaultsWithoutABuiltInStatusCode_ClientDoesNotHaveItEither()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(options => options.RateLimitResetStatusCodes.Remove(HttpStatusCode.BadGateway)),
            builder => builder.AddMapleResult(options => options.MapStatus = MapNotFoundToFailure));

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.RateLimitResetStatusCodes.Contains(HttpStatusCode.BadGateway).ShouldBeFalse();
        options.RateLimitResetStatusCodes.Count.ShouldBe(5);
    }

    // The function sees the MapStatus of the defaults, so it can fall back to it.
    [Fact]
    public async Task AddMapleResult_DefaultsAndClientWithConfigure_CanCallTheMapStatusOfTheDefaults()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(options => options.MapStatus = statusCode => statusCode == HttpStatusCode.Conflict
                ? ErrorCategory.Validation
                : null),
            builder => builder.AddMapleResult(options =>
            {
                var mapStatusOfTheDefaults = options.MapStatus;
                options.MapStatus = statusCode => MapNotFoundToFailure(statusCode) ?? mapStatusOfTheDefaults?.Invoke(statusCode);
            }));

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.GetCategory(HttpStatusCode.NotFound).ShouldBe(ErrorCategory.Failure);
        options.GetCategory(HttpStatusCode.Conflict).ShouldBe(ErrorCategory.Validation);
    }

    [Fact]
    public async Task AddMapleResult_DefaultsAndClientWithConfigure_LeavesTheOptionsOfTheDefaultsUnchanged()
    {
        // Arrange
        var services = new ServiceCollection();
        services.ConfigureHttpClientDefaults(builder => builder
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(CreateNotFoundResponse))
            .AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase));

        services
            .AddHttpClient(ClientName)
            .AddMapleResult(options => options.MapStatus = MapNotFoundToFailure);

        services.AddHttpClient(OtherClientName);
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);
        using var otherResponse = await CreateClient(serviceProvider, OtherClientName).GetAsync(RequestUri, CancellationToken);

        // Assert
        var otherOptions = GetRequestOptions(otherResponse);
        otherOptions.ErrorKeyNamingPolicy.ShouldBeSameAs(JsonNamingPolicy.CamelCase);
        otherOptions.MapStatus.ShouldBeNull();
        GetRequestOptions(response).ShouldNotBeSameAs(otherOptions);
    }

    [Fact]
    public async Task AddMapleResult_DefaultsAndClientWithConfigureAndManyRequests_CallsEachFunctionOnce()
    {
        // Arrange
        var defaultsCalls = 0;
        var clientCalls = 0;
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(_ => { Interlocked.Increment(ref defaultsCalls); }),
            builder => builder.AddMapleResult(_ => { Interlocked.Increment(ref clientCalls); }));

        // Act
        var options = new List<MapleResultHttpClientOptions>();
        for (var i = 0; i < 3; i++)
        {
            using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);
            options.Add(GetRequestOptions(response));
        }

        // Assert
        defaultsCalls.ShouldBe(1);
        clientCalls.ShouldBe(1);
        options.Distinct().Count().ShouldBe(1);
    }

    // A function that returns the options gives all of them, as AddMapleResult() does with the default options.
    [Fact]
    public async Task AddMapleResult_DefaultsAndClientWithCreateOptions_RequestHasTheOptionsOfTheFunction()
    {
        // Arrange
        var clientOptions = new MapleResultHttpClientOptions { MapStatus = MapNotFoundToFailure };
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase),
            builder => builder.AddMapleResult(_ => clientOptions));

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.ShouldBeSameAs(clientOptions);
        options.ErrorKeyNamingPolicy.ShouldBeNull();
    }

    [Fact]
    public async Task AddMapleResult_DefaultsAndClientWithoutOptions_RequestHasTheDefaultOptions()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(options => options.MapStatus = MapNotFoundToFailure),
            builder => builder.AddMapleResult());

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.ShouldBeSameAs(MapleResultHttpClientOptions.Default);
    }

    [Fact]
    public async Task AddMapleResult_DefaultsOnly_RequestHasTheOptionsOfTheDefaults()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(options => options.MapStatus = MapNotFoundToFailure),
            _ => { });

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.MapStatus.ShouldBe(MapNotFoundToFailure);
    }

    [Fact]
    public async Task AddMapleResult_TwoCallsWithConfigureForOneClient_TheSecondStartsFromTheFirst()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProvider(builder => builder
            .AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase)
            .AddMapleResult(options => options.MapStatus = MapNotFoundToFailure));

        // Act
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.MapStatus.ShouldBe(MapNotFoundToFailure);
        options.ErrorKeyNamingPolicy.ShouldBeSameAs(JsonNamingPolicy.CamelCase);
    }

    [Fact]
    public async Task AddMapleResult_DefaultsAndClient_ClientHasOneHandler()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase),
            builder => builder.AddMapleResult(options => options.MapStatus = MapNotFoundToFailure));

        // Act
        var handlerTypes = GetHandlerTypes(serviceProvider);

        // Assert
        handlerTypes.Count(type => type == typeof(MapleResultHttpHandler)).ShouldBe(1);
    }

    // The handler is where the last call put it, among the handlers of the client.
    [Fact]
    public async Task AddMapleResult_DefaultsAndClientWithAnotherHandler_HandlerIsWhereTheClientAddedIt()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase),
            builder => builder
                .AddHttpMessageHandler(() => new PassThroughHandler())
                .AddMapleResult(options => options.MapStatus = MapNotFoundToFailure));

        // Act
        var handlerTypes = GetHandlerTypes(serviceProvider);

        // Assert
        handlerTypes
            .Where(type => type == typeof(MapleResultHttpHandler)
                || type == typeof(PassThroughHandler))
            .ShouldBe([typeof(PassThroughHandler), typeof(MapleResultHttpHandler)]);
    }

    [Fact]
    public async Task AddMapleResult_DefaultsAndClientAndRequestWithOptions_KeepsTheOptionsOfTheRequest()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase),
            builder => builder.AddMapleResult(options => options.MapStatus = MapNotFoundToFailure));

        var requestOptions = new MapleResultHttpClientOptions();
        using var request = new HttpRequestMessage(HttpMethod.Get, RequestUri);
        request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, requestOptions);

        // Act
        using var response = await CreateClient(serviceProvider).SendAsync(request, CancellationToken);

        // Assert
        var options = GetRequestOptions(response);
        options.ShouldBeSameAs(requestOptions);
    }

    [Fact]
    public async Task AddMapleResult_DefaultsAndClientAndOptionsOfToResultAsync_MapsWithTheOptionsOfToResultAsync()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProviderWithDefaults(
            builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase),
            builder => builder.AddMapleResult(options => options.MapStatus = MapNotFoundToFailure));

        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);
        var options = new MapleResultHttpClientOptions { MapStatus = _ => ErrorCategory.Conflict };

        // Act
        var result = await response.ToResultAsync(options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Category.ShouldBe(ErrorCategory.Conflict);
    }

    #endregion

    #region the time of receipt (Retry-After)

    // The handler notes the time when the response arrives; a delay of Retry-After counts from it, not from the call of ToResultAsync.
    [Fact]
    public async Task AddMapleResult_ConfigureAndATimeProviderInTheServices_NotesTheTimeOfReceiptWithIt()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        await using var serviceProvider =
            CreateRetryServiceProvider(timeProvider, builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = null));

        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);
        timeProvider.Advance(TimeSpan.FromMinutes(1));

        // Act
        var retryAt = await ReadRetryAtAsync(response);

        // Assert
        retryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public async Task AddMapleResult_DefaultOptionsAndATimeProviderInTheServices_NotesTheTimeOfReceiptWithIt()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        await using var serviceProvider = CreateRetryServiceProvider(timeProvider, builder => builder.AddMapleResult());
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);
        timeProvider.Advance(TimeSpan.FromMinutes(1));

        // Act
        var retryAt = await ReadRetryAtAsync(response);

        // Assert
        retryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public async Task AddMapleResult_CreateOptionsWithoutATimeProviderAndATimeProviderInTheServices_NotesTheTimeOfReceiptWithIt()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        await using var serviceProvider = CreateRetryServiceProvider(timeProvider, builder => builder.AddMapleResult(_ => new MapleResultHttpClientOptions()));
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);
        timeProvider.Advance(TimeSpan.FromMinutes(1));

        // Act
        var retryAt = await ReadRetryAtAsync(response);

        // Assert
        retryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public async Task AddMapleResult_TimeProviderInTheOptionsAndInTheServices_NotesTheTimeOfReceiptWithTheOneOfTheOptions()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        var servicesTimeProvider = new FakeTimeProvider(ReceivedAt.AddHours(1));
        await using var serviceProvider =
            CreateRetryServiceProvider(servicesTimeProvider, builder => builder.AddMapleResult(options => options.TimeProvider = timeProvider));

        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);

        // Act
        var retryAt = await ReadRetryAtAsync(response);

        // Assert
        retryAt.ShouldBe(RetryAt);
        servicesTimeProvider.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task AddMapleResult_RequestWithOptionsWithATimeProvider_NotesTheTimeOfReceiptWithTheOneOfTheRequest()
    {
        // Arrange
        var servicesTimeProvider = new FakeTimeProvider(ReceivedAt.AddHours(1));
        await using var serviceProvider = CreateRetryServiceProvider(servicesTimeProvider, builder => builder.AddMapleResult());
        using var request = new HttpRequestMessage(HttpMethod.Get, RequestUri);
        request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey,
            new MapleResultHttpClientOptions { TimeProvider = new FakeTimeProvider(ReceivedAt) });

        using var response = await CreateClient(serviceProvider).SendAsync(request, CancellationToken);

        // Act
        var retryAt = await ReadRetryAtAsync(response);

        // Assert
        retryAt.ShouldBe(RetryAt);
        servicesTimeProvider.ReadCount.ShouldBe(0);
    }

    // A null value counts as no options (HttpRequestOptions.TryGetValue), so the request gets the options of the client.
    [Fact]
    public async Task AddMapleResult_RequestWithNullOptions_NotesTheTimeOfReceiptWithTheTimeProviderOfTheServices()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        await using var serviceProvider =
            CreateRetryServiceProvider(timeProvider, builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = null));

        using var request = new HttpRequestMessage(HttpMethod.Get, RequestUri);
        request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, null!);
        using var response = await CreateClient(serviceProvider).SendAsync(request, CancellationToken);
        timeProvider.Advance(TimeSpan.FromMinutes(1));

        // Act
        var retryAt = await ReadRetryAtAsync(response);

        // Assert
        retryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public async Task AddMapleResult_NoTimeProvider_NotesTheTimeOfReceiptWithTheSystemClock()
    {
        // Arrange
        await using var serviceProvider = CreateRetryServiceProvider(null, builder => builder.AddMapleResult());
        var before = DateTimeOffset.UtcNow;
        using var response = await CreateClient(serviceProvider).GetAsync(RequestUri, CancellationToken);
        var after = DateTimeOffset.UtcNow;

        // Act
        var retryAt = await ReadRetryAtAsync(response);

        // Assert
        retryAt.ShouldNotBeNull();
        retryAt.Value.ShouldBeGreaterThanOrEqualTo(before.AddSeconds(120));
        retryAt.Value.ShouldBeLessThanOrEqualTo(after.AddSeconds(121));
    }

    [Fact]
    public async Task AddMapleResult_Send_NotesTheTimeOfReceipt()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        await using var serviceProvider = CreateRetryServiceProvider(timeProvider, builder => builder.AddMapleResult());
        using var request = new HttpRequestMessage(HttpMethod.Get, RequestUri);
        using var response = CreateClient(serviceProvider).Send(request, CancellationToken);
        timeProvider.Advance(TimeSpan.FromMinutes(1));

        // Act
        var retryAt = await ReadRetryAtAsync(response);

        // Assert
        retryAt.ShouldBe(RetryAt);
    }

    #endregion

    #region helper methods

    private static void AddEntriesToEveryCollection(MapleResultHttpClientOptions options)
    {
        options.ExtensionsFromBody.Add<Quota>();
        options.MetadataFromBody.Add("orderId");
        options.MetadataFromHeaders.Add("requestId", "X-Request-ID");
        options.RateLimitResets.Add("x-ratelimit-reset", RateLimitResetFormat.UnixTime);
    }

    /// <summary>
    /// Asserts that the options have the entries of <see cref="AddEntriesToEveryCollection" /> and the built-in 502, or none of them.
    /// </summary>
    private static void AssertHasTheEntries(MapleResultHttpClientOptions options, bool expected)
    {
        (options.ExtensionsFromBody.FindReader("quota") is not null).ShouldBe(expected);
        options.MetadataFromBody.Accepts("orderId").ShouldBe(expected);
        options.MetadataFromHeaders.Any().ShouldBe(expected);
        options.RateLimitResets.Any().ShouldBe(expected);
        options.RateLimitResetStatusCodes.Contains(HttpStatusCode.BadGateway).ShouldBe(expected);
    }

    /// <summary>
    /// A client whose primary handler answers 503 with "Retry-After: 120", with the clock in the services when one is given.
    /// </summary>
    private static ServiceProvider CreateRetryServiceProvider(TimeProvider? timeProvider, Action<IHttpClientBuilder> addMapleResult)
    {
        var services = new ServiceCollection();
        if (timeProvider is not null)
            services.AddSingleton(timeProvider);

        var builder = services
            .AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(CreateRetryResponse));

        addMapleResult(builder);

        return services.BuildServiceProvider();
    }

    private static HttpResponseMessage CreateRetryResponse()
    {
        var response = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        response.Headers.TryAddWithoutValidation("Retry-After", "120");

        return response;
    }

    private static async Task<DateTimeOffset?> ReadRetryAtAsync(HttpResponseMessage response)
    {
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);
        result.Error.ShouldNotBeNull();

        return result.Error.ShouldHaveItem<RetryAfter>().RetryAt;
    }

    private static MapleResultHttpClientOptions CreateAndRecordOptions(List<MapleResultHttpClientOptions> createdOptions)
    {
        var options = new MapleResultHttpClientOptions();
        createdOptions.Add(options);

        return options;
    }

    private static System.Net.Http.HttpClient CreateClient(IServiceProvider serviceProvider, string name = ClientName)
    {
        var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
        return httpClientFactory.CreateClient(name);
    }

    private static HttpResponseMessage CreateNotFoundResponse()
    {
        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private static ServiceProvider CreateServiceProvider(Action<IHttpClientBuilder> addMapleResult)
    {
        var services = new ServiceCollection();
        var builder = services
            .AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(CreateNotFoundResponse));

        addMapleResult(builder);

        return services.BuildServiceProvider();
    }

    /// <summary>
    /// The services with AddMapleResult in ConfigureHttpClientDefaults and a client whose primary handler answers 404.
    /// </summary>
    private static ServiceProvider CreateServiceProviderWithDefaults(Action<IHttpClientBuilder> addDefaults, Action<IHttpClientBuilder> addClient)
    {
        var services = new ServiceCollection();
        services.ConfigureHttpClientDefaults(addDefaults);

        var builder = services
            .AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StaticResponseHandler(CreateNotFoundResponse));

        addClient(builder);

        return services.BuildServiceProvider();
    }

    /// <summary>
    /// The types of the handlers of a client, from the outermost; the factory adds handlers of its own (e.g., for logging).
    /// </summary>
    private static List<Type> GetHandlerTypes(IServiceProvider serviceProvider, string name = ClientName)
    {
        var handlerFactory = serviceProvider.GetRequiredService<IHttpMessageHandlerFactory>();
        var handlerTypes = new List<Type>();
        var handler = handlerFactory.CreateHandler(name);
        while (handler is DelegatingHandler delegatingHandler)
        {
            handlerTypes.Add(delegatingHandler.GetType());
            handler = delegatingHandler.InnerHandler;
        }

        return handlerTypes;
    }

    private static HttpResponseMessage CreateValidationProblemResponse()
    {
        return ResponseFactory.CreateProblemDetails(HttpStatusCode.BadRequest, """{ "errors": { "Items[0].Name": [ "Required." ] } }""");
    }

    private static MapleResultHttpClientOptions GetRequestOptions(HttpResponseMessage response)
    {
        response.RequestMessage.ShouldNotBeNull();
        response.RequestMessage.Options.TryGetValue(MapleResultHttpClientOptions.RequestOptionsKey, out var options).ShouldBeTrue();
        options.ShouldNotBeNull();

        return options;
    }

    private static ErrorCategory? MapNotFoundToFailure(HttpStatusCode statusCode)
    {
        return statusCode == HttpStatusCode.NotFound
            ? ErrorCategory.Failure
            : null;
    }

    #endregion

    #region nested types

    private sealed class OrdersClient(System.Net.Http.HttpClient httpClient)
    {
        public async Task<Result> GetOrderAsync(CancellationToken cancellationToken)
        {
            using var response = await httpClient.GetAsync("/orders/42", cancellationToken);
            return await response.ToResultAsync(cancellationToken: cancellationToken);
        }
    }

    private sealed class PassThroughHandler : DelegatingHandler;

    #endregion
}
