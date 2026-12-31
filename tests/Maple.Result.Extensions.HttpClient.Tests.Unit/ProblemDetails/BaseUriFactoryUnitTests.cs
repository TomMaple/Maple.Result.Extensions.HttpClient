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
using Maple.Results.Extensions.HttpClient.ProblemDetails;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.ProblemDetails;

/// <summary>
/// The base URI on its own; how a type and an instance are resolved against it is tested through ToResultAsync
/// (HttpResponseMessageExtensionsProblemDetailsUnitTests).
/// </summary>
public sealed class BaseUriFactoryUnitTests
{
    #region consts

    private static readonly Uri RequestUri = new("https://api.example.com/orders/42");
    private static readonly Uri RequestUriWithCredentials = new("https://user:password@api.example.com:8443/orders/42?api_key=secret");

    #endregion

    #region Create

    [Fact]
    public void Create_NoMapBaseUri_ReturnsTheRequestUriWithoutItsCredentials()
    {
        // Act
        var result = BaseUriFactory.Create(RequestUriWithCredentials, null);

        // Assert
        result.ShouldBe(new Uri("https://api.example.com:8443/orders/42"));
    }

    [Fact]
    public void Create_MapBaseUri_ReceivesTheRequestUriWithoutItsCredentials()
    {
        // Arrange
        Uri? received = null;

        // Act
        BaseUriFactory.Create(RequestUriWithCredentials, uri => received = uri);

        // Assert
        received.ShouldNotBeNull();
        received.AbsoluteUri.ShouldBe("https://api.example.com:8443/orders/42");
    }

    [Fact]
    public void Create_MapBaseUriReturnsAUri_ReturnsThatUri()
    {
        // Arrange
        var baseUri = new Uri("https://www.example.com/probs/");

        // Act
        var result = BaseUriFactory.Create(RequestUri, _ => baseUri);

        // Assert
        result.ShouldBeSameAs(baseUri);
    }

    [Fact]
    public void Create_MapBaseUriReturnsNull_ReturnsNull()
    {
        // Act
        var result = BaseUriFactory.Create(RequestUri, _ => null);

        // Assert
        result.ShouldBeNull();
    }

    // Nothing can be resolved against about:blank, although .NET does it (e.g., to about:out-of-credit).
    [Theory]
    [InlineData("about:blank")]
    [InlineData("ABOUT:BLANK")]
    public void Create_MapBaseUriReturnsAboutBlank_ReturnsNull(string baseUri)
    {
        // Act
        var result = BaseUriFactory.Create(RequestUri, _ => new Uri(baseUri));

        // Assert
        result.ShouldBeNull();
    }

    // The message names the function but not the URI, which can be what the function was meant to hide.
    [Fact]
    public void Create_MapBaseUriReturnsARelativeUri_ThrowsInvalidOperationException()
    {
        // Act
        var exception = Record.Exception(() => BaseUriFactory.Create(RequestUri, _ => new Uri("/orders/secret", UriKind.Relative)));

        // Assert
        var invalidOperationException = exception.ShouldBeOfType<InvalidOperationException>();
        invalidOperationException.Message.ShouldContain(nameof(MapleResultHttpClientOptions.MapBaseUri));
        invalidOperationException.Message.ShouldNotContain("secret");
    }

    #endregion
}
