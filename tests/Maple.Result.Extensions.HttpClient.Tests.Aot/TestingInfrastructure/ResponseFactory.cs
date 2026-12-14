// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System.Net;
using System.Text;

namespace Maple.Results.Extensions.HttpClient.Tests.Aot.TestingInfrastructure;

/// <summary>
/// Creates the responses of the scenarios, with the request that they answer.
/// </summary>
internal static class ResponseFactory
{
    #region consts

    internal const string RequestUri = "https://api.example.com/orders/42";

    #endregion

    internal static HttpResponseMessage Create(HttpStatusCode statusCode, HttpContent? content = null)
    {
        var response = new HttpResponseMessage(statusCode)
        {
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, RequestUri)
        };

        if (content is not null)
            response.Content = content;

        return response;
    }

    internal static HttpResponseMessage Create(HttpStatusCode statusCode, string body, string mediaType)
    {
        return Create(statusCode, new StringContent(body, Encoding.UTF8, mediaType));
    }
}
