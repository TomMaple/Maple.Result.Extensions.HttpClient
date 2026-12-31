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
using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.Options;

public sealed class MapleResultHttpClientOptionsUnitTests
{
    #region constructor

    [Fact]
    public void Ctor_NoArguments_HasTheDefaultSettings()
    {
        // Act
        var sut = new MapleResultHttpClientOptions();

        // Assert
        sut.JsonSerializerOptions.ShouldBeSameAs(JsonSerializerOptions.Web);
        sut.MapBaseUri.ShouldBeNull();
        sut.MapStatus.ShouldBeNull();
        sut.ErrorKeyNamingPolicy.ShouldBeNull();
        sut.ConfigureError.ShouldBeNull();
        sut.TimeProvider.ShouldBeNull();
        sut.MetadataFromHeaders.ShouldBeEmpty();
        sut.MaxHeaderMetadataLength.ShouldBe(1024);
        sut.IncludeExceptionMessage.ShouldBeFalse();
        sut.MaxErrorTextLength.ShouldBe(2048);
        sut.MaxErrorContentSize.ShouldBe(1024 * 1024);
        sut.MaxErrorPointersLength.ShouldBe(1024 * 1024);
        sut.MapSuccessProblemDetailsAsError.ShouldBeTrue();
        sut.MetadataFromBody.Accepts("orderId").ShouldBeFalse();
        sut.RateLimitResets.ShouldBeEmpty();
        sut.RateLimitResetStatusCodes.Count.ShouldBe(6);
    }

    #endregion

    #region ConfigureError

    [Fact]
    public void ConfigureError_Set_IsReturned()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        Action<HttpErrorContext, ErrorBuilder> configureError = (_, builder) => builder.WithMetadata("traceId", "abc");

        // Act
        sut.ConfigureError = configureError;

