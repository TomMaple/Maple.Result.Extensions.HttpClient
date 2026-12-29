// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Options;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Maple.Results.Extensions.HttpClient.Handlers;

/// <summary>
///     Stores the options of a client on each of its requests under <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, so that
///     a method of <see cref="HttpResponseMessageExtensions" /> on a response of the client uses them; a request that has options of its
///     own keeps them. When the response arrives, it notes the time under <see cref="ReceivedAtKey" />, from which a delay of the retry
///     hint counts. When the request fails without a response, it remembers the options of the request for the exception
///     (<see cref="ExceptionOptions" />), so that a method of <see cref="HttpResponseMessageTaskExtensions" /> on the task of the request
///     uses them; the exception passes as it is.
/// </summary>
/// <param name="options">The read-only options of the client.</param>
/// <param name="timeProvider">
///     The clock of the service provider (or <see cref="TimeProvider.System" />), for options without a
///     <see cref="MapleResultHttpClientOptions.TimeProvider" />.
/// </param>
internal sealed class MapleResultHttpHandler(MapleResultHttpClientOptions options, TimeProvider timeProvider) : DelegatingHandler
{
    #region consts

    private const string ReceivedAtKeyName = "Maple.Results.Extensions.HttpClient.ReceivedAt";

    #endregion

    /// <summary>
    ///     Gets the options that the handler sets on a request without options; a later registration of the client starts from them.
    /// </summary>
    internal MapleResultHttpClientOptions Options => options;

    /// <summary>
    ///     Gets the key of the time when the response of a request arrived, in the options of the request.
    /// </summary>
    internal static HttpRequestOptionsKey<DateTimeOffset> ReceivedAtKey { get; } = new(ReceivedAtKeyName);

    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var requestOptions = SetOptions(request);
        HttpResponseMessage response;
        try
        {
            response = base.Send(request, cancellationToken);
        }
        catch (Exception exception) when (ExceptionOptions.Remember(exception, requestOptions))
        {
            // Not reached: the filter returns false, so the exception passes without being caught.
            throw;
        }

        SetReceivedAt(request, requestOptions);

        return response;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var requestOptions = SetOptions(request);
        HttpResponseMessage response;
        try
        {
            response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (ExceptionOptions.Remember(exception, requestOptions))
        {
            // Not reached: the filter returns false, so the exception passes without being caught.
            throw;
        }

        SetReceivedAt(request, requestOptions);

        return response;
    }

    #region helper methods

    /// <summary>
    ///     Stores the options of the client on the request, unless it has options of its own (a <see langword="null" /> value counts as
    ///     none, as for <see cref="HttpRequestOptions.TryGetValue{TValue}" />).
    /// </summary>
    /// <returns>The options of the request.</returns>
    private MapleResultHttpClientOptions SetOptions(HttpRequestMessage request)
    {
        if (request.Options.TryGetValue(MapleResultHttpClientOptions.RequestOptionsKey, out var requestOptions))
            return requestOptions;

        request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, options);

        return options;
    }

    /// <summary>
    ///     Notes the time on the request, with the clock of its options, or else the one of the service provider.
    /// </summary>
    private void SetReceivedAt(HttpRequestMessage request, MapleResultHttpClientOptions requestOptions)
    {
        var clock = requestOptions.TimeProvider ?? timeProvider;
        var receivedAt = clock.GetUtcNow();
        request.Options.Set(ReceivedAtKey, receivedAt);
    }

    #endregion
}
