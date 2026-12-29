// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient;
using Maple.Results.Extensions.HttpClient.Handlers;
using Maple.Results.Extensions.HttpClient.Options;
using System;
using System.Linq;

// The namespace of the other extension methods of IHttpClientBuilder, so that no using directive is needed where clients are registered.
// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
///     Extension methods that give a client of <see cref="System.Net.Http.IHttpClientFactory" /> the <see cref="MapleResultHttpClientOptions" /> that its
///     responses are mapped with.
/// </summary>
/// <remarks>
///     <para>
///         A message handler of the client stores the options on each request under <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, so
///         a method of <see cref="HttpResponseMessageExtensions" /> needs no <c>options</c> argument for a response of the client. A
///         request that already has options under that key keeps them, so a caller can change the options of one request. An <c>options</c>
///         argument of the method wins over both.
///     </para>
///     <para>
///         The options of a registration are created once (for each service provider), when the first client is created, and are made
///         read-only. Call one <c>AddMapleResult</c> method once for a client: with more, the options of the first one are used, as its
///         handler runs first.
///     </para>
///     <para>
///         The handler also notes when the response arrives, from which a delay of its retry hint (e.g., <c>Retry-After</c>) counts (see
///         <see cref="MapleResultHttpClientOptions.TimeProvider" />). It reads the clock of the options, or else the
///         <see cref="TimeProvider" /> of the service provider, or else <see cref="TimeProvider.System" />.
///     </para>
/// </remarks>
/// <example>
///     <code>
/// services.AddHttpClient&lt;OrdersClient&gt;(client => client.BaseAddress = new Uri("https://orders.example.com"))
///     .AddMapleResult(options => options.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase);
///     </code>
/// </example>
public static class MapleResultHttpClientBuilderExtensions
{
    /// <summary>
    ///     The members that add the options of <i>Maple.Result</i> to a client.
    /// </summary>
    /// <param name="builder">The builder of the client.</param>
    extension(IHttpClientBuilder builder)
    {
        /// <summary>
        ///     Maps the responses of the client with <see cref="MapleResultHttpClientOptions.Default" />.
        /// </summary>
        /// <returns>The <paramref name="builder" />, to chain further calls.</returns>
        /// <remarks>
        ///     <para>
        ///         Without this method, a response of the client is mapped with the same options; the method states the choice where the
        ///         client is registered. Its handler also notes when the response arrives, with the <see cref="TimeProvider" /> of the
        ///         service provider, so a delay of the retry hint counts from then rather than from the call of the method that maps the
        ///         response.
        ///     </para>
        ///     <para>
        ///         The last call for a client wins, also over a call in <c>ConfigureHttpClientDefaults</c>: its handler replaces the one of
        ///         an earlier call, where the last call adds it. These options replace those of an earlier call as a whole.
        ///     </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the <paramref name="builder" /> is <see langword="null" />.</exception>
        public IHttpClientBuilder AddMapleResult()
        {
            ArgumentNullException.ThrowIfNull(builder);

            return ReplaceHandler(builder, (serviceProvider, _) =>
            {
                var timeProvider = GetTimeProvider(serviceProvider);
                return new MapleResultHttpHandler(MapleResultHttpClientOptions.Default, timeProvider);
            });
        }

        /// <summary>
        ///     Maps the responses of the client with options that the <paramref name="configure" /> function sets, starting from those of an
        ///     earlier call for the client (e.g., in <c>ConfigureHttpClientDefaults</c>).
        /// </summary>
        /// <param name="configure">
        ///     The function that sets the options, on a copy of the options of an earlier call for the client or on new options; it runs
        ///     once (for each service provider), when the first client is created.
        /// </param>
        /// <returns>The <paramref name="builder" />, to chain further calls.</returns>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="builder" /> or the <paramref name="configure" /> function is <see langword="null" />.
        /// </exception>
        /// <remarks>
        ///     <para>
        ///         The function runs when a client is created, not here: an exception that it throws is thrown then, and so is an
        ///         <see cref="InvalidOperationException" /> if the options cannot be made read-only (see
        ///         <see cref="MapleResultHttpClientOptions.MakeReadOnly" />).
        ///     </para>
        ///     <para>
        ///         The last call for a client wins, also over a call in <c>ConfigureHttpClientDefaults</c>: its handler replaces the one of
        ///         an earlier call, where the last call adds it. The function starts from a copy of the options of the earlier call (or from
        ///         new options), so it sets only what differs, changes the entries of the collections, and can call a function of the earlier options
        ///         (e.g., <see cref="MapleResultHttpClientOptions.MapStatus" />). The options of the earlier call stay unchanged.
        ///     </para>
        /// </remarks>
        public IHttpClientBuilder AddMapleResult(Action<MapleResultHttpClientOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(configure);

            // A singleton of this registration only, as for a function that returns the options.
            var serviceKey = new object();
            builder.Services.AddKeyedSingleton(serviceKey, (_, _) => new ConfiguredOptions(configure));

            return ReplaceHandler(builder, (serviceProvider, earlierHandler) =>
            {
                var configuredOptions = serviceProvider.GetRequiredKeyedService<ConfiguredOptions>(serviceKey);
                var options = configuredOptions.GetOrCreate(earlierHandler?.Options);
                var timeProvider = GetTimeProvider(serviceProvider);

                return new MapleResultHttpHandler(options, timeProvider);
            });
        }

