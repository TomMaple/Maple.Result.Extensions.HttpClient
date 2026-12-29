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
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.Options;

/// <summary>
/// The names and the functions that accept the members of a problem details body for its error (#55, #138): a mistake in the
/// configuration is found when an entry is added, not when a response is mapped.
/// </summary>
public sealed class BodyMetadataFilterUnitTests
{
    #region Accepts

    [Fact]
    public void Accepts_NewFilter_AcceptsNoMember()
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        var result = sut.Accepts("orderId");

        // Assert
        result.ShouldBeFalse();
    }

    [Theory]
    [InlineData("orderId")]
    [InlineData("OrderId")]
    [InlineData("ORDERID")]
    public void Accepts_NameInAnyCase_AcceptsTheMember(string memberName)
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add("orderId");

        // Act
        var result = sut.Accepts(memberName);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public void Accepts_OtherName_DoesNotAcceptTheMember()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add("orderId", "balance");

        // Act
        var result = sut.Accepts("debugToken");

        // Assert
        result.ShouldBeFalse();
    }

    [Fact]
    public void Accepts_FunctionReturnsTrue_AcceptsTheMember()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add(name => name.StartsWith("order", StringComparison.Ordinal));

        // Act
        var result = sut.Accepts("orderId");

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public void Accepts_FunctionReturnsFalse_DoesNotAcceptTheMember()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add(name => name.StartsWith("order", StringComparison.Ordinal));

        // Act
        var result = sut.Accepts("balance");

        // Assert
        result.ShouldBeFalse();
    }

    [Fact]
    public void Accepts_Function_ReceivesTheNameAsSpelled()
    {
        // Arrange
        var names = new List<string>();
        var sut = new BodyMetadataFilter();
        sut.Add(name =>
        {
            names.Add(name);
            return false;
        });

        // Act
        sut.Accepts("OrderId");

        // Assert
        names.ShouldBe(["OrderId"]);
    }

    // A member is kept when any entry accepts it, whatever the order of the entries.
    [Theory]
    [InlineData("orderId", true)]
    [InlineData("x-debug", true)]
    [InlineData("balance", false)]
    public void Accepts_NamesAndFunctions_AcceptsWhatAnyEntryAccepts(string memberName, bool expected)
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add(name => name.StartsWith("x-", StringComparison.Ordinal));
        sut.Add("orderId");

        // Act
        var result = sut.Accepts(memberName);

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void Accepts_FunctionThatAcceptsEverything_AcceptsAnyMember()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add(_ => true);

        // Act
        var result = sut.Accepts("exception");

        // Assert
        result.ShouldBeTrue();
    }

    // A name that matches needs no function.
    [Fact]
    public void Accepts_NameMatches_DoesNotAskTheFunctions()
    {
        // Arrange
        var calls = 0;
        var sut = new BodyMetadataFilter();
        sut.Add("orderId");
        sut.Add(_ =>
        {
            calls++;
            return false;
        });

        // Act
        var result = sut.Accepts("orderId");

        // Assert
        result.ShouldBeTrue();
        calls.ShouldBe(0);
    }

    [Fact]
    public void Accepts_FunctionThrows_ThrowsTheException()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add(_ => throw new InvalidOperationException("The function failed."));

        // Act
        var exception = Record.Exception(() => sut.Accepts("orderId"));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>().Message.ShouldBe("The function failed.");
    }

    #endregion

    #region Add (names)

    [Fact]
    public void Add_NamesAsAList_AddsThem()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        var names = new List<string> { "orderId", "balance" };

        // Act
        sut.Add(names);
        names.Clear();

        // Assert
        sut.Accepts("orderId").ShouldBeTrue();
        sut.Accepts("balance").ShouldBeTrue();
    }

    [Fact]
    public void Add_NamesAsASequence_EnumeratesItOnce()
    {
        // Arrange
        var enumerations = 0;
        var sut = new BodyMetadataFilter();

        // Act
        sut.Add(Names());

        // Assert
        enumerations.ShouldBe(1);
        sut.Accepts("orderId").ShouldBeTrue();

        IEnumerable<string> Names()
        {
            enumerations++;
            yield return "orderId";
        }
    }

    [Fact]
    public void Add_NameAddedTwice_KeepsIt()
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        sut.Add("orderId");
        sut.Add("ORDERID", "orderId");

        // Assert
        sut.Accepts("orderId").ShouldBeTrue();
    }

    [Fact]
    public void Add_NullNames_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        var exception = Record.Exception(() => sut.Add((IEnumerable<string>)null!));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("memberNames");
    }

    // E.g., a list of names from the settings of the application that is empty.
    [Fact]
    public void Add_NoName_AddsNothing()
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        var exception = Record.Exception(() => sut.Add(Array.Empty<string>()));

        // Assert
        exception.ShouldBeNull();
        sut.Accepts("orderId").ShouldBeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" orderId")]
    [InlineData("orderId ")]
    public void Add_NameThatIsNotAKey_ThrowsArgumentException(string? memberName)
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        var exception = Record.Exception(() => sut.Add(memberName!));

        // Assert
        exception.ShouldBeOfType<ArgumentException>().ParamName.ShouldBe("memberNames");
    }

    // The names are validated and added one by one, so the sequence is read once.
    [Fact]
    public void Add_InvalidNameAfterAValidOne_KeepsTheValidOne()
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        var exception = Record.Exception(() => sut.Add("balance", "title", "accounts"));

        // Assert
        exception.ShouldBeOfType<ArgumentException>().ParamName.ShouldBe("memberNames");
        sut.Accepts("balance").ShouldBeTrue();
        sut.Accepts("accounts").ShouldBeFalse();
    }

    // A standard member is a field of the error, never metadata (the core reserves the names in any case).
    [Theory]
    [InlineData("type")]
    [InlineData("Title")]
    [InlineData("status")]
    [InlineData("DETAIL")]
    [InlineData("instance")]
    [InlineData("errors")]
    [InlineData("detailTemplated")]
    public void Add_StandardMember_ThrowsArgumentException(string memberName)
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        var exception = Record.Exception(() => sut.Add(memberName));

        // Assert
        exception.ShouldBeOfType<ArgumentException>().ParamName.ShouldBe("memberNames");
    }

    // What the package stores is in items of their own types, and it reads traceId and the retry hint whatever is added, so these names
    // need no rule (#138).
    [Theory]
    [InlineData("traceId")]
    [InlineData("retryable")]
    [InlineData("retryAfter")]
    [InlineData("retryAfterSeconds")]
    [InlineData("httpStatusCode")]
    [InlineData("exceptionType")]
    [InlineData("exceptionMessage")]
    [InlineData("httpRequestError")]
    [InlineData("problemStatusCode")]
    public void Add_NameThatIsNotAStandardMember_AddsIt(string memberName)
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        sut.Add(memberName);

        // Assert
        sut.Accepts(memberName).ShouldBeTrue();
    }

    [Fact]
    public void Add_NamesOnAReadOnlyFilter_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.Add("orderId"));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.Accepts("orderId").ShouldBeFalse();
    }

    #endregion

    #region Add (function)

    [Fact]
    public void Add_NullFunction_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        var exception = Record.Exception(() => sut.Add((Func<string, bool>)null!));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("predicate");
    }

    [Fact]
    public void Add_FunctionOnAReadOnlyFilter_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.Add(_ => true));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.Accepts("orderId").ShouldBeFalse();
    }

    #endregion

    #region Add (type)

    [Theory]
    [InlineData("scores")]
    [InlineData("SCORES")]
    public void AddOfT_Name_ReadsTheValueAsTheType(string memberName)
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        sut.Add<int[]>("scores");

        // Assert
        ReadValue(sut, memberName, "[1,2]").ShouldBe(new[] { 1, 2 });
    }

    [Fact]
    public void AddOfT_OtherName_HasNoReader()
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        sut.Add<int[]>("scores");

        // Assert
        sut.FindValueReader("balance").ShouldBeNull();
    }

    // The default value of the type (0) would look like a value that the response had sent.
    [Theory]
    [InlineData("\"many\"")]
    [InlineData("null")]
    [InlineData("{}")]
    public void AddOfT_ValueOfAnotherTypeForAValueType_IsNotRead(string json)
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        sut.Add<int>("count");

        // Assert
        ReadValue(sut, "count", json).ShouldBeNull();
    }

    [Fact]
    public void AddOfT_NameAddedWithATypeAlready_ThrowsArgumentException()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add<int>("count");

        // Act
        var exception = Record.Exception(() => sut.Add<string>("COUNT"));

        // Assert
        var argumentException = exception.ShouldBeOfType<ArgumentException>();
        argumentException.ParamName.ShouldBe("memberName");
        argumentException.Message.ShouldContain("‘COUNT’");
        ReadValue(sut, "count", "3").ShouldBe(3);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" count")]
    [InlineData("count ")]
    [InlineData("type")]
    [InlineData("Errors")]
    public void AddOfT_NameThatIsNotValid_ThrowsArgumentException(string? memberName)
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        var exception = Record.Exception(() => sut.Add<int>(memberName!));

        // Assert
        exception.ShouldBeOfType<ArgumentException>().ParamName.ShouldBe("memberName");
    }

    [Fact]
    public void AddOfT_ReadOnlyFilter_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.Add<int>("count"));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.FindValueReader("count").ShouldBeNull();
    }

    #endregion

    #region Clear

    [Fact]
    public void Clear_NameTypeAndFunction_RemovesAll()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add("orderId");
        sut.Add<int[]>("scores");
        sut.Add(_ => true);

        // Act
        sut.Clear();

        // Assert
        sut.Accepts("orderId").ShouldBeFalse();
        sut.Accepts("scores").ShouldBeFalse();
        sut.FindValueReader("scores").ShouldBeNull();
    }

    [Fact]
    public void Clear_ReadOnlyFilter_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add("orderId");
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(sut.Clear);

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.Accepts("orderId").ShouldBeTrue();
    }

    #endregion

    #region MakeReadOnly

    [Fact]
    public void MakeReadOnly_CalledTwice_KeepsTheEntries()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add("orderId");

        // Act
        sut.MakeReadOnly();
        sut.MakeReadOnly();

        // Assert
        sut.Accepts("orderId").ShouldBeTrue();
    }

    #endregion

    #region Remove

    [Theory]
    [InlineData("orderId")]
    [InlineData("ORDERID")]
    public void Remove_NameInAnyCase_RemovesItAndReturnsTrue(string memberName)
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add("orderId", "balance");

        // Act
        var result = sut.Remove(memberName);

        // Assert
        result.ShouldBeTrue();
        sut.Accepts("orderId").ShouldBeFalse();
        sut.Accepts("balance").ShouldBeTrue();
    }

    [Fact]
    public void Remove_NameWithAType_RemovesItAndReturnsTrue()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add<int[]>("scores");

        // Act
        var result = sut.Remove("SCORES");

        // Assert
        result.ShouldBeTrue();
        sut.FindValueReader("scores").ShouldBeNull();
    }

    // Both entries accept the member, so removing one would leave it in the metadata.
    [Fact]
    public void Remove_NameAddedWithAndWithoutAType_RemovesBoth()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add("scores");
        sut.Add<int[]>("scores");

        // Act
        var result = sut.Remove("scores");

        // Assert
        result.ShouldBeTrue();
        sut.Accepts("scores").ShouldBeFalse();
        sut.FindValueReader("scores").ShouldBeNull();
    }

    // A function has no name, so only Clear removes it.
    [Fact]
    public void Remove_NameThatAFunctionAcceptsToo_IsStillAccepted()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add("orderId");
        sut.Add(name => name.StartsWith("order", StringComparison.Ordinal));

        // Act
        var result = sut.Remove("orderId");

        // Assert
        result.ShouldBeTrue();
        sut.Accepts("orderId").ShouldBeTrue();
    }

    [Theory]
    [InlineData("balance")]
    [InlineData("traceId")]
    [InlineData("")]
    public void Remove_NameThatIsNotThere_ReturnsFalse(string memberName)
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add("orderId");

        // Act
        var result = sut.Remove(memberName);

        // Assert
        result.ShouldBeFalse();
        sut.Accepts("orderId").ShouldBeTrue();
    }

    [Fact]
    public void Remove_ThenAddOfT_ChangesTheType()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add<string>("scores");

        // Act
        sut.Remove("scores");
        sut.Add<int[]>("scores");

        // Assert
        ReadValue(sut, "scores", "[1,2]").ShouldBe(new[] { 1, 2 });
    }

    [Fact]
    public void Remove_NullName_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        var exception = Record.Exception(() => sut.Remove(null!));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("memberName");
    }

    [Fact]
    public void Remove_ReadOnlyFilter_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new BodyMetadataFilter();
        sut.Add("orderId");
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.Remove("orderId"));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.Accepts("orderId").ShouldBeTrue();
    }

    #endregion

    #region helper methods

    private static object? ReadValue(BodyMetadataFilter filter, string memberName, string json)
    {
        using var document = JsonDocument.Parse(json);
        var readValue = filter.FindValueReader(memberName);
        readValue.ShouldNotBeNull();

        return readValue(document.RootElement, JsonSerializerOptions.Web);
    }

    #endregion
}
