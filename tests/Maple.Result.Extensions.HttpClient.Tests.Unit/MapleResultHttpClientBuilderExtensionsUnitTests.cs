// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;
using Maple.Results.Extensions.Resilience.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
using System.Net;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit;

/// <summary>
/// A client of IHttpClientFactory with AddMapleResult, with a fake primary handler: its options travel with every request.
/// </summary>
public class MapleResultHttpClientBuilderExtensionsUnitTests
{
    private const string ClientName = "orders";
    private const string OtherClientName = "invoices";
    private const string RequestUri = "https://api.example.com/orders/42";
    private const string RetryAt = "2026-10-21T07:28:00+00:00";

    private static readonly DateTimeOffset ReceivedAt = new(2026, 10, 21, 7, 26, 0, TimeSpan.Zero);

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
        result.Error.ErrorDetails.ShouldBe([new ErrorDetail("/items/0/name", "Required.")]);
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
            .AddMapleResult(serviceProvider => new MapleResultHttpClientOptions { ErrorKeyNamingPolicy = serviceProvider.GetRequiredService<JsonNamingPolicy>() });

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
        await using var serviceProvider = CreateServiceProvider(builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase));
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

    #region the time of receipt (Retry-After)

    // The handler notes the time when the response arrives; a delay of Retry-After counts from it, not from the call of ToResultAsync.
    [Fact]
    public async Task AddMapleResult_ConfigureAndATimeProviderInTheServices_NotesTheTimeOfReceiptWithIt()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider(ReceivedAt);
        await using var serviceProvider = CreateRetryServiceProvider(timeProvider, builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = null));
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
        await using var serviceProvider = CreateRetryServiceProvider(servicesTimeProvider, builder => builder.AddMapleResult(options => options.TimeProvider = timeProvider));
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
        request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, new MapleResultHttpClientOptions { TimeProvider = new FakeTimeProvider(ReceivedAt) });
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
        await using var serviceProvider = CreateRetryServiceProvider(timeProvider, builder => builder.AddMapleResult(options => options.ErrorKeyNamingPolicy = null));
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
        var retryAtValue = DateTimeOffset.Parse(retryAt, CultureInfo.InvariantCulture);
        retryAtValue.ShouldBeGreaterThanOrEqualTo(before.AddSeconds(120));
        retryAtValue.ShouldBeLessThanOrEqualTo(after.AddSeconds(121));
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

    private static async Task<string> ReadRetryAtAsync(HttpResponseMessage response)
    {
        var result = await response.ToResultAsync(cancellationToken: CancellationToken);
        result.Error.ShouldNotBeNull();
        result.Error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var retryAt).ShouldBeTrue();
        retryAt.ShouldNotBeNull();

        return retryAt;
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

    #region test types

    private sealed class OrdersClient(System.Net.Http.HttpClient httpClient)
    {
        public async Task<Result> GetOrderAsync(CancellationToken cancellationToken)
        {
            using var response = await httpClient.GetAsync("/orders/42", cancellationToken);

            return await response.ToResultAsync(cancellationToken: cancellationToken);
        }
    }

    #endregion
}