        /// <summary>
        ///     Maps the responses of the client with the options that the <paramref name="createOptions" /> function returns, e.g., options
        ///     built from other services.
        /// </summary>
        /// <param name="createOptions">
        ///     The function that returns the options, from the service provider; it runs once (for each service provider), when the first
        ///     client is created. The options become read-only, so an instance can also be shared with other clients.
        /// </param>
        /// <returns>The <paramref name="builder" />, to chain further calls.</returns>
        /// <exception cref="ArgumentNullException">
        ///     If the <paramref name="builder" /> or the <paramref name="createOptions" /> function is <see langword="null" />.
        /// </exception>
        /// <remarks>
        ///     <para>
        ///         When a client is created, an <see cref="InvalidOperationException" /> is thrown if the function returns
        ///         <see langword="null" />, or if the options cannot be made read-only (see
        ///         <see cref="MapleResultHttpClientOptions.MakeReadOnly" />).
        ///     </para>
        ///     <para>
        ///         The last call for a client wins, also over a call in <c>ConfigureHttpClientDefaults</c>: its handler replaces the one of
        ///         an earlier call, where the last call adds it. These options replace those of an earlier call as a whole.
        ///     </para>
        /// </remarks>
        public IHttpClientBuilder AddMapleResult(Func<IServiceProvider, MapleResultHttpClientOptions> createOptions)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(createOptions);

            // A singleton of this registration only: the handlers of a client are created again when their lifetime ends
            // (HandlerLifetime), and every one of them gets the same options.
            var serviceKey = new object();
            builder.Services.AddKeyedSingleton(serviceKey, (serviceProvider, _) => CreateReadOnlyOptions(serviceProvider, createOptions));

            return ReplaceHandler(builder, (serviceProvider, _) =>
            {
                var options = serviceProvider.GetRequiredKeyedService<MapleResultHttpClientOptions>(serviceKey);
                var timeProvider = GetTimeProvider(serviceProvider);

                return new MapleResultHttpHandler(options, timeProvider);
            });
        }
    }

    #region helper methods

    private static MapleResultHttpClientOptions CreateReadOnlyOptions(IServiceProvider serviceProvider,
        Func<IServiceProvider, MapleResultHttpClientOptions> createOptions)
    {
        var options = createOptions(serviceProvider)
            ?? throw new InvalidOperationException(
                $"The function ‘{nameof(createOptions)}’ of AddMapleResult returned null; it has to return the options of the client.");

        options.MakeReadOnly();

        return options;
    }

    /// <summary>
    ///     Returns the clock of the service provider, for options without a <see cref="MapleResultHttpClientOptions.TimeProvider" />; else
    ///     <see cref="TimeProvider.System" />.
    /// </summary>
    private static TimeProvider GetTimeProvider(IServiceProvider serviceProvider)
    {
        return serviceProvider.GetService<TimeProvider>() ?? TimeProvider.System;
    }

    /// <summary>
    ///     Adds the handler of a registration in place of the handler of an earlier one, so a client has one handler and the last
    ///     registration wins, e.g., the one of the client after <c>ConfigureHttpClientDefaults</c>, whose configuration runs first. The
    ///     handler is added where the last registration is called, and is created with the handler of the earlier one (or
    ///     <see langword="null" />), whose options a function that sets the options starts from.
    /// </summary>
    private static IHttpClientBuilder ReplaceHandler(IHttpClientBuilder builder,
        Func<IServiceProvider, MapleResultHttpHandler?, MapleResultHttpHandler> createHandler)
    {
        return builder.ConfigureAdditionalHttpMessageHandlers((handlers, serviceProvider) =>
        {
            var earlierHandler = handlers
                .OfType<MapleResultHttpHandler>()
                .FirstOrDefault();

            if (earlierHandler is not null)
                handlers.Remove(earlierHandler);

            var handler = createHandler(serviceProvider, earlierHandler);
            handlers.Add(handler);
        });
    }

    #endregion
}
