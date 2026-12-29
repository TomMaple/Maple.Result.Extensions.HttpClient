// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Helpers;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.Helpers;

public sealed class HttpRequestErrorDetailsUnitTests
{
    #region Get

    // A fixed text for each kind of failure: the message of the exception can name the host and the port, and the detail travels.
    [Theory]
    [InlineData(HttpRequestError.NameResolutionError, "The name of the host could not be resolved.")]
    [InlineData(HttpRequestError.ConnectionError, "A connection to the server could not be established.")]
    [InlineData(HttpRequestError.SecureConnectionError, "A secure connection to the server could not be established.")]
    [InlineData(HttpRequestError.ProxyTunnelError, "A tunnel through the proxy could not be established.")]
    [InlineData(HttpRequestError.ResponseEnded, "The response ended before it was complete.")]
    [InlineData(HttpRequestError.InvalidResponse, "The response is not valid HTTP.")]
    [InlineData(HttpRequestError.HttpProtocolError, "An HTTP/2 or HTTP/3 protocol error occurred.")]
    [InlineData(HttpRequestError.UserAuthenticationError, "The authentication failed.")]
    [InlineData(HttpRequestError.ConfigurationLimitExceeded, "The response exceeded a limit that is configured for the client.")]
    [InlineData(HttpRequestError.VersionNegotiationError, "The requested version of HTTP could not be negotiated.")]
    [InlineData(HttpRequestError.ExtendedConnectNotSupported, "The server does not support the extended CONNECT method.")]
    public void Get_KnownHttpRequestError_ReturnsItsText(HttpRequestError requestError, string expected)
    {
        // Act
        var result = HttpRequestErrorDetails.Get(requestError);

        // Assert
        result.ShouldBe(expected);
    }

    // Unknown says nothing that the title does not, and a member that a later .NET adds has no text yet.
    [Theory]
    [InlineData(HttpRequestError.Unknown)]
    [InlineData((HttpRequestError)999)]
    public void Get_UnknownHttpRequestError_ReturnsNull(HttpRequestError requestError)
    {
        // Act
        var result = HttpRequestErrorDetails.Get(requestError);

        // Assert
        result.ShouldBeNull();
    }

    // Every member of the enumeration of this .NET has a text, except Unknown: a new one is noticed when .NET is updated.
    public static TheoryData<HttpRequestError> DefinedHttpRequestErrors
        => new(Enum.GetValues<HttpRequestError>().Where(requestError => requestError != HttpRequestError.Unknown));

    [Theory]
    [MemberData(nameof(DefinedHttpRequestErrors))]
    public void Get_DefinedHttpRequestError_ReturnsAText(HttpRequestError requestError)
    {
        // Act
        var result = HttpRequestErrorDetails.Get(requestError);

        // Assert
        result.ShouldNotBeNullOrWhiteSpace();
    }

    #endregion
}
