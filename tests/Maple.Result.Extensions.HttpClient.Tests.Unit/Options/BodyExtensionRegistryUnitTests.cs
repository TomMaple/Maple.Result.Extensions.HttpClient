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
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.Options;

/// <summary>
/// The members of a problem details body that are read as extension items (#138): a mistake in the configuration is found when an item is
/// added, not when a response is mapped. What is read is tested with <c>ToResultAsync</c>.
/// </summary>
public sealed class BodyExtensionRegistryUnitTests
{
    public static TheoryData<string> StandardMembers => ["type", "Title", "status", "DETAIL", "instance", "errors", "detailTemplated"];

    public static TheoryData<string> NamesThatAreNotValid => ["", "   ", " plan", "plan "];

    #region Add

    [Fact]
    public void Add_NullName_ThrowsArgumentException()
    {
        // Arrange
        var sut = new BodyExtensionRegistry();

        // Act
        var exception = Record.Exception(() => sut.Add<BillingPlan>(null!));

        // Assert
        exception.ShouldBeOfType<ArgumentException>().ParamName.ShouldBe("memberName");
    }

    [Theory]
    [MemberData(nameof(NamesThatAreNotValid))]
    [MemberData(nameof(StandardMembers))]
    public void Add_NameThatIsNotAnExtensionMember_ThrowsArgumentException(string memberName)
    {
        // Arrange
        var sut = new BodyExtensionRegistry();

        // Act
        var exception = Record.Exception(() => sut.Add<BillingPlan>(memberName));

        // Assert
        exception.ShouldBeOfType<ArgumentException>().ParamName.ShouldBe("memberName");
    }

    [Theory]
    [MemberData(nameof(NamesThatAreNotValid))]
    [MemberData(nameof(StandardMembers))]
    public void Add_FunctionAndANameThatIsNotAnExtensionMember_ThrowsArgumentException(string memberName)
    {
        // Arrange
        var sut = new BodyExtensionRegistry();

        // Act
        var exception = Record.Exception(() => sut.Add(memberName, _ => new BillingPlan("basic")));

        // Assert
        exception.ShouldBeOfType<ArgumentException>().ParamName.ShouldBe("memberName");
    }

    [Fact]
    public void Add_NullFunction_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new BodyExtensionRegistry();

        // Act
        var exception = Record.Exception(() => sut.Add<BillingPlan>("plan", null!));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("map");
    }

    // The error details are read from the standard member errors already.
    [Fact]
    public void Add_ItemOfAStandardMember_ThrowsArgumentException()
    {
        // Arrange
        var sut = new BodyExtensionRegistry();

        // Act
        var exception = Record.Exception(() => sut.Add<ErrorDetails>());

        // Assert
        exception.ShouldBeOfType<ArgumentException>().Message.ShouldContain("errors");
    }

    // A Metadata item hides the raw members, traceId among them, from GetMetadata().
    [Fact]
    public void Add_Metadata_ThrowsArgumentException()
    {
        // Arrange
        var sut = new BodyExtensionRegistry();

        // Act
        var exceptions = new[]
        {
            Record.Exception(() => sut.Add<Metadata>()),
            Record.Exception(() => sut.Add<Metadata>("values")),
            Record.Exception(() => sut.Add("values", _ => Metadata.Empty))
        };

        // Assert
        exceptions.ShouldAllBe(exception => exception is ArgumentException
            && exception.Message.Contains("MetadataFromBody"));
    }

    [Fact]
    public void Add_NameThatIsAddedAlready_ThrowsArgumentException()
    {
        // Arrange
        var sut = new BodyExtensionRegistry();
        sut.Add<Quota>();

        // Act
        var exception = Record.Exception(() => sut.Add<BillingPlan>("QUOTA"));

        // Assert
        exception.ShouldBeOfType<ArgumentException>().ParamName.ShouldBe("memberName");
    }

    [Fact]
    public void Add_ReadOnlyRegistry_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new BodyExtensionRegistry();
        sut.MakeReadOnly();

        // Act
        var exceptions = new[]
        {
            Record.Exception(() => sut.Add<Quota>()),
            Record.Exception(() => sut.Add<BillingPlan>("plan")),
            Record.Exception(() => sut.Add("plan", _ => new BillingPlan("basic")))
        };

        // Assert
        exceptions.ShouldAllBe(exception => exception is InvalidOperationException);
    }

    #endregion

    #region Clear

    [Fact]
    public void Clear_SeveralItems_RemovesAll()
    {
        // Arrange
        var sut = new BodyExtensionRegistry();
        sut.Add<Quota>();
        sut.Add<BillingPlan>("plan");

        // Act
        sut.Clear();

        // Assert
        sut.FindReader("quota").ShouldBeNull();
        sut.FindReader("plan").ShouldBeNull();
    }

    [Fact]
    public void Clear_ReadOnlyRegistry_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new BodyExtensionRegistry();
        sut.Add<Quota>();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(sut.Clear);

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.FindReader("quota").ShouldNotBeNull();
    }

    #endregion

    #region Remove

    [Theory]
    [InlineData("quota")]
    [InlineData("QUOTA")]
    public void Remove_NameInAnyCase_RemovesTheItemAndReturnsTrue(string memberName)
    {
        // Arrange
        var sut = new BodyExtensionRegistry();
        sut.Add<Quota>();
        sut.Add<BillingPlan>("plan");

        // Act
        var result = sut.Remove(memberName);

        // Assert
        result.ShouldBeTrue();
        sut.FindReader("quota").ShouldBeNull();
        sut.FindReader("plan").ShouldNotBeNull();
    }

    [Theory]
    [InlineData("plan")]
    [InlineData("title")]
    [InlineData("")]
    public void Remove_NameThatIsNotThere_ReturnsFalse(string memberName)
    {
        // Arrange
        var sut = new BodyExtensionRegistry();
        sut.Add<Quota>();

        // Act
        var result = sut.Remove(memberName);

        // Assert
        result.ShouldBeFalse();
        sut.FindReader("quota").ShouldNotBeNull();
    }

    [Fact]
    public void Remove_ThenAdd_TakesTheNameAgain()
    {
        // Arrange
        var sut = new BodyExtensionRegistry();
        sut.Add<Quota>();

        // Act
        sut.Remove("quota");
        var exception = Record.Exception(() => sut.Add<BillingPlan>("quota"));

        // Assert
        exception.ShouldBeNull();
        sut.FindReader("quota").ShouldNotBeNull();
    }

    [Fact]
    public void Remove_NullName_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new BodyExtensionRegistry();

        // Act
        var exception = Record.Exception(() => sut.Remove(null!));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("memberName");
    }

    [Fact]
    public void Remove_ReadOnlyRegistry_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new BodyExtensionRegistry();
        sut.Add<Quota>();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.Remove("quota"));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.FindReader("quota").ShouldNotBeNull();
    }

    #endregion
}
