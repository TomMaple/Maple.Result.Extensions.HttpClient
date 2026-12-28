// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.ErrorExtensions;
using System.Net.Http;

namespace Maple.Results.Extensions.HttpClient.Helpers;

/// <summary>
///     The details of the errors of this package for a failure of the transport, one fixed text for each <see cref="HttpRequestError" />.
/// </summary>
/// <remarks>
///     The detail of an error travels (into the logs, and into the problem details that a service passes on), and the message of an
///     exception of <see cref="System.Net.Http.HttpClient" /> can name the host and the port: the message is stored only on request, in the
///     internal item <see cref="ExceptionInfo" />.
/// </remarks>
internal static class HttpRequestErrorDetails
{
    /// <summary>
    ///     Returns the detail of the <paramref name="requestError" />, or <see langword="null" /> for
    ///     <see cref="HttpRequestError.Unknown" /> and for a value that this version of .NET does not define.
    /// </summary>
    internal static string? Get(HttpRequestError requestError)
    {
        return requestError switch
        {
            HttpRequestError.NameResolutionError => "The name of the host could not be resolved.",
            HttpRequestError.ConnectionError => "A connection to the server could not be established.",
            HttpRequestError.SecureConnectionError => "A secure connection to the server could not be established.",
            HttpRequestError.ProxyTunnelError => "A tunnel through the proxy could not be established.",
            HttpRequestError.ResponseEnded => "The response ended before it was complete.",
            HttpRequestError.InvalidResponse => "The response is not valid HTTP.",
            HttpRequestError.HttpProtocolError => "An HTTP/2 or HTTP/3 protocol error occurred.",
            HttpRequestError.UserAuthenticationError => "The authentication failed.",
            HttpRequestError.ConfigurationLimitExceeded => "The response exceeded a limit that is configured for the client.",
            HttpRequestError.VersionNegotiationError => "The requested version of HTTP could not be negotiated.",
            HttpRequestError.ExtendedConnectNotSupported => "The server does not support the extended CONNECT method.",
            _ => null
        };
    }
}
