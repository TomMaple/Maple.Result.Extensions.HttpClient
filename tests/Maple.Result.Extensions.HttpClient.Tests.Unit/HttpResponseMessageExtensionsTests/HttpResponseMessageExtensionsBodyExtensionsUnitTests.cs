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
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;
using Maple.Results.Extensions.Resilience.Abstractions;
using System.Net;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.HttpResponseMessageExtensionsTests;

/// <summary>
/// What a member of problem details that is not a standard one becomes (#138): an extension item, a raw member of the error, a typed value of
/// the metadata, or nothing.
/// </summary>
public sealed class HttpResponseMessageExtensionsBodyExtensionsUnitTests
{
    #region consts

    private const string QuotaBody = """{"quota":{"limit":100,"remaining":0}}""";

    #endregion

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region ExtensionsFromBody

    [Fact]
    public async Task ToResultAsync_PublicItem_IsReadFromTheMemberWithItsName()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<Quota>();

        // Act
        var error = await ReadErrorAsync(QuotaBody, options);

        // Assert
        error.Extensions.ShouldContain(new Quota(100, 0));
        error.Extensions.RawMembers.ShouldBeEmpty();
        error.GetMetadata().ShouldBeEmpty();
    }

    // The names are compared as those of the raw members of the core.
    [Fact]
    public async Task ToResultAsync_PublicItemAndAMemberInAnotherCase_IsRead()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<Quota>();

        // Act
        var error = await ReadErrorAsync("""{"Quota":{"limit":100,"remaining":0}}""", options);

        // Assert
        error.Extensions.ShouldContain(new Quota(100, 0));
        error.Extensions.RawMembers.ShouldBeEmpty();
    }

    [Fact]
    public async Task ToResultAsync_PublicItemWithANameOfTheOptions_IsDeserializedFromThatMember()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<Quota>("usage");

        // Act
        var error = await ReadErrorAsync("""{"usage":{"limit":100,"remaining":0}}""", options);

        // Assert
        error.Extensions.ShouldContain(new Quota(100, 0));
        error.Extensions.RawMembers.ShouldBeEmpty();
    }

    [Fact]
    public async Task ToResultAsync_InternalItemWithAName_IsDeserialized()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<BillingPlan>("plan");

        // Act
        var error = await ReadErrorAsync("""{"plan":{"name":"basic"}}""", options);

        // Assert
        error.TryGet<BillingPlan>(out var plan).ShouldBeTrue();
        plan.ShouldBe(new BillingPlan("basic"));
        error.Extensions.RawMembers.ShouldBeEmpty();
    }

    [Fact]
    public async Task ToResultAsync_FunctionOfTheOptions_MapsTheMember()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add("plan", element => new BillingPlan(element.GetString()));

        // Act
        var error = await ReadErrorAsync("""{"plan":"basic"}""", options);

        // Assert
        error.TryGet<BillingPlan>(out var plan).ShouldBeTrue();
        plan.ShouldBe(new BillingPlan("basic"));
        error.Extensions.RawMembers.ShouldBeEmpty();
    }

    // An item may keep the element, so it has to be valid after the body was read.
    [Fact]
    public async Task ToResultAsync_FunctionThatKeepsTheElement_CanReadItLater()
    {
        // Arrange
        JsonElement? kept = null;
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add("plan", element =>
        {
            kept = element;
            return new BillingPlan("basic");
        });

        // Act
        await ReadErrorAsync("""{"plan":{"name":"basic"}}""", options);

        // Assert
        kept.ShouldNotBeNull();
        kept.Value.GetProperty("name").GetString().ShouldBe("basic");
    }

    // A value of a response never throws: the application still finds it as it was sent, and no other option has to accept it.
    [Theory]
    [InlineData("""{"quota":"none"}""")]
    [InlineData("""{"quota":null}""")]
    [InlineData("""{"quota":{"limit":100}}""")]
    public async Task ToResultAsync_PublicItemThatCannotBeRead_StaysARawMember(string body)
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<Quota>();

        // Act
        var error = await ReadErrorAsync(body, options);

        // Assert
        error.Has<Quota>().ShouldBeFalse();
        error.Extensions.RawMembers.Keys.ShouldBe(["quota"]);
    }

    [Theory]
    [InlineData("""{"plan":"basic"}""")]
    [InlineData("""{"plan":null}""")]
    public async Task ToResultAsync_ItemThatCannotBeDeserialized_StaysARawMember(string body)
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<BillingPlan>("plan");

        // Act
        var error = await ReadErrorAsync(body, options);

        // Assert
        error.Has<BillingPlan>().ShouldBeFalse();
        error.Extensions.RawMembers.Keys.ShouldBe(["plan"]);
    }

    [Fact]
    public async Task ToResultAsync_FunctionThatReturnsNull_KeepsTheRawMember()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<BillingPlan>("plan", _ => null);

        // Act
        var error = await ReadErrorAsync("""{"plan":"basic"}""", options);

        // Assert
        error.Has<BillingPlan>().ShouldBeFalse();
        error.Extensions.RawMembers["plan"].ShouldBe("basic");
    }

    [Fact]
    public async Task ToResultAsync_FunctionThatThrows_ThrowsTheException()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<BillingPlan>("plan", _ => throw new InvalidOperationException("The function failed."));

        // Act
        var exception = await Record.ExceptionAsync(() => ReadErrorAsync("""{"plan":"basic"}""", options));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>().Message.ShouldBe("The function failed.");
    }

    [Fact]
    public async Task ToResultAsync_MemberThatBothOptionsAccept_BecomesTheItemOnly()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<Quota>();
        options.MetadataFromBody.Add(_ => true);

        // Act
        var error = await ReadErrorAsync("""{"quota":{"limit":100,"remaining":0},"orderId":7}""", options);

        // Assert
        error.Extensions.ShouldContain(new Quota(100, 0));
        error.GetMetadata().Keys.ShouldBe(["orderId"]);
    }

    // Both can read the value, so only their order decides.
    [Fact]
    public async Task ToResultAsync_ItemAndMetadataTypeForOneMember_BecomesTheItemOnly()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add<Dictionary<string, int>>("quota");
        options.ExtensionsFromBody.Add<Quota>();

        // Act
        var error = await ReadErrorAsync(QuotaBody, options);

        // Assert
        error.Extensions.ShouldContain(new Quota(100, 0));
        error.Extensions.RawMembers.ShouldBeEmpty();
        error.GetMetadata().ShouldBeEmpty();
    }

    // The type of the metadata is no second choice: what a member becomes would then depend on what the other service sent.
    [Fact]
    public async Task ToResultAsync_ItemThatCannotBeReadAndMetadataTypeForOneMember_StaysARawMember()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<BillingPlan>("address", _ => null);
        options.MetadataFromBody.Add<Address>("address");

        // Act
        var error = await ReadErrorAsync("""{"address":{"city":"Kraków"}}""", options);

        // Assert
        error.Has<BillingPlan>().ShouldBeFalse();
        error.Extensions.RawMembers.Keys.ShouldBe(["address"]);
        error.TryGetMetadata<Address>("address", out _).ShouldBeFalse();
    }

    // The last of the members with a name counts, as for the standard members.
    [Fact]
    public async Task ToResultAsync_RepeatedMember_ReadsTheLastOne()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<BillingPlan>("plan");

        // Act
        var error = await ReadErrorAsync("""{"plan":"none","Plan":{"name":"basic"}}""", options);

        // Assert
        error.TryGet<BillingPlan>(out var plan).ShouldBeTrue();
        plan.ShouldBe(new BillingPlan("basic"));
        error.Extensions.RawMembers.ShouldBeEmpty();
    }

    [Fact]
    public async Task ToResultAsync_TextOfAnItemLongerThanTheLimit_IsCut()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { MaxErrorTextLength = 3 };
        options.ExtensionsFromBody.Add<BillingPlan>("plan");

        // Act
        var error = await ReadErrorAsync("""{"plan":{"name":"basic"}}""", options);

        // Assert
        error.TryGet<BillingPlan>(out var plan).ShouldBeTrue();
        plan.ShouldBe(new BillingPlan("bas"));
    }

    // A body that the caller reads as a type of its own is not read as problem details.
    [Fact]
    public async Task ToResultAsync_FunctionOfTheCaller_DoesNotReadTheItems()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, QuotaBody);
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<Quota>();

        // Act
        var result = await response.ToResultAsync<object>((_, _, builder) => builder.WithDetail("Mapped."), options, CancellationToken);

        // Assert
        result.Error.ShouldNotBeNull();
        result.Error.Has<Quota>().ShouldBeFalse();
    }

    #endregion

    #region MetadataFromBody (names and functions)

    // The core reads an item from the raw member with its name, so a name is enough for a public item.
    [Fact]
    public async Task ToResultAsync_MemberAcceptedByItsName_IsARawMemberThatAnItemIsReadFrom()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add("quota");

        // Act
        var error = await ReadErrorAsync(QuotaBody, options);

        // Assert
        error.Extensions.RawMembers.Keys.ShouldBe(["quota"]);
        error.TryGet<Quota>(out var quota).ShouldBeTrue();
        quota.ShouldBe(new Quota(100, 0));
        error.GetMetadata().Keys.ShouldBe(["quota"]);
    }

    [Theory]
    [InlineData("{\"value\":{\"id\":7}}")]
    [InlineData("{\"value\":[7]}")]
    public async Task ToResultAsync_ObjectOrArray_IsAJsonElement(string body)
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add("value");

        // Act
        var error = await ReadErrorAsync(body, options);

        // Assert
        var element = error.Extensions.RawMembers["value"].ShouldBeOfType<JsonElement>();
        body.ShouldContain(element.GetRawText());
    }

    // The limit holds at any depth; a value without a longer text is kept as it was sent.
    [Fact]
    public async Task ToResultAsync_LongTextsInAnObject_AreCut()
    {
        // Arrange
        const string Body = """{"value":{"longNameOfAMember":["abcdef",1.50,null,true,{"b":"abc"}]}}""";
        var options = new MapleResultHttpClientOptions { MaxErrorTextLength = 3 };
        options.MetadataFromBody.Add("value");

        // Act
        var error = await ReadErrorAsync(Body, options);

        // Assert
        var element = error.Extensions.RawMembers["value"].ShouldBeOfType<JsonElement>();
        element.GetRawText().ShouldBe("""{"longNameOfAMember":["abc",1.50,null,true,{"b":"abc"}]}""");
    }

    // The core has the header values in its metadata item, which hides the raw members that are added after it.
    [Fact]
    public async Task ToResultAsync_MemberAndAHeader_AreBothInTheMetadata()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, """{"traceId":"abc","orderId":7}""");
        response.Headers.Add("X-Request-ID", "r-1");
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add("orderId");
        options.MetadataFromHeaders.Add("requestId", "X-Request-ID");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetMetadata().Keys.ShouldBe(["traceId", "orderId", "requestId"], ignoreOrder: true);
    }

    // An internal identifier can be removed before the error is logged or passed on (TomMaple/Maple.Result#421).
    [Fact]
    public async Task ToResultAsync_ConfigureErrorThatRemovesAMember_RemovesItFromTheError()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions { ConfigureError = (_, builder) => builder.WithoutMetadata("orderId") };
        options.MetadataFromBody.Add("orderId");

        // Act
        var error = await ReadErrorAsync("""{"orderId":7}""", options);

        // Assert
        error.GetMetadata().ShouldBeEmpty();
        error.Extensions.RawMembers.ShouldBeEmpty();
    }

    #endregion

    #region MetadataFromBody (types)

    [Fact]
    public async Task ToResultAsync_MemberWithAType_IsAValueOfTheMetadata()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add<Address>("address");

        // Act
        var error = await ReadErrorAsync("""{"traceId":"abc","address":{"city":"Kraków"}}""", options);

        // Assert
        error.TryGetMetadata<Address>("address", out var address).ShouldBeTrue();
        address.ShouldBe(new Address("Kraków"));
        error.TryGetMetadata<string>("traceId", out var traceId).ShouldBeTrue();
        traceId.ShouldBe("abc");
        error.Extensions.RawMembers.Keys.ShouldBe(["traceId"]);
    }

    // The typed value is not hidden by, and does not hide, a member that comes after it in the body.
    [Fact]
    public async Task ToResultAsync_MemberWithATypeBeforeAnotherMember_KeepsBoth()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add<Address>("address");

        // Act
        var error = await ReadErrorAsync("""{"address":{"city":"Kraków"},"traceId":"abc"}""", options);

        // Assert
        error.GetMetadata().Keys.ShouldBe(["traceId", "address"], ignoreOrder: true);
    }

    [Fact]
    public async Task ToResultAsync_MemberWithATypeThatIsAcceptedByItsNameToo_IsATypedValue()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add(_ => true);
        options.MetadataFromBody.Add<Address>("address");

        // Act
        var error = await ReadErrorAsync("""{"address":{"city":"Kraków"}}""", options);

        // Assert
        error.GetMetadata()["address"].ShouldBe(new Address("Kraków"));
        error.Extensions.RawMembers.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("""{"address":"Kraków"}""")]
    [InlineData("""{"address":null}""")]
    public async Task ToResultAsync_MemberThatIsNotOfItsType_StaysARawMember(string body)
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add<Address>("address");

        // Act
        var error = await ReadErrorAsync(body, options);

        // Assert
        error.TryGetMetadata<Address>("address", out _).ShouldBeFalse();
        error.Extensions.RawMembers.Keys.ShouldBe(["address"]);
    }

    #endregion

    #region removed entries

    // traceId is not an entry, so it is always kept.
    [Fact]
    public async Task ToResultAsync_MetadataCleared_KeepsOnlyTheTraceId()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add(_ => true);
        options.MetadataFromBody.Clear();

        // Act
        var error = await ReadErrorAsync("""{"traceId":"abc","orderId":7}""", options);

        // Assert
        error.GetMetadata().Keys.ShouldBe(["traceId"]);
    }

    // A member that is no item any more is asked for as any other.
    [Fact]
    public async Task ToResultAsync_ItemRemovedAndTheMemberAccepted_IsMetadata()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<BillingPlan>("plan");
        options.ExtensionsFromBody.Remove("plan");
        options.MetadataFromBody.Add("plan");

        // Act
        var error = await ReadErrorAsync("""{"plan":"basic"}""", options);

        // Assert
        error.Has<BillingPlan>().ShouldBeFalse();
        error.GetMetadata().Keys.ShouldBe(["plan"]);
    }

    #endregion

    #region the retry hint

    // The package reads the hint itself, before the options are asked.
    [Theory]
    [InlineData(HttpStatusCode.TemporaryRedirect)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task ToResultAsync_RetryHintAndEveryOption_IsReadAsItsItems(HttpStatusCode statusCode)
    {
        // Arrange
        const string Body = """{"retryAfter":{"seconds":5},"Retryable":true}""";
        using var response = ResponseFactory.CreateProblemDetails(statusCode, Body);
        var options = CreateOptionsThatAcceptTheHint();

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.ShouldHaveItem<RetryAfter>().Delay.ShouldBe(TimeSpan.FromSeconds(5));
        error.ShouldHaveItem<Retryable>().IsRetryable.ShouldBeTrue();
        error.Extensions.RawMembers.ShouldBeEmpty();
        error.GetMetadata().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ToResultAsync_RetryHintThatCannotBeRead_IsTreatedAsAnyOtherMember(bool isAccepted)
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.InternalServerError, """{"retryAfter":"soon","retryable":"yes"}""");
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add(_ => isAccepted);

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        var expected = isAccepted
            ? new[] { "retryAfter", "retryable" }
            : [];

        error.Extensions.RawMembers.Keys.ShouldBe(expected, ignoreOrder: true);
        error.IsRetryable().ShouldBeFalse();
    }

    // Before 3.0, these names were the hint.
    [Fact]
    public async Task ToResultAsync_FormerNamesOfTheHint_AreOrdinaryMembers()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.InternalServerError, """{"retryAfterSeconds":5}""");
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add("retryAfterSeconds");

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.GetMetadata().Keys.ShouldBe(["retryAfterSeconds"]);
        error.IsRetryable().ShouldBeFalse();
    }

    // The way to opt out of the hint.
    [Fact]
    public async Task ToResultAsync_ConfigureErrorThatRemovesTheHint_LeavesNoHint()
    {
        // Arrange
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.InternalServerError, """{"retryAfter":{"seconds":5}}""");
        var options = new MapleResultHttpClientOptions { ConfigureError = (_, builder) => builder.Remove<RetryAfter>() };

        // Act
        var error = await ReadErrorAsync(response, options);

        // Assert
        error.Has<RetryAfter>().ShouldBeFalse();
        error.IsRetryable().ShouldBeFalse();
    }

    #endregion

    #region helper methods

    /// <summary>
    /// Options that name the members of the retry hint, and accept every other member.
    /// </summary>
    private static MapleResultHttpClientOptions CreateOptionsThatAcceptTheHint()
    {
        var options = new MapleResultHttpClientOptions();
        options.ExtensionsFromBody.Add<RetryAfter>();
        options.MetadataFromBody.Add(_ => true);
        options.MetadataFromBody.Add<bool>("retryable");

        return options;
    }

    private static async Task<Error> ReadErrorAsync(string body, MapleResultHttpClientOptions options)
    {
        using var response = ResponseFactory.CreateProblemDetails(HttpStatusCode.Forbidden, body);
        return await ReadErrorAsync(response, options);
    }

    private static async Task<Error> ReadErrorAsync(HttpResponseMessage response, MapleResultHttpClientOptions options)
    {
        var result = await response.ToResultAsync(options, CancellationToken);
        result.Error.ShouldNotBeNull();

        return result.Error;
    }

    #endregion

    #region nested types

    private sealed record Address(string City);

    #endregion
}
