// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Maple.Results.Extensions.HttpClient.Handlers;

/// <summary>
///     Stores the options of a client on each of its requests under <see cref="MapleResultHttpClientOptions.RequestOptionsKey" />, so that a
///     <c>ToResultAsync</c> method of a response of the client uses them; a request that has options of its own keeps them.
/// </summary>
/// <param name="options">The read-only options of the client.</param>
internal sealed class MapleResultHttpHandler(MapleResultHttpClientOptions options) : DelegatingHandler
{
    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        SetOptions(request);

        return base.Send(request, cancellationToken);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        SetOptions(request);

        return base.SendAsync(request, cancellationToken);
    }

    #region helper methods

    private void SetOptions(HttpRequestMessage request)
    {
        if (!request.Options.TryGetValue(MapleResultHttpClientOptions.RequestOptionsKey, out _))
            request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, options);
    }

    #endregion
}
