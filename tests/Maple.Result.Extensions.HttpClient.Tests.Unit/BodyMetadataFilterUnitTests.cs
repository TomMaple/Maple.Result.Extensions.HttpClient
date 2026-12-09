// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.HttpClient.Tests.Unit;

/// <summary>
/// The names and the functions that accept the members of a problem details body for the metadata of its error (#55): a mistake in the
/// configuration is found when an entry is added, not when a response is mapped.
/// </summary>
public class BodyMetadataFilterUnitTests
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

    // traceId and the retry hint are read by the package itself; the keys of this package describe the call of this client.
    [Theory]
    [InlineData("traceId")]
    [InlineData("TraceId")]
    [InlineData("retryable")]
    [InlineData("retryAfterSeconds")]
    [InlineData("RetryAfterDate")]
    [InlineData("httpStatusCode")]
    [InlineData("exceptionType")]
    [InlineData("EXCEPTIONMESSAGE")]
    [InlineData("httpRequestError")]
    [InlineData("ProblemStatusCode")]
    public void Add_KeyThatThePackageReadsOrNeverReads_ThrowsArgumentException(string memberName)
    {
        // Arrange
        var sut = new BodyMetadataFilter();

        // Act
        var exception = Record.Exception(() => sut.Add(memberName));

        // Assert
        exception.ShouldBeOfType<ArgumentException>().ParamName.ShouldBe("memberNames");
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
}
