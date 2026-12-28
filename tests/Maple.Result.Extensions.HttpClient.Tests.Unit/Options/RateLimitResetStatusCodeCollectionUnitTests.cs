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
using System.Collections;
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.Options;

/// <summary>
/// The status codes on which the retry hint of an error response is read (#55): 408, 413, 429, 500, 502, 503 and 504 by default, and the
/// codes that the options add.
/// </summary>
public class RateLimitResetStatusCodeCollectionUnitTests
{
    #region consts

    private static readonly HttpStatusCode[] DefaultStatusCodes =
    [
        HttpStatusCode.RequestTimeout,
        HttpStatusCode.RequestEntityTooLarge,
        HttpStatusCode.TooManyRequests,
        HttpStatusCode.InternalServerError,
        HttpStatusCode.BadGateway,
        HttpStatusCode.ServiceUnavailable,
        HttpStatusCode.GatewayTimeout
    ];

    #endregion

    #region constructor

    [Fact]
    public void Ctor_NoArguments_HasTheDefaultStatusCodes()
    {
        // Act
        var sut = new RateLimitResetStatusCodeCollection();

        // Assert
        sut.ShouldBe(DefaultStatusCodes);
        sut.Count.ShouldBe(7);
    }

    #endregion

    #region Add

    [Theory]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NotImplemented)]
    [InlineData((HttpStatusCode)599)]
    [InlineData((HttpStatusCode)600)]
    public void Add_StatusCodeOf400OrGreater_AddsIt(HttpStatusCode statusCode)
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();

        // Act
        sut.Add(statusCode);

        // Assert
        sut.Contains(statusCode).ShouldBeTrue();
        sut.Count.ShouldBe(8);
    }

    [Fact]
    public void Add_StatusCodes_AreEnumeratedInAscendingOrder()
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();

        // Act
        sut.Add(HttpStatusCode.NotImplemented);
        sut.Add(HttpStatusCode.Conflict);

        // Assert
        sut.ShouldBe(
        [
            HttpStatusCode.RequestTimeout,
            HttpStatusCode.Conflict,
            HttpStatusCode.RequestEntityTooLarge,
            HttpStatusCode.TooManyRequests,
            HttpStatusCode.InternalServerError,
            HttpStatusCode.NotImplemented,
            HttpStatusCode.BadGateway,
            HttpStatusCode.ServiceUnavailable,
            HttpStatusCode.GatewayTimeout
        ]);
    }

    [Fact]
    public void Add_StatusCodeThatIsThereAlready_KeepsItOnce()
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();

        // Act
        sut.Add(HttpStatusCode.ServiceUnavailable);

        // Assert
        sut.Count.ShouldBe(7);
    }

    // A success has no retry hint, and on a 3xx Retry-After times a redirect (RFC 9110, section 10.2.3).
    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Accepted)]
    [InlineData(HttpStatusCode.MovedPermanently)]
    [InlineData(HttpStatusCode.TemporaryRedirect)]
    [InlineData((HttpStatusCode)399)]
    [InlineData((HttpStatusCode)0)]
    [InlineData((HttpStatusCode)(-1))]
    public void Add_StatusCodeBelow400_ThrowsArgumentOutOfRangeException(HttpStatusCode statusCode)
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(statusCode));

        // Assert
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("statusCode");
        sut.Count.ShouldBe(7);
    }

    [Fact]
    public void Add_ReadOnlyCollection_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.Add(HttpStatusCode.Conflict));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.Contains(HttpStatusCode.Conflict).ShouldBeFalse();
    }

    #endregion

    #region Contains

    [Theory]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.RequestEntityTooLarge)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public void Contains_DefaultStatusCode_ReturnsTrue(HttpStatusCode statusCode)
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();

        // Act
        var result = sut.Contains(statusCode);

        // Assert
        result.ShouldBeTrue();
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.MovedPermanently)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.NotImplemented)]
    public void Contains_OtherStatusCode_ReturnsFalse(HttpStatusCode statusCode)
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();

        // Act
        var result = sut.Contains(statusCode);

        // Assert
        result.ShouldBeFalse();
    }

    #endregion

    #region GetEnumerator

    [Fact]
    public void GetEnumerator_NonGeneric_ReturnsTheStatusCodes()
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();
        var statusCodes = new List<HttpStatusCode>();

        // Act
        foreach (var statusCode in (IEnumerable)sut)
            statusCodes.Add((HttpStatusCode)statusCode);

        // Assert
        statusCodes.ShouldBe(DefaultStatusCodes);
    }

    #endregion

    #region MakeReadOnly

    [Fact]
    public void MakeReadOnly_CalledTwice_KeepsTheStatusCodes()
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();
        sut.Add(HttpStatusCode.Conflict);

        // Act
        sut.MakeReadOnly();
        sut.MakeReadOnly();

        // Assert
        sut.Count.ShouldBe(8);
    }

    #endregion
}
