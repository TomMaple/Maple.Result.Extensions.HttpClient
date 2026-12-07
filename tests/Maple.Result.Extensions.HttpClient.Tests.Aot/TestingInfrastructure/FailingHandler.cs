// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.HttpClient.Tests.Aot.TestingInfrastructure;

/// <summary>
/// A primary handler of a client that fails every request without a response, as SocketsHttpHandler does without a connection.
/// </summary>
internal sealed class FailingHandler(HttpRequestError requestError, string message) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var exception = new HttpRequestException(requestError, message);
        return Task.FromException<HttpResponseMessage>(exception);
    }
}
