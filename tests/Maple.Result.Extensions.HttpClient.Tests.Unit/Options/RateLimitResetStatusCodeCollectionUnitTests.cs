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
/// The status codes on which the resets of RateLimitResets are read (#55, #147): 408, 413, 429, 502, 503 and 504 by default, and the codes
/// that the options add.
/// </summary>
public sealed class RateLimitResetStatusCodeCollectionUnitTests
{
    #region consts

    private static readonly HttpStatusCode[] DefaultStatusCodes =
    [
        HttpStatusCode.RequestTimeout,
        HttpStatusCode.RequestEntityTooLarge,
        HttpStatusCode.TooManyRequests,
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
        sut.Count.ShouldBe(6);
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
        sut.Count.ShouldBe(7);
    }

    [Fact]
    public void Add_StatusCodes_AreEnumeratedInAscendingOrder()
    {
        // Arrange
        // An array: a collection expression in ShouldBe would create another collection, with its default status codes and its order.
        HttpStatusCode[] expected =
        [
            HttpStatusCode.RequestTimeout,
            HttpStatusCode.Conflict,
            HttpStatusCode.RequestEntityTooLarge,
            HttpStatusCode.TooManyRequests,
            HttpStatusCode.NotImplemented,
            HttpStatusCode.BadGateway,
            HttpStatusCode.ServiceUnavailable,
            HttpStatusCode.GatewayTimeout
        ];

        var sut = new RateLimitResetStatusCodeCollection();

        // Act
        sut.Add(HttpStatusCode.NotImplemented);
        sut.Add(HttpStatusCode.Conflict);

        // Assert
        sut.ShouldBe(expected);
    }

    [Fact]
    public void Add_StatusCodeThatIsThereAlready_KeepsItOnce()
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();

        // Act
        sut.Add(HttpStatusCode.ServiceUnavailable);

        // Assert
        sut.Count.ShouldBe(6);
    }

    // A success and a redirect have no retry hint.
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
        sut.Count.ShouldBe(6);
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

    #region Clear

    [Fact]
    public void Clear_DefaultAndAddedStatusCodes_RemovesAll()
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();
        sut.Add(HttpStatusCode.Forbidden);

        // Act
        sut.Clear();

        // Assert
        sut.ShouldBeEmpty();
        sut.Count.ShouldBe(0);
        sut.Contains(HttpStatusCode.TooManyRequests).ShouldBeFalse();
    }

    [Fact]
    public void Clear_ThenAdd_HasOnlyTheAddedStatusCode()
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();

        // Act
        sut.Clear();
        sut.Add(HttpStatusCode.TooManyRequests);

        // Assert
        sut.ShouldHaveSingleItem().ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public void Clear_ReadOnlyCollection_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(sut.Clear);

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.ShouldBe(DefaultStatusCodes);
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
    [InlineData(HttpStatusCode.InternalServerError)]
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

    #region CopyFrom

    // A new collection starts with the default status codes, which the copy of a collection without them must not bring back.
    [Fact]
    public void CopyFrom_CollectionWithoutADefaultStatusCode_HasTheStatusCodesOfTheSource()
    {
        // Arrange
        HttpStatusCode[] expected = [HttpStatusCode.Forbidden, HttpStatusCode.TooManyRequests];
        var source = new RateLimitResetStatusCodeCollection();
        source.Clear();
        source.Add(HttpStatusCode.TooManyRequests);
        source.Add(HttpStatusCode.Forbidden);
        var sut = new RateLimitResetStatusCodeCollection();

        // Act
        sut.CopyFrom(source);

        // Assert
        sut.ShouldBe(expected);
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
        sut.Count.ShouldBe(7);
    }

    #endregion

    #region Remove

    [Theory]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.Forbidden)]
    public void Remove_DefaultOrAddedStatusCode_RemovesItAndReturnsTrue(HttpStatusCode statusCode)
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();
        sut.Add(HttpStatusCode.Forbidden);

        // Act
        var result = sut.Remove(statusCode);

        // Assert
        result.ShouldBeTrue();
        sut.Contains(statusCode).ShouldBeFalse();
        sut.Count.ShouldBe(6);
    }

    // Not an exception for a code that Add refuses: it is never there.
    [Theory]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.OK)]
    public void Remove_StatusCodeThatIsNotThere_ReturnsFalse(HttpStatusCode statusCode)
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();

        // Act
        var result = sut.Remove(statusCode);

        // Assert
        result.ShouldBeFalse();
        sut.ShouldBe(DefaultStatusCodes);
    }

    [Fact]
    public void Remove_ThenAdd_HasTheStatusCodeAgain()
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();

        // Act
        sut.Remove(HttpStatusCode.BadGateway);
        sut.Add(HttpStatusCode.BadGateway);

        // Assert
        sut.ShouldBe(DefaultStatusCodes);
    }

    [Fact]
    public void Remove_ReadOnlyCollection_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new RateLimitResetStatusCodeCollection();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.Remove(HttpStatusCode.BadGateway));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.ShouldBe(DefaultStatusCodes);
    }

    #endregion
}
