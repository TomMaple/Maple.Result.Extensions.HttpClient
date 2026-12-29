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

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.Options;

/// <summary>
/// The reset headers of the rate limits of an API, which the options of a client name with their format (#120): a mistake in the
/// configuration is found when an entry is added, not when a response is mapped.
/// </summary>
public sealed class RateLimitResetCollectionUnitTests
{
    #region consts

    private const string HeaderName = "x-ratelimit-reset";
    private const string RemainingHeaderName = "x-ratelimit-remaining";

    #endregion

    #region Add

    [Fact]
    public void Add_HeaderNameAndFormat_AddsTheEntryWithoutARemainingHeader()
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime);

        // Assert
        var entry = sut.ShouldHaveSingleItem();
        entry.HeaderName.ShouldBe(HeaderName);
        entry.Format.ShouldBe(RateLimitResetFormat.UnixTime);
        entry.RemainingHeaderName.ShouldBeNull();
    }

    [Fact]
    public void Add_RemainingHeaderName_AddsTheEntryWithIt()
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime, RemainingHeaderName);

        // Assert
        var entry = sut.ShouldHaveSingleItem();
        entry.RemainingHeaderName.ShouldBe(RemainingHeaderName);
    }

    [Theory]
    [InlineData(RateLimitResetFormat.UnixTime)]
    [InlineData(RateLimitResetFormat.Seconds)]
    [InlineData(RateLimitResetFormat.Date)]
    [InlineData(RateLimitResetFormat.GoDuration)]
    public void Add_DefinedFormat_AddsTheEntry(RateLimitResetFormat format)
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        sut.Add(HeaderName, format);

        // Assert
        sut.ShouldHaveSingleItem().Format.ShouldBe(format);
    }

    // The first reset that counts is the hint, so the order of Add is the priority.
    [Fact]
    public void Add_SeveralEntries_KeepsTheirOrder()
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        sut.Add("anthropic-ratelimit-requests-reset", RateLimitResetFormat.Date, "anthropic-ratelimit-requests-remaining");
        sut.Add("anthropic-ratelimit-tokens-reset", RateLimitResetFormat.Date, "anthropic-ratelimit-tokens-remaining");

        // Assert
        sut.Select(entry => entry.HeaderName).ShouldBe(["anthropic-ratelimit-requests-reset", "anthropic-ratelimit-tokens-reset"]);
    }

    // GitLab sends one reset as a Unix time and as an HTTP-date, with one remaining header.
    [Fact]
    public void Add_RemainingHeaderOfAnotherEntry_AddsTheEntry()
    {
        // Arrange
        var sut = new RateLimitResetCollection();
        sut.Add("RateLimit-Reset", RateLimitResetFormat.UnixTime, "RateLimit-Remaining");

        // Act
        sut.Add("RateLimit-ResetTime", RateLimitResetFormat.Date, "RateLimit-Remaining");

        // Assert
        sut.Count.ShouldBe(2);
    }

    [Fact]
    public void Add_NullHeaderName_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(null!, RateLimitResetFormat.UnixTime));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentNullException>();
        argumentException.ParamName.ShouldBe("headerName");
        sut.ShouldBeEmpty();
    }

    // A field name is a token (RFC 9110, section 5.1): no white space, no colon, only ASCII.
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("x ratelimit reset")]
    [InlineData("x-ratelimit-reset:")]
    [InlineData(" x-ratelimit-reset")]
    [InlineData("x-ratelimit-reset\r\n")]
    [InlineData("x-ratelimit-rését")]
    [InlineData("x-ratelimit-reset, x-ratelimit-reset-after")]
    public void Add_HeaderNameThatIsNotAFieldName_ThrowsArgumentException(string headerName)
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(headerName, RateLimitResetFormat.UnixTime));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("headerName");
        sut.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("x ratelimit remaining")]
    [InlineData("x-ratelimit-remaining:")]
    public void Add_RemainingHeaderNameThatIsNotAFieldName_ThrowsArgumentException(string remainingHeaderName)
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(HeaderName, RateLimitResetFormat.UnixTime, remainingHeaderName));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("remainingHeaderName");
        sut.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("!#$%&'*+-.^_`|~")]
    [InlineData("X-Rate-Limit-Reset")]
    [InlineData("anthropic-ratelimit-tokens-reset")]
    [InlineData("X_RateLimit_Reset2")]
    public void Add_HeaderNameWithAnyCharacterOfAToken_AddsTheEntry(string headerName)
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        sut.Add(headerName, RateLimitResetFormat.UnixTime, headerName + "-remaining");

        // Assert
        sut.ShouldHaveSingleItem().HeaderName.ShouldBe(headerName);
    }

    // The same rule as MetadataFromHeaders: the package never reads the credentials of a response.
    [Theory]
    [InlineData("Authorization")]
    [InlineData("Proxy-Authorization")]
    [InlineData("Cookie")]
    [InlineData("Set-Cookie")]
    [InlineData("Authentication-Info")]
    [InlineData("Proxy-Authentication-Info")]
    [InlineData("SET-COOKIE")]
    public void Add_HeaderWithCredentialsInAnyCase_ThrowsArgumentException(string headerName)
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(headerName, RateLimitResetFormat.UnixTime));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("headerName");
        argumentException.Message.ShouldContain($"‘{headerName}’");
        sut.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Authorization")]
    [InlineData("set-cookie")]
    public void Add_RemainingHeaderWithCredentials_ThrowsArgumentException(string remainingHeaderName)
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(HeaderName, RateLimitResetFormat.UnixTime, remainingHeaderName));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("remainingHeaderName");
        sut.ShouldBeEmpty();
    }

    // The headers of the hint are read already, before the resets.
    [Theory]
    [InlineData("Retry-After")]
    [InlineData("retry-after-ms")]
    [InlineData("x-ms-retry-after-ms")]
    [InlineData("RETRY-AFTER")]
    public void Add_HeaderOfTheRetryHintInAnyCase_ThrowsArgumentException(string headerName)
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(headerName, RateLimitResetFormat.Seconds));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("headerName");
        argumentException.Message.ShouldContain($"‘{headerName}’");
        sut.ShouldBeEmpty();
    }

    // One header has one format: a second entry for it is a mistake in the configuration.
    [Theory]
    [InlineData("x-ratelimit-reset")]
    [InlineData("X-RateLimit-Reset")]
    public void Add_HeaderOfAnotherEntryInAnyCase_ThrowsArgumentException(string headerName)
    {
        // Arrange
        var sut = new RateLimitResetCollection();
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime);

        // Act
        var exception = Record.Exception(() => sut.Add(headerName, RateLimitResetFormat.Seconds));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("headerName");
        sut.ShouldHaveSingleItem().Format.ShouldBe(RateLimitResetFormat.UnixTime);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Add_FormatThatIsNotDefined_ThrowsArgumentOutOfRangeException(int format)
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(HeaderName, (RateLimitResetFormat)format));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentOutOfRangeException>();
        argumentException.ParamName.ShouldBe("format");
        sut.ShouldBeEmpty();
    }

    [Fact]
    public void Add_ReadOnlyCollection_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new RateLimitResetCollection();
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime);
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.Add("x-ratelimit-reset-after", RateLimitResetFormat.Seconds));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.Count.ShouldBe(1);
    }

    #endregion

    #region Clear

    [Fact]
    public void Clear_SeveralEntries_RemovesAll()
    {
        // Arrange
        var sut = new RateLimitResetCollection();
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime);
        sut.Add("ratelimit-reset", RateLimitResetFormat.Seconds);

        // Act
        sut.Clear();

        // Assert
        sut.ShouldBeEmpty();
    }

    [Fact]
    public void Clear_ReadOnlyCollection_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new RateLimitResetCollection();
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime);
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(sut.Clear);

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.Count.ShouldBe(1);
    }

    #endregion

    #region Count

    [Fact]
    public void Count_NewCollection_IsZero()
    {
        // Act
        var sut = new RateLimitResetCollection();

        // Assert
        sut.Count.ShouldBe(0);
    }

    [Fact]
    public void Count_TwoEntries_IsTwo()
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime);
        sut.Add("x-ratelimit-reset-after", RateLimitResetFormat.Seconds);

        // Assert
        sut.Count.ShouldBe(2);
    }

    #endregion

    #region GetEntry

    [Fact]
    public void GetEntry_Index_ReturnsTheEntryOfThatPosition()
    {
        // Arrange
        var sut = new RateLimitResetCollection();
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime);
        sut.Add("x-ratelimit-reset-after", RateLimitResetFormat.Seconds);

        // Act
        var entry = sut.GetEntry(1);

        // Assert
        entry.HeaderName.ShouldBe("x-ratelimit-reset-after");
    }

    #endregion

    #region GetEnumerator

    [Fact]
    public void GetEnumerator_NewCollection_HasNoEntry()
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        using var enumerator = sut.GetEnumerator();

        // Assert
        enumerator.MoveNext().ShouldBeFalse();
    }

    [Fact]
    public void GetEnumerator_NonGeneric_ReturnsTheEntries()
    {
        // Arrange
        var sut = new RateLimitResetCollection();
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime);
        IEnumerable enumerable = sut;

        // Act
        var enumerator = enumerable.GetEnumerator();

        // Assert
        enumerator.MoveNext().ShouldBeTrue();
        enumerator.Current.ShouldBeOfType<RateLimitReset>().HeaderName.ShouldBe(HeaderName);
        enumerator.MoveNext().ShouldBeFalse();
    }

    #endregion

    #region MakeReadOnly

    [Fact]
    public void MakeReadOnly_CalledTwice_KeepsTheEntries()
    {
        // Arrange
        var sut = new RateLimitResetCollection();
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime);

        // Act
        sut.MakeReadOnly();
        sut.MakeReadOnly();

        // Assert
        sut.ShouldHaveSingleItem().HeaderName.ShouldBe(HeaderName);
    }

    #endregion

    #region Remove

    [Theory]
    [InlineData("x-ratelimit-reset")]
    [InlineData("X-RateLimit-Reset")]
    public void Remove_HeaderInAnyCase_RemovesTheEntryAndReturnsTrue(string headerName)
    {
        // Arrange
        var sut = new RateLimitResetCollection();
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime, RemainingHeaderName);
        sut.Add("ratelimit-reset", RateLimitResetFormat.Seconds);

        // Act
        var result = sut.Remove(headerName);

        // Assert
        result.ShouldBeTrue();
        sut.ShouldHaveSingleItem().HeaderName.ShouldBe("ratelimit-reset");
    }

    // The remaining header is a part of an entry, not its name.
    [Theory]
    [InlineData("ratelimit-reset")]
    [InlineData(RemainingHeaderName)]
    [InlineData("")]
    public void Remove_HeaderThatIsNotThere_ReturnsFalse(string headerName)
    {
        // Arrange
        var sut = new RateLimitResetCollection();
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime, RemainingHeaderName);

        // Act
        var result = sut.Remove(headerName);

        // Assert
        result.ShouldBeFalse();
        sut.Count.ShouldBe(1);
    }

    // The first reset that counts is the hint, so the order matters.
    [Fact]
    public void Remove_ThenAdd_ChangesTheFormatAndMakesItTheLastEntry()
    {
        // Arrange
        var sut = new RateLimitResetCollection();
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime);
        sut.Add("ratelimit-reset", RateLimitResetFormat.Seconds);

        // Act
        sut.Remove(HeaderName);
        sut.Add(HeaderName, RateLimitResetFormat.Date);

        // Assert
        sut.Select(entry => entry.HeaderName).ShouldBe(["ratelimit-reset", HeaderName]);
        sut.GetEntry(1).Format.ShouldBe(RateLimitResetFormat.Date);
    }

    [Fact]
    public void Remove_NullHeaderName_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new RateLimitResetCollection();

        // Act
        var exception = Record.Exception(() => sut.Remove(null!));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("headerName");
    }

    [Fact]
    public void Remove_ReadOnlyCollection_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new RateLimitResetCollection();
        sut.Add(HeaderName, RateLimitResetFormat.UnixTime);
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.Remove(HeaderName));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.Count.ShouldBe(1);
    }

    #endregion
}
