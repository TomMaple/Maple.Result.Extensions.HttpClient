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
/// The entries that name the headers of a response to store in the metadata of an error (#58): a mistake in the configuration is
/// found when an entry is added, not when a response is mapped.
/// </summary>
public sealed class HeaderMetadataCollectionUnitTests
{
    #region consts

    private const string HeaderName = "X-Request-ID";
    private const string Key = "requestId";

    #endregion

    #region Add

    [Fact]
    public void Add_KeyAndOneHeaderName_AddsTheEntry()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        sut.Add(Key, HeaderName);

        // Assert
        var entry = sut.ShouldHaveSingleItem();
        entry.Key.ShouldBe(Key);
        entry.Value.ShouldBe([HeaderName]);
    }

    [Fact]
    public void Add_SeveralHeaderNames_KeepsTheirOrder()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        sut.Add(Key, "X-Request-ID", "Request-Id", "x-ms-request-id");

        // Assert
        var entry = sut.ShouldHaveSingleItem();
        entry.Value.ShouldBe(["X-Request-ID", "Request-Id", "x-ms-request-id"]);
    }

    [Fact]
    public void Add_SeveralEntries_KeepsTheirOrder()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        sut.Add("requestId", "X-Request-ID");
        sut.Add("correlationId", "X-Correlation-ID");
        sut.Add("errorCode", "x-ms-error-code");

        // Assert
        var keys = sut
            .Select(entry => entry.Key)
            .ToList();

        keys.ShouldBe(["requestId", "correlationId", "errorCode"]);
    }

    // Two entries may read the same header, and one entry may name a header that another one names.
    [Fact]
    public void Add_HeaderNameOfAnotherEntry_AddsTheEntry()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        sut.Add("requestId", "X-Request-ID");

        // Act
        sut.Add("anyId", "X-Correlation-ID", "X-Request-ID");

        // Assert
        sut.Count.ShouldBe(2);
    }

    [Fact]
    public void Add_HeaderNamesChangedAfterwards_KeepsTheNamesThatWereAdded()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        string[] headerNames = ["X-Request-ID", "Request-Id"];
        sut.Add(Key, headerNames);

        // Act
        headerNames[0] = "Authorization";

        // Assert
        var entry = sut.ShouldHaveSingleItem();
        entry.Value.ShouldBe(["X-Request-ID", "Request-Id"]);
    }

    [Fact]
    public void Add_HeaderNamesAsAList_AddsTheEntry()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        var headerNames = new List<string> { "X-Request-ID", "Request-Id" };

        // Act
        sut.Add(Key, headerNames);

        // Assert
        var entry = sut.ShouldHaveSingleItem();
        entry.Value.ShouldBe(["X-Request-ID", "Request-Id"]);
    }

    [Fact]
    public void Add_ListOfHeaderNamesChangedAfterwards_KeepsTheNamesThatWereAdded()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        var headerNames = new List<string> { "X-Request-ID", "Request-Id" };
        sut.Add(Key, headerNames);

        // Act
        headerNames.Add("Authorization");

        // Assert
        var entry = sut.ShouldHaveSingleItem();
        entry.Value.ShouldBe(["X-Request-ID", "Request-Id"]);
    }

    // A sequence may be costly to read, or give other names the second time (e.g., a query), so it is read once.
    [Fact]
    public void Add_HeaderNamesAsASequence_EnumeratesItOnce()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        var enumerations = 0;

        IEnumerable<string> GetHeaderNames()
        {
            enumerations++;
            yield return "X-Request-ID";
            yield return "Request-Id";
        }

        // Act
        sut.Add(Key, GetHeaderNames());

        // Assert
        var entry = sut.ShouldHaveSingleItem();
        entry.Value.ShouldBe(["X-Request-ID", "Request-Id"]);
        enumerations.ShouldBe(1);
    }

    [Fact]
    public void Add_SequenceWithoutAHeaderName_ThrowsArgumentException()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        var headerNames = Enumerable.Empty<string>();

        // Act
        var exception = Record.Exception(() => sut.Add(Key, headerNames));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("headerNames");
        sut.ShouldBeEmpty();
    }

    [Fact]
    public void Add_ListWithAHeaderWithCredentials_AddsNoEntry()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        var headerNames = new List<string> { "X-Request-ID", "Set-Cookie" };

        // Act
        var exception = Record.Exception(() => sut.Add(Key, headerNames));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("headerNames");
        sut.ShouldBeEmpty();
    }

    [Fact]
    public void Add_NullKey_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(null!, HeaderName));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentNullException>();
        argumentException.ParamName.ShouldBe("key");
        sut.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void Add_EmptyOrWhiteSpaceKey_ThrowsArgumentException(string key)
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(key, HeaderName));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("key");
        sut.ShouldBeEmpty();
    }

    // The core does not trim a key, so it rejects one with white space at an end; the entry is rejected before a response needs it.
    [Theory]
    [InlineData(" requestId")]
    [InlineData("requestId ")]
    public void Add_KeyWithWhiteSpaceAtAnEnd_ThrowsArgumentException(string key)
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(key, HeaderName));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("key");
        argumentException.Message.ShouldContain("white space");
        sut.ShouldBeEmpty();
    }

    // The members of problem details (RFC 9457) are fields of the error, never metadata.
    [Theory]
    [InlineData("type")]
    [InlineData("title")]
    [InlineData("status")]
    [InlineData("detail")]
    [InlineData("instance")]
    [InlineData("errors")]
    [InlineData("detailTemplated")]
    [InlineData("Title")]
    [InlineData("STATUS")]
    public void Add_KeyThatTheCoreReserves_ThrowsArgumentException(string key)
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(key, HeaderName));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("key");
        argumentException.Message.ShouldContain($"‘{key}’");
        sut.ShouldBeEmpty();
    }

    // A header that an application names must not pass for the retry hint, which a service that gets the error reads.
    [Theory]
    [InlineData("retryAfter")]
    [InlineData("retryable")]
    [InlineData("RetryAfter")]
    [InlineData("RETRYABLE")]
    public void Add_KeyOfTheRetryHint_ThrowsArgumentException(string key)
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(key, HeaderName));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("key");
        argumentException.Message.ShouldContain($"‘{key}’");
        sut.ShouldBeEmpty();
    }

    // What the package stores is in items of their own types, so these keys are free (#138).
    [Theory]
    [InlineData("httpStatusCode")]
    [InlineData("exceptionType")]
    [InlineData("exceptionMessage")]
    [InlineData("httpRequestError")]
    [InlineData("problemStatusCode")]
    [InlineData("retryAfterSeconds")]
    [InlineData("retryAfterDate")]
    public void Add_KeyThatThePackageOnceKeptForItself_AddsIt(string key)
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        sut.Add(key, HeaderName);

        // Assert
        sut.Count.ShouldBe(1);
    }

    // The keys of the metadata ignore the case, so two entries with keys that differ only in case would write the same entry.
    [Theory]
    [InlineData("requestId")]
    [InlineData("RequestID")]
    public void Add_KeyOfAnotherEntryInAnyCase_ThrowsArgumentException(string key)
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        sut.Add("requestId", "X-Request-ID");

        // Act
        var exception = Record.Exception(() => sut.Add(key, "Request-Id"));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("key");
        var entry = sut.ShouldHaveSingleItem();
        entry.Value.ShouldBe(["X-Request-ID"]);
    }

    [Fact]
    public void Add_NullHeaderNames_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(Key, null!));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentNullException>();
        argumentException.ParamName.ShouldBe("headerNames");
        sut.ShouldBeEmpty();
    }

    [Fact]
    public void Add_NoHeaderName_ThrowsArgumentException()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(Key));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("headerNames");
        sut.ShouldBeEmpty();
    }

    // A field name is a token (RFC 9110, section 5.1): no white space, no colon, only ASCII.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("X Request ID")]
    [InlineData("X-Request-ID:")]
    [InlineData(" X-Request-ID")]
    [InlineData("X-Request-ID\r\n")]
    [InlineData("X-Réquest-ID")]
    [InlineData("X-Request-ID, Request-Id")]
    public void Add_HeaderNameThatIsNotAFieldName_ThrowsArgumentException(string? headerName)
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(Key, "Request-Id", headerName!));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("headerNames");
        sut.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("!#$%&'*+-.^_`|~")]
    [InlineData("x-ms-request-id")]
    [InlineData("CF-Ray")]
    [InlineData("X_Request_ID2")]
    public void Add_HeaderNameWithAnyCharacterOfAToken_AddsTheEntry(string headerName)
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        sut.Add(Key, headerName);

        // Assert
        var entry = sut.ShouldHaveSingleItem();
        entry.Value.ShouldBe([headerName]);
    }

    // Rule 2 of #58: the metadata of an error is logged and written into problem details that other services read.
    [Theory]
    [InlineData("Authorization")]
    [InlineData("Proxy-Authorization")]
    [InlineData("Cookie")]
    [InlineData("Set-Cookie")]
    [InlineData("Authentication-Info")]
    [InlineData("Proxy-Authentication-Info")]
    [InlineData("authorization")]
    [InlineData("SET-COOKIE")]
    public void Add_HeaderWithCredentialsInAnyCase_ThrowsArgumentException(string headerName)
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        var exception = Record.Exception(() => sut.Add("credentials", headerName));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("headerNames");
        argumentException.Message.ShouldContain($"‘{headerName}’");
        sut.ShouldBeEmpty();
    }

    [Fact]
    public void Add_HeaderWithCredentialsAfterOtherNames_AddsNoEntry()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        var exception = Record.Exception(() => sut.Add(Key, "X-Request-ID", "Request-Id", "Set-Cookie"));

        // Assert
        exception.ShouldBeOfType<ArgumentException>();
        sut.ShouldBeEmpty();
    }

    [Fact]
    public void Add_ReadOnlyCollection_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        sut.Add("requestId", "X-Request-ID");
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.Add("correlationId", "X-Correlation-ID"));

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
        var sut = new HeaderMetadataCollection();
        sut.Add(Key, HeaderName);
        sut.Add("correlationId", "X-Correlation-ID");

        // Act
        sut.Clear();

        // Assert
        sut.ShouldBeEmpty();
    }

    [Fact]
    public void Clear_ReadOnlyCollection_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        sut.Add(Key, HeaderName);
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
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        var result = sut.Count;

        // Assert
        result.ShouldBe(0);
    }

    [Fact]
    public void Count_TwoEntries_IsTwo()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        sut.Add("requestId", "X-Request-ID", "Request-Id");
        sut.Add("correlationId", "X-Correlation-ID");

        // Act
        var result = sut.Count;

        // Assert
        result.ShouldBe(2);
    }

    #endregion

    #region GetEnumerator

    [Fact]
    public void GetEnumerator_NewCollection_HasNoEntry()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        using var enumerator = sut.GetEnumerator();

        // Assert
        enumerator.MoveNext().ShouldBeFalse();
    }

    [Fact]
    public void GetEnumerator_NonGeneric_ReturnsTheEntries()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        sut.Add(Key, HeaderName);
        IEnumerable enumerable = sut;

        // Act
        var enumerator = enumerable.GetEnumerator();

        // Assert
        enumerator.MoveNext().ShouldBeTrue();
        var entry = enumerator.Current.ShouldBeOfType<KeyValuePair<string, IReadOnlyList<string>>>();
        entry.Key.ShouldBe(Key);
        enumerator.MoveNext().ShouldBeFalse();
    }

    // The names of an entry cannot be changed through the collection, e.g., to a header with credentials.
    [Fact]
    public void GetEnumerator_HeaderNamesOfAnEntry_AreNotAnArray()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        sut.Add(Key, HeaderName);

        // Act
        var entry = sut.ShouldHaveSingleItem();

        // Assert
        entry.Value.ShouldNotBeAssignableTo<string[]>();
    }

    #endregion

    #region Remove

    [Theory]
    [InlineData("requestId")]
    [InlineData("REQUESTID")]
    public void Remove_KeyInAnyCase_RemovesTheEntryAndReturnsTrue(string key)
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        sut.Add(Key, HeaderName);
        sut.Add("correlationId", "X-Correlation-ID");

        // Act
        var result = sut.Remove(key);

        // Assert
        result.ShouldBeTrue();
        sut.ShouldHaveSingleItem().Key.ShouldBe("correlationId");
    }

    // The name of a header is a part of an entry, not its key.
    [Theory]
    [InlineData("correlationId")]
    [InlineData(HeaderName)]
    [InlineData("")]
    public void Remove_KeyThatIsNotThere_ReturnsFalse(string key)
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        sut.Add(Key, HeaderName);

        // Act
        var result = sut.Remove(key);

        // Assert
        result.ShouldBeFalse();
        sut.Count.ShouldBe(1);
    }

    [Fact]
    public void Remove_ThenAdd_ChangesTheHeadersAndMakesItTheLastEntry()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        sut.Add(Key, HeaderName);
        sut.Add("correlationId", "X-Correlation-ID");

        // Act
        sut.Remove(Key);
        sut.Add(Key, "Request-Id");

        // Assert
        sut.Select(entry => entry.Key).ShouldBe(["correlationId", Key]);
        sut.GetEntry(1).Value.ShouldBe(["Request-Id"]);
    }

    [Fact]
    public void Remove_NullKey_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();

        // Act
        var exception = Record.Exception(() => sut.Remove(null!));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("key");
    }

    [Fact]
    public void Remove_ReadOnlyCollection_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new HeaderMetadataCollection();
        sut.Add(Key, HeaderName);
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.Remove(Key));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.Count.ShouldBe(1);
    }

    #endregion
}