        // Assert
        sut.ConfigureError.ShouldBeSameAs(configureError);
    }

    [Fact]
    public void ConfigureError_SetOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.ConfigureError = (_, _) => { });

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.ConfigureError.ShouldBeNull();
    }

    #endregion

    #region Copy

    // A setting that Copy leaves out would be lost by a client that starts from the options of ConfigureHttpClientDefaults: the test
    // reads every public property, and fails for a new one that it does not set.
    [Fact]
    public void Copy_EveryProperty_HasTheValueOfTheOriginal()
    {
        // Arrange
        var sut = CreateOptionsWithEverySetting();
        sut.MakeReadOnly();
        var fresh = new MapleResultHttpClientOptions();
        var properties = typeof(MapleResultHttpClientOptions).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        // Act
        var copy = sut.Copy();

        // Assert
        foreach (var property in properties.Where(property => property.CanWrite))
        {
            property.GetValue(sut).ShouldNotBe(property.GetValue(fresh), $"The test does not set {property.Name}.");
            property.GetValue(copy).ShouldBe(property.GetValue(sut), property.Name);
        }

        properties
            .Where(property => !property.CanWrite)
            .Select(property => property.Name)
            .ShouldBe(
                [
                    nameof(MapleResultHttpClientOptions.ExtensionsFromBody),
                    nameof(MapleResultHttpClientOptions.MetadataFromBody),
                    nameof(MapleResultHttpClientOptions.MetadataFromHeaders),
                    nameof(MapleResultHttpClientOptions.RateLimitResets),
                    nameof(MapleResultHttpClientOptions.RateLimitResetStatusCodes)
                ],
                ignoreOrder: true);

        copy.MetadataFromBody.Accepts("orderId").ShouldBeTrue();
        copy.MetadataFromBody.Accepts("x-balance").ShouldBeTrue();
        copy.MetadataFromBody.Accepts("customerId").ShouldBeFalse();
        copy.ExtensionsFromBody.FindReader("quota").ShouldBeSameAs(sut.ExtensionsFromBody.FindReader("quota"));
        copy.MetadataFromBody.FindValueReader("plan").ShouldBeSameAs(sut.MetadataFromBody.FindValueReader("plan"));
        copy.MetadataFromHeaders.ShouldBe(sut.MetadataFromHeaders);
        copy.RateLimitResets.ShouldBe(sut.RateLimitResets);
        copy.RateLimitResetStatusCodes.ShouldBe(sut.RateLimitResetStatusCodes);
    }

    [Fact]
    public void Copy_ReadOnlyOptions_CanBeChanged()
    {
        // Arrange
        var sut = CreateOptionsWithEverySetting();
        sut.MakeReadOnly();
        var copy = sut.Copy();

        // Act
        var exception = Record.Exception(() =>
        {
            copy.MaxErrorTextLength = 10;
            copy.ExtensionsFromBody.Add<BillingPlan>("billingPlan");
            copy.MetadataFromBody.Add("customerId");
            copy.MetadataFromHeaders.Add("requestId", "X-Request-ID");
            copy.RateLimitResets.Add("x-ratelimit-reset-after", RateLimitResetFormat.Seconds);
            copy.RateLimitResetStatusCodes.Add(HttpStatusCode.NotImplemented);
        });

        // Assert
        exception.ShouldBeNull();
        copy.MaxErrorTextLength.ShouldBe(10);
    }

    [Fact]
    public void Copy_AddToTheCollectionsOfTheCopy_LeavesTheOriginalUnchanged()
    {
        // Arrange
        var sut = CreateOptionsWithEverySetting();
        var copy = sut.Copy();

        // Act
        copy.ExtensionsFromBody.Add<BillingPlan>("billingPlan");
        copy.MetadataFromBody.Add("customerId");
        copy.MetadataFromHeaders.Add("requestId", "X-Request-ID");
        copy.RateLimitResets.Add("x-ratelimit-reset-after", RateLimitResetFormat.Seconds);
        copy.RateLimitResetStatusCodes.Add(HttpStatusCode.NotImplemented);

        // Assert
        sut.ExtensionsFromBody.FindReader("billingPlan").ShouldBeNull();
        sut.MetadataFromBody.Accepts("customerId").ShouldBeFalse();
        sut.MetadataFromHeaders.Count.ShouldBe(1);
        sut.RateLimitResets.Count.ShouldBe(1);
        sut.RateLimitResetStatusCodes.ShouldNotContain(HttpStatusCode.NotImplemented);
    }

    #endregion

    #region Default

    [Fact]
    public void Default_ReadTwice_IsTheSameInstance()
    {
        // Act
        var first = MapleResultHttpClientOptions.Default;
        var second = MapleResultHttpClientOptions.Default;

        // Assert
        second.ShouldBeSameAs(first);
    }

    [Fact]
    public void Default_Instance_HasTheDefaultSettings()
    {
        // Act
        var sut = MapleResultHttpClientOptions.Default;

        // Assert
        sut.JsonSerializerOptions.ShouldBeSameAs(JsonSerializerOptions.Web);
        sut.MapBaseUri.ShouldBeNull();
        sut.MapStatus.ShouldBeNull();
        sut.ErrorKeyNamingPolicy.ShouldBeNull();
        sut.ConfigureError.ShouldBeNull();
        sut.TimeProvider.ShouldBeNull();
        sut.MetadataFromHeaders.ShouldBeEmpty();
        sut.MaxHeaderMetadataLength.ShouldBe(1024);
        sut.IncludeExceptionMessage.ShouldBeFalse();
        sut.MaxErrorTextLength.ShouldBe(2048);
        sut.MaxErrorContentSize.ShouldBe(1024 * 1024);
        sut.MaxErrorPointersLength.ShouldBe(1024 * 1024);
        sut.MapSuccessProblemDetailsAsError.ShouldBeTrue();
        sut.MetadataFromBody.Accepts("orderId").ShouldBeFalse();
        sut.RateLimitResets.ShouldBeEmpty();
        sut.RateLimitResetStatusCodes.Count.ShouldBe(6);
    }

    // The default instance is shared by every call without options, so it cannot be changed.
    [Fact]
    public void Default_Set_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = MapleResultHttpClientOptions.Default;

        // Act
        var exception = Record.Exception(() => sut.MapStatus = _ => ErrorCategory.Critical);

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.MapStatus.ShouldBeNull();
    }

    #endregion

    #region ErrorKeyNamingPolicy

    [Fact]
    public void ErrorKeyNamingPolicy_Set_IsReturned()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase;

        // Assert
        sut.ErrorKeyNamingPolicy.ShouldBeSameAs(JsonNamingPolicy.CamelCase);
    }

    [Fact]
    public void ErrorKeyNamingPolicy_SetOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase);

        // Assert
        var invalidOperationException = exception.ShouldBeOfType<InvalidOperationException>();
        invalidOperationException.Message.ShouldContain("read-only");
        sut.ErrorKeyNamingPolicy.ShouldBeNull();
    }

    #endregion

    #region GetDefaultCategory

    // The column "status read (default)" of the problem details format of the core.
    [Theory]
    [InlineData(400, ErrorCategory.Validation)]
    [InlineData(413, ErrorCategory.Validation)]
    [InlineData(414, ErrorCategory.Validation)]
    [InlineData(431, ErrorCategory.Validation)]
    [InlineData(401, ErrorCategory.Unauthenticated)]
    [InlineData(403, ErrorCategory.PermissionDenied)]
    [InlineData(404, ErrorCategory.NotFound)]
    [InlineData(410, ErrorCategory.NotFound)]
    [InlineData(408, ErrorCategory.Timeout)]
    [InlineData(504, ErrorCategory.Timeout)]
    [InlineData(409, ErrorCategory.Conflict)]
    [InlineData(412, ErrorCategory.Conflict)]
    [InlineData(423, ErrorCategory.Conflict)]
    [InlineData(422, ErrorCategory.Failure)]
    [InlineData(429, ErrorCategory.LimitExceeded)]
    [InlineData(500, ErrorCategory.Critical)]
    [InlineData(501, ErrorCategory.NotImplemented)]
    [InlineData(502, ErrorCategory.Unavailable)]
    [InlineData(503, ErrorCategory.Unavailable)]
    public void GetDefaultCategory_ListedStatusCode_ReturnsItsCategory(int statusCode, ErrorCategory expected)
    {
        // Act
        var result = MapleResultHttpClientOptions.GetDefaultCategory((HttpStatusCode)statusCode);

        // Assert
        result.ShouldBe(expected);
    }

    [Theory]
    [InlineData(402)]
    [InlineData(405)]
    [InlineData(406)]
    [InlineData(415)]
    [InlineData(418)]
    [InlineData(451)]
    [InlineData(499)]
    public void GetDefaultCategory_AnyOtherClientError_ReturnsFailure(int statusCode)
    {
        // Act
        var result = MapleResultHttpClientOptions.GetDefaultCategory((HttpStatusCode)statusCode);

        // Assert
        result.ShouldBe(ErrorCategory.Failure);
    }

    // A server error is never an expected error (Failure).
    [Theory]
    [InlineData(505)]
    [InlineData(507)]
    [InlineData(511)]
    [InlineData(599)]
    public void GetDefaultCategory_AnyOtherServerError_ReturnsCritical(int statusCode)
    {
        // Act
        var result = MapleResultHttpClientOptions.GetDefaultCategory((HttpStatusCode)statusCode);

        // Assert
        result.ShouldBe(ErrorCategory.Critical);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(200)]
    [InlineData(304)]
    [InlineData(399)]
    public void GetDefaultCategory_ValidCodeOutsideTheErrorClasses_ReturnsFailure(int statusCode)
    {
        // Act
        var result = MapleResultHttpClientOptions.GetDefaultCategory((HttpStatusCode)statusCode);

        // Assert
        result.ShouldBe(ErrorCategory.Failure);
    }

    // A code outside 100–599 is invalid, and a client processes it as a 5xx (RFC 9110, section 15).
    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    [InlineData(600)]
    [InlineData(999)]
    public void GetDefaultCategory_InvalidStatusCode_ReturnsCritical(int statusCode)
    {
        // Act
        var result = MapleResultHttpClientOptions.GetDefaultCategory((HttpStatusCode)statusCode);

        // Assert
        result.ShouldBe(ErrorCategory.Critical);
    }

    #endregion

    #region GetBaseUri

    [Fact]
    public void GetBaseUri_NoMapBaseUri_ReturnsTheRequestUriWithoutItsCredentials()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        var result = sut.GetBaseUri(new Uri("https://user:password@api.example.com:8443/orders/42?api_key=secret"));

        // Assert
        result.ShouldBe(new Uri("https://api.example.com:8443/orders/42"));
    }

    [Fact]
    public void GetBaseUri_MapBaseUri_ReceivesTheRequestUriWithoutItsCredentials()
    {
        // Arrange
        Uri? received = null;
        var sut = new MapleResultHttpClientOptions
        {
            MapBaseUri = uri =>
            {
                received = uri;
                return uri;
            }
        };

        // Act
        sut.GetBaseUri(new Uri("https://user:password@api.example.com:8443/orders/42?api_key=secret"));

        // Assert
        received.ShouldNotBeNull();
        received.AbsoluteUri.ShouldBe("https://api.example.com:8443/orders/42");
    }

    [Fact]
    public void GetBaseUri_MapBaseUriReturnsAUri_ReturnsThatUri()
    {
        // Arrange
        var baseUri = new Uri("https://www.example.com/probs/");
        var sut = new MapleResultHttpClientOptions { MapBaseUri = _ => baseUri };

        // Act
        var result = sut.GetBaseUri(new Uri("https://api.example.com/orders/42"));

        // Assert
        result.ShouldBeSameAs(baseUri);
    }

    [Fact]
    public void GetBaseUri_MapBaseUriReturnsNull_ReturnsNull()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions { MapBaseUri = _ => null };

        // Act
        var result = sut.GetBaseUri(new Uri("https://api.example.com/orders/42"));

        // Assert
        result.ShouldBeNull();
    }

    // The message names the function but not the URI, which can be what the function was meant to hide.
    [Fact]
    public void GetBaseUri_MapBaseUriReturnsARelativeUri_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions { MapBaseUri = _ => new Uri("/orders/secret", UriKind.Relative) };

        // Act
        var exception = Record.Exception(() => sut.GetBaseUri(new Uri("https://api.example.com/orders/42")));

        // Assert
        var invalidOperationException = exception.ShouldBeOfType<InvalidOperationException>();
        invalidOperationException.Message.ShouldContain(nameof(MapleResultHttpClientOptions.MapBaseUri));
        invalidOperationException.Message.ShouldNotContain("secret");
    }

    #endregion

    #region GetCategory

    [Fact]
    public void GetCategory_NoMapStatus_ReturnsTheCategoryOfTheDefaultMap()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        var result = sut.GetCategory(HttpStatusCode.TooManyRequests);

        // Assert
        result.ShouldBe(ErrorCategory.LimitExceeded);
    }

    [Fact]
    public void GetCategory_MapStatusReturnsACategory_ReturnsThatCategory()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions { MapStatus = _ => ErrorCategory.Conflict };

        // Act
        var result = sut.GetCategory(HttpStatusCode.TooManyRequests);

        // Assert
        result.ShouldBe(ErrorCategory.Conflict);
    }

    [Fact]
    public void GetCategory_MapStatus_ReceivesTheStatusCode()
    {
        // Arrange
        HttpStatusCode? received = null;
        var sut = new MapleResultHttpClientOptions
        {
            MapStatus = statusCode =>
            {
                received = statusCode;
                return null;
            }
        };

        // Act
        sut.GetCategory(HttpStatusCode.Gone);

        // Assert
        received.ShouldBe(HttpStatusCode.Gone);
    }

    [Fact]
    public void GetCategory_MapStatusReturnsNull_ReturnsTheCategoryOfTheDefaultMap()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions { MapStatus = _ => null };

        // Act
        var result = sut.GetCategory(HttpStatusCode.BadGateway);

        // Assert
        result.ShouldBe(ErrorCategory.Unavailable);
    }

    [Fact]
    public void GetCategory_MapStatusReturnsAnUndefinedCategory_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions { MapStatus = _ => (ErrorCategory)123 };

        // Act
        var exception = Record.Exception(() => sut.GetCategory(HttpStatusCode.BadGateway));

        // Assert
        var invalidOperationException = exception.ShouldBeOfType<InvalidOperationException>();
        invalidOperationException.Message.ShouldContain(nameof(MapleResultHttpClientOptions.MapStatus));
        invalidOperationException.Message.ShouldContain("123");
        invalidOperationException.Message.ShouldContain("502");
    }

    #endregion

    #region IncludeExceptionMessage

    [Fact]
    public void IncludeExceptionMessage_Set_IsReturned()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.IncludeExceptionMessage = true;

        // Assert
        sut.IncludeExceptionMessage.ShouldBeTrue();
    }

    [Fact]
    public void IncludeExceptionMessage_SetOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.IncludeExceptionMessage = true);

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.IncludeExceptionMessage.ShouldBeFalse();
    }

    #endregion

    #region JsonSerializerOptions

    [Fact]
    public void JsonSerializerOptions_Set_IsReturned()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        var jsonSerializerOptions = new JsonSerializerOptions();

        // Act
        sut.JsonSerializerOptions = jsonSerializerOptions;

        // Assert
        sut.JsonSerializerOptions.ShouldBeSameAs(jsonSerializerOptions);
    }

    [Fact]
    public void JsonSerializerOptions_SetNull_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        var exception = Record.Exception(() => sut.JsonSerializerOptions = null!);

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>();
        sut.JsonSerializerOptions.ShouldBeSameAs(JsonSerializerOptions.Web);
    }

    [Fact]
    public void JsonSerializerOptions_SetOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.JsonSerializerOptions = new JsonSerializerOptions());

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.JsonSerializerOptions.ShouldBeSameAs(JsonSerializerOptions.Web);
    }

    #endregion

    #region MakeReadOnly

    [Fact]
    public void MakeReadOnly_CalledTwice_DoesNotThrow()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(sut.MakeReadOnly);

        // Assert
        exception.ShouldBeNull();
    }

    [Fact]
    public void MakeReadOnly_ReadOnlyOptions_KeepTheirSettings()
    {
        // Arrange
        Func<HttpStatusCode, ErrorCategory?> mapStatus = _ => ErrorCategory.Timeout;
        Func<Uri, Uri?> mapBaseUri = _ => null;
        Action<HttpErrorContext, ErrorBuilder> configureError = (_, _) => { };
        var jsonSerializerOptions = new JsonSerializerOptions();
        var sut = new MapleResultHttpClientOptions
        {
            JsonSerializerOptions = jsonSerializerOptions,
            MapBaseUri = mapBaseUri,
            MapStatus = mapStatus,
            ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase,
            ConfigureError = configureError,
            MaxHeaderMetadataLength = 64,
            IncludeExceptionMessage = true,
            MaxErrorTextLength = 512,
            MaxErrorContentSize = 8192,
            MaxErrorPointersLength = 4096,
            MapSuccessProblemDetailsAsError = false,
            MetadataFromHeaders = { { "requestId", "X-Request-ID" } },
            RateLimitResets = { { "x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining" } },
            RateLimitResetStatusCodes = { HttpStatusCode.Conflict }
        };

        sut.MetadataFromBody.Add("orderId");

        // Act
        sut.MakeReadOnly();

        // Assert
        sut.JsonSerializerOptions.ShouldBeSameAs(jsonSerializerOptions);
        sut.MapBaseUri.ShouldBeSameAs(mapBaseUri);
        sut.MapStatus.ShouldBeSameAs(mapStatus);
        sut.ErrorKeyNamingPolicy.ShouldBeSameAs(JsonNamingPolicy.CamelCase);
        sut.ConfigureError.ShouldBeSameAs(configureError);
        sut.MaxHeaderMetadataLength.ShouldBe(64);
        sut.IncludeExceptionMessage.ShouldBeTrue();
        var entry = sut.MetadataFromHeaders.ShouldHaveSingleItem();
        entry.Key.ShouldBe("requestId");
        sut.MaxErrorTextLength.ShouldBe(512);
        sut.MaxErrorContentSize.ShouldBe(8192);
        sut.MaxErrorPointersLength.ShouldBe(4096);
        sut.MapSuccessProblemDetailsAsError.ShouldBeFalse();
        sut.MetadataFromBody.Accepts("orderId").ShouldBeTrue();
        sut.RateLimitResets.ShouldHaveSingleItem().HeaderName.ShouldBe("x-ratelimit-reset");
        sut.RateLimitResetStatusCodes.Contains(HttpStatusCode.Conflict).ShouldBeTrue();
    }

    // As the JsonSerializer does on first use: options without a resolver get the reflection-based one where reflection is enabled,
    // so that new JsonSerializerOptions { … } works as it does with JsonSerializer.Deserialize.
    [Fact]
    public void MakeReadOnly_JsonSerializerOptionsWithoutAResolver_MakesThemReadOnlyWithTheDefaultResolver()
    {
        // Arrange
        var jsonSerializerOptions = new JsonSerializerOptions();
        var sut = new MapleResultHttpClientOptions { JsonSerializerOptions = jsonSerializerOptions };

        // Act
        sut.MakeReadOnly();

        // Assert
        jsonSerializerOptions.IsReadOnly.ShouldBeTrue();
        jsonSerializerOptions.TypeInfoResolver.ShouldBeOfType<DefaultJsonTypeInfoResolver>();
    }

    [Fact]
    public void MakeReadOnly_JsonSerializerOptionsWithAResolver_KeepsTheResolver()
    {
        // Arrange
        var resolver = JsonTypeInfoResolver.Combine();
        var jsonSerializerOptions = new JsonSerializerOptions { TypeInfoResolver = resolver };
        var sut = new MapleResultHttpClientOptions { JsonSerializerOptions = jsonSerializerOptions };

        // Act
        sut.MakeReadOnly();

        // Assert
        jsonSerializerOptions.IsReadOnly.ShouldBeTrue();
        jsonSerializerOptions.TypeInfoResolver.ShouldBeSameAs(resolver);
    }

    [Fact]
    public void MakeReadOnly_ReadOnlyJsonSerializerOptions_LeavesThemUnchanged()
    {
        // Arrange
        var resolver = JsonSerializerOptions.Web.TypeInfoResolver;
        var sut = new MapleResultHttpClientOptions { JsonSerializerOptions = JsonSerializerOptions.Web };

        // Act
        sut.MakeReadOnly();

        // Assert
        JsonSerializerOptions.Web.IsReadOnly.ShouldBeTrue();
        JsonSerializerOptions.Web.TypeInfoResolver.ShouldBeSameAs(resolver);
    }

    #endregion

    #region MapBaseUri

    [Fact]
    public void MapBaseUri_Set_IsReturned()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        Func<Uri, Uri?> mapBaseUri = _ => null;

        // Act
        sut.MapBaseUri = mapBaseUri;

        // Assert
        sut.MapBaseUri.ShouldBeSameAs(mapBaseUri);
    }

    [Fact]
    public void MapBaseUri_SetOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.MapBaseUri = _ => null);

        // Assert
        var invalidOperationException = exception.ShouldBeOfType<InvalidOperationException>();
        invalidOperationException.Message.ShouldContain("read-only");
        sut.MapBaseUri.ShouldBeNull();
    }

    #endregion

    #region MapStatus

    [Fact]
    public void MapStatus_Set_IsReturned()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        Func<HttpStatusCode, ErrorCategory?> mapStatus = _ => ErrorCategory.Timeout;

        // Act
        sut.MapStatus = mapStatus;

        // Assert
        sut.MapStatus.ShouldBeSameAs(mapStatus);
    }

    [Fact]
    public void MapStatus_SetOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.MapStatus = _ => ErrorCategory.Timeout);

        // Assert
        var invalidOperationException = exception.ShouldBeOfType<InvalidOperationException>();
        invalidOperationException.Message.ShouldContain("read-only");
        sut.MapStatus.ShouldBeNull();
    }

    #endregion

    #region MapSuccessProblemDetailsAsError

    [Fact]
    public void MapSuccessProblemDetailsAsError_Set_IsReturned()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.MapSuccessProblemDetailsAsError = false;

        // Assert
        sut.MapSuccessProblemDetailsAsError.ShouldBeFalse();
    }

    [Fact]
    public void MapSuccessProblemDetailsAsError_SetOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.MapSuccessProblemDetailsAsError = false);

        // Assert
        var invalidOperationException = exception.ShouldBeOfType<InvalidOperationException>();
        invalidOperationException.Message.ShouldContain("read-only");
        sut.MapSuccessProblemDetailsAsError.ShouldBeTrue();
    }

    #endregion

    #region MaxErrorContentSize

    [Theory]
    [InlineData(1)]
    [InlineData(64 * 1024)]
    [InlineData(int.MaxValue)]
    public void MaxErrorContentSize_Set_IsReturned(int value)
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.MaxErrorContentSize = value;

        // Assert
        sut.MaxErrorContentSize.ShouldBe(value);
    }

    [Fact]
    public void MaxErrorContentSize_SetToNull_IsReturned()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.MaxErrorContentSize = null;

        // Assert
        sut.MaxErrorContentSize.ShouldBeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void MaxErrorContentSize_SetToZeroOrLess_ThrowsArgumentOutOfRangeException(int value)
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        var exception = Record.Exception(() => sut.MaxErrorContentSize = value);

        // Assert
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("value");
        sut.MaxErrorContentSize.ShouldBe(1024 * 1024);
    }

    [Fact]
    public void MaxErrorContentSize_SetOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.MaxErrorContentSize = null);

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.MaxErrorContentSize.ShouldBe(1024 * 1024);
    }

    #endregion

    #region MaxErrorPointersLength

    [Theory]
    [InlineData(1)]
    [InlineData(64)]
    [InlineData(int.MaxValue)]
    public void MaxErrorPointersLength_Set_IsReturned(int value)
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.MaxErrorPointersLength = value;

        // Assert
        sut.MaxErrorPointersLength.ShouldBe(value);
    }

    [Fact]
    public void MaxErrorPointersLength_SetToNull_IsReturned()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.MaxErrorPointersLength = null;

        // Assert
        sut.MaxErrorPointersLength.ShouldBeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void MaxErrorPointersLength_SetToZeroOrLess_ThrowsArgumentOutOfRangeException(int value)
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        var exception = Record.Exception(() => sut.MaxErrorPointersLength = value);

        // Assert
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("value");
        sut.MaxErrorPointersLength.ShouldBe(1024 * 1024);
    }

    [Fact]
    public void MaxErrorPointersLength_SetOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.MaxErrorPointersLength = null);

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.MaxErrorPointersLength.ShouldBe(1024 * 1024);
    }

    #endregion

    #region MaxErrorTextLength

    [Theory]
    [InlineData(1)]
    [InlineData(64)]
    [InlineData(int.MaxValue)]
    public void MaxErrorTextLength_Set_IsReturned(int value)
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.MaxErrorTextLength = value;

        // Assert
        sut.MaxErrorTextLength.ShouldBe(value);
    }

    [Fact]
    public void MaxErrorTextLength_SetToNull_IsReturned()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.MaxErrorTextLength = null;

        // Assert
        sut.MaxErrorTextLength.ShouldBeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void MaxErrorTextLength_SetToZeroOrLess_ThrowsArgumentOutOfRangeException(int value)
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        var exception = Record.Exception(() => sut.MaxErrorTextLength = value);

        // Assert
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("value");
        sut.MaxErrorTextLength.ShouldBe(2048);
    }

    [Fact]
    public void MaxErrorTextLength_SetOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.MaxErrorTextLength = null);

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.MaxErrorTextLength.ShouldBe(2048);
    }

    #endregion

    #region MaxHeaderMetadataLength

    [Theory]
    [InlineData(1)]
    [InlineData(64)]
    [InlineData(int.MaxValue)]
    public void MaxHeaderMetadataLength_Set_IsReturned(int value)
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.MaxHeaderMetadataLength = value;

        // Assert
        sut.MaxHeaderMetadataLength.ShouldBe(value);
    }

    [Fact]
    public void MaxHeaderMetadataLength_SetToNull_IsReturned()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.MaxHeaderMetadataLength = null;

        // Assert
        sut.MaxHeaderMetadataLength.ShouldBeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void MaxHeaderMetadataLength_SetToZeroOrLess_ThrowsArgumentOutOfRangeException(int value)
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        var exception = Record.Exception(() => sut.MaxHeaderMetadataLength = value);

        // Assert
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("value");
        sut.MaxHeaderMetadataLength.ShouldBe(1024);
    }

    [Fact]
    public void MaxHeaderMetadataLength_SetOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.MaxHeaderMetadataLength = 64);

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.MaxHeaderMetadataLength.ShouldBe(1024);
    }

    #endregion

    #region MetadataFromBody

    [Fact]
    public void MetadataFromBody_ReadTwice_IsTheSameInstance()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        var first = sut.MetadataFromBody;
        var second = sut.MetadataFromBody;

        // Assert
        second.ShouldBeSameAs(first);
    }

    [Fact]
    public void MetadataFromBody_TwoInstancesOfTheOptions_HaveTheirOwnEntries()
    {
        // Arrange
        var other = new MapleResultHttpClientOptions();
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.MetadataFromBody.Add("orderId");

        // Assert
        sut.MetadataFromBody.Accepts("orderId").ShouldBeTrue();
        other.MetadataFromBody.Accepts("orderId").ShouldBeFalse();
    }

    [Fact]
    public void MetadataFromBody_AddOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.MetadataFromBody.Add(_ => true));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.MetadataFromBody.Accepts("orderId").ShouldBeFalse();
    }

    // The default instance is shared by every call without options, so no member can be added to it.
    [Fact]
    public void MetadataFromBody_AddOnTheDefault_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = MapleResultHttpClientOptions.Default;

        // Act
        var exception = Record.Exception(() => sut.MetadataFromBody.Add("orderId"));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.MetadataFromBody.Accepts("orderId").ShouldBeFalse();
    }

    #endregion

    #region MetadataFromHeaders

    [Fact]
    public void MetadataFromHeaders_ReadTwice_IsTheSameInstance()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        var first = sut.MetadataFromHeaders;
        var second = sut.MetadataFromHeaders;

        // Assert
        second.ShouldBeSameAs(first);
    }

    [Fact]
    public void MetadataFromHeaders_TwoInstancesOfTheOptions_HaveTheirOwnEntries()
    {
        // Arrange
        var other = new MapleResultHttpClientOptions();
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.MetadataFromHeaders.Add("requestId", "X-Request-ID");

        // Assert
        sut.MetadataFromHeaders.Count.ShouldBe(1);
        other.MetadataFromHeaders.ShouldBeEmpty();
    }

    [Fact]
    public void MetadataFromHeaders_CollectionInitializer_AddsTheEntries()
    {
        // Act
        var sut = new MapleResultHttpClientOptions
        {
            MetadataFromHeaders =
            {
                { "requestId", "X-Request-ID", "Request-Id" },
                { "correlationId", "X-Correlation-ID" }
            }
        };

        // Assert
        var keys = sut.MetadataFromHeaders
            .Select(entry => entry.Key)
            .ToList();

        keys.ShouldBe(["requestId", "correlationId"]);
    }

    [Fact]
    public void MetadataFromHeaders_AddOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MetadataFromHeaders.Add("requestId", "X-Request-ID");
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.MetadataFromHeaders.Add("correlationId", "X-Correlation-ID"));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.MetadataFromHeaders.Count.ShouldBe(1);
    }

    // The default instance is shared by every call without options, so no header can be added to it.
    [Fact]
    public void MetadataFromHeaders_AddOnTheDefault_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = MapleResultHttpClientOptions.Default;

        // Act
        var exception = Record.Exception(() => sut.MetadataFromHeaders.Add("requestId", "X-Request-ID"));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.MetadataFromHeaders.ShouldBeEmpty();
    }

    #endregion

    #region RateLimitResets

    [Fact]
    public void RateLimitResets_ReadTwice_IsTheSameInstance()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        var first = sut.RateLimitResets;
        var second = sut.RateLimitResets;

        // Assert
        second.ShouldBeSameAs(first);
    }

    [Fact]
    public void RateLimitResets_TwoInstancesOfTheOptions_HaveTheirOwnEntries()
    {
        // Arrange
        var other = new MapleResultHttpClientOptions();
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.RateLimitResets.Add("x-ratelimit-reset", RateLimitResetFormat.UnixTime);

        // Assert
        sut.RateLimitResets.Count.ShouldBe(1);
        other.RateLimitResets.ShouldBeEmpty();
    }

    [Fact]
    public void RateLimitResets_CollectionInitializer_AddsTheEntries()
    {
        // Act
        var sut = new MapleResultHttpClientOptions
        {
            RateLimitResets =
            {
                { "x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining" },
                { "x-ratelimit-reset-after", RateLimitResetFormat.Seconds }
            }
        };

        // Assert
        sut.RateLimitResets.Select(entry => entry.HeaderName).ShouldBe(["x-ratelimit-reset", "x-ratelimit-reset-after"]);
    }

    [Fact]
    public void RateLimitResets_AddOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.RateLimitResets.Add("x-ratelimit-reset", RateLimitResetFormat.UnixTime);
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.RateLimitResets.Add("x-ratelimit-reset-after", RateLimitResetFormat.Seconds));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.RateLimitResets.Count.ShouldBe(1);
    }

    // The default instance is shared by every call without options, so no reset can be added to it.
    [Fact]
    public void RateLimitResets_AddOnTheDefault_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = MapleResultHttpClientOptions.Default;

        // Act
        var exception = Record.Exception(() => sut.RateLimitResets.Add("x-ratelimit-reset", RateLimitResetFormat.UnixTime));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.RateLimitResets.ShouldBeEmpty();
    }

    #endregion

    #region RateLimitResetStatusCodes

    [Fact]
    public void RateLimitResetStatusCodes_ReadTwice_IsTheSameInstance()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        var first = sut.RateLimitResetStatusCodes;
        var second = sut.RateLimitResetStatusCodes;

        // Assert
        second.ShouldBeSameAs(first);
    }

    [Fact]
    public void RateLimitResetStatusCodes_TwoInstancesOfTheOptions_HaveTheirOwnStatusCodes()
    {
        // Arrange
        var other = new MapleResultHttpClientOptions();
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.RateLimitResetStatusCodes.Add(HttpStatusCode.Conflict);

        // Assert
        sut.RateLimitResetStatusCodes.Contains(HttpStatusCode.Conflict).ShouldBeTrue();
        other.RateLimitResetStatusCodes.Contains(HttpStatusCode.Conflict).ShouldBeFalse();
    }

    [Fact]
    public void RateLimitResetStatusCodes_CollectionInitializer_AddsTheStatusCodes()
    {
        // Act
        var sut = new MapleResultHttpClientOptions { RateLimitResetStatusCodes = { HttpStatusCode.Conflict, HttpStatusCode.Locked } };

        // Assert
        sut.RateLimitResetStatusCodes.Count.ShouldBe(8);
        sut.RateLimitResetStatusCodes.Contains(HttpStatusCode.Locked).ShouldBeTrue();
    }

    [Fact]
    public void RateLimitResetStatusCodes_AddOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.RateLimitResetStatusCodes.Add(HttpStatusCode.Conflict));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.RateLimitResetStatusCodes.Count.ShouldBe(6);
    }

    // The default instance is shared by every call without options, so no status code can be added to it.
    [Fact]
    public void RateLimitResetStatusCodes_AddOnTheDefault_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = MapleResultHttpClientOptions.Default;

        // Act
        var exception = Record.Exception(() => sut.RateLimitResetStatusCodes.Add(HttpStatusCode.Conflict));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.RateLimitResetStatusCodes.Count.ShouldBe(6);
    }

    #endregion

    #region RequestOptionsKey

    // Other code that shares the options of a request must not use the same key by accident.
    [Fact]
    public void RequestOptionsKey_Key_IsTheFullNameOfTheOptionsType()
    {
        // Act
        var result = MapleResultHttpClientOptions.RequestOptionsKey.Key;

        // Assert
        result.ShouldBe("Maple.Results.Extensions.HttpClient.Options.MapleResultHttpClientOptions");
    }

    #endregion

    #region Resolve

    [Fact]
    public void Resolve_OptionsArgument_ReturnsTheArgument()
    {
        // Arrange
        var argument = new MapleResultHttpClientOptions();
        var ofTheRequest = new MapleResultHttpClientOptions();
        using var request = new HttpRequestMessage();
        request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, ofTheRequest);
        using var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.RequestMessage = request;

        // Act
        var result = MapleResultHttpClientOptions.Resolve(response, argument);

        // Assert
        result.ShouldBeSameAs(argument);
    }

    [Fact]
    public void Resolve_NoArgumentAndOptionsOfTheRequest_ReturnsTheOptionsOfTheRequest()
    {
        // Arrange
        var ofTheRequest = new MapleResultHttpClientOptions();
        using var request = new HttpRequestMessage();
        request.Options.Set(MapleResultHttpClientOptions.RequestOptionsKey, ofTheRequest);
        using var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.RequestMessage = request;

        // Act
        var result = MapleResultHttpClientOptions.Resolve(response, null);

        // Assert
        result.ShouldBeSameAs(ofTheRequest);
    }

    [Fact]
    public void Resolve_NoArgumentAndARequestWithoutOptions_ReturnsTheDefault()
    {
        // Arrange
        using var request = new HttpRequestMessage();
        using var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.RequestMessage = request;

        // Act
        var result = MapleResultHttpClientOptions.Resolve(response, null);

        // Assert
        result.ShouldBeSameAs(MapleResultHttpClientOptions.Default);
    }

    [Fact]
    public void Resolve_NoArgumentAndNoRequest_ReturnsTheDefault()
    {
        // Arrange
        using var response = new HttpResponseMessage(HttpStatusCode.OK);

        // Act
        var result = MapleResultHttpClientOptions.Resolve(response, null);

        // Assert
        result.ShouldBeSameAs(MapleResultHttpClientOptions.Default);
    }

    // The options are frozen when they are first used, as JsonSerializerOptions are.
    [Fact]
    public void Resolve_MutableOptions_MakesThemReadOnly()
    {
        // Arrange
        var options = new MapleResultHttpClientOptions();
        using var response = new HttpResponseMessage(HttpStatusCode.OK);

        // Act
        MapleResultHttpClientOptions.Resolve(response, options);

        // Assert
        var exception = Record.Exception(() => options.MapStatus = _ => null);
        exception.ShouldBeOfType<InvalidOperationException>();
    }

    #endregion

    #region TimeProvider

    [Fact]
    public void TimeProvider_Set_IsReturned()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();

        // Act
        sut.TimeProvider = TimeProvider.System;

        // Assert
        sut.TimeProvider.ShouldBeSameAs(TimeProvider.System);
    }

    [Fact]
    public void TimeProvider_SetToNull_IsNull()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions { TimeProvider = TimeProvider.System };

        // Act
        sut.TimeProvider = null;

        // Assert
        sut.TimeProvider.ShouldBeNull();
    }

    [Fact]
    public void TimeProvider_SetOnReadOnlyOptions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new MapleResultHttpClientOptions();
        sut.MakeReadOnly();

        // Act
        var exception = Record.Exception(() => sut.TimeProvider = TimeProvider.System);

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        sut.TimeProvider.ShouldBeNull();
    }

    #endregion

    #region helper methods

    /// <summary>
    /// Options with every setting changed from its default, and an entry in each collection.
    /// </summary>
    private static MapleResultHttpClientOptions CreateOptionsWithEverySetting()
    {
        var options = new MapleResultHttpClientOptions
        {
            ConfigureError = (_, builder) => builder.WithMetadata("traceId", "abc"),
            ErrorKeyNamingPolicy = JsonNamingPolicy.CamelCase,
            IncludeExceptionMessage = true,
            JsonSerializerOptions = new JsonSerializerOptions(JsonSerializerOptions.Web),
            MapBaseUri = _ => null,
            MapStatus = _ => ErrorCategory.Conflict,
            MapSuccessProblemDetailsAsError = false,
            MaxErrorContentSize = 4096,
            MaxErrorPointersLength = 1000,
            MaxErrorTextLength = 100,
            MaxHeaderMetadataLength = 50,
            TimeProvider = TimeProvider.System
        };

        options.ExtensionsFromBody.Add<Quota>();
        options.MetadataFromBody.Add("orderId");
        options.MetadataFromBody.Add<string[]>("plan");
        options.MetadataFromBody.Add(name => name.StartsWith("x-", StringComparison.Ordinal));
        options.MetadataFromHeaders.Add("correlationId", "X-Correlation-ID");
        options.RateLimitResets.Add("x-ratelimit-reset", RateLimitResetFormat.UnixTime, "x-ratelimit-remaining");
        options.RateLimitResetStatusCodes.Add(HttpStatusCode.Locked);

        return options;
    }

    #endregion
}
