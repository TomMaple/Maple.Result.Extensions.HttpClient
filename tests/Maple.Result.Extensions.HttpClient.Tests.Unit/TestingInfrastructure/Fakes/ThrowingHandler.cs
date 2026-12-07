// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;

/// <summary>
/// A primary handler of an <see cref="System.Net.Http.HttpClient" /> that fails every request with a new exception from the
/// factory, as SocketsHttpHandler does without a connection; it fails a synchronous Send too.
/// </summary>
internal sealed class ThrowingHandler(Func<Exception> createException) : HttpMessageHandler
{
    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        throw createException();
    }

    // Thrown after an await, so the stack trace of the exception starts here, as in SocketsHttpHandler.
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await Task.Yield();

        throw createException();
    }
}
