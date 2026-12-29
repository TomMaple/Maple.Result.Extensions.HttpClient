// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.ErrorExtensions;
using Maple.Results.Extensions.HttpClient.Options;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit;

// The package ID and the assembly name are Maple.Result.Extensions.HttpClient; the namespaces are Maple.Results.*,
// as in the core.
public sealed class NamespaceUnitTests
{
    [Fact]
    public void AssemblyName_Library_IsPackageId()
    {
        // Act
        var result = typeof(HttpClientErrors).Assembly.GetName().Name;

        // Assert
        result.ShouldBe("Maple.Result.Extensions.HttpClient");
    }

    [Fact]
    public void Namespace_LibraryType_IsMapleResultsExtensionsHttpClient()
    {
        // Act
        var result = typeof(HttpClientErrors).Namespace;

        // Assert
        result.ShouldBe("Maple.Results.Extensions.HttpClient");
    }

    // A serializer writes the full name of the type of an item, so the names are a contract with the processes that read an error.
    [Theory]
    [InlineData(typeof(ExceptionInfo), "Maple.Results.Extensions.HttpClient.ErrorExtensions.ExceptionInfo")]
    [InlineData(typeof(HttpRequestFailure), "Maple.Results.Extensions.HttpClient.ErrorExtensions.HttpRequestFailure")]
    [InlineData(typeof(HttpResponseStatus), "Maple.Results.Extensions.HttpClient.ErrorExtensions.HttpResponseStatus")]
    public void FullName_ExtensionItem_IsInErrorExtensions(Type type, string expected)
    {
        // Act
        var result = type.FullName;

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void Namespace_Options_IsOptions()
    {
        // Act
        var result = typeof(MapleResultHttpClientOptions).Namespace;

        // Assert
        result.ShouldBe("Maple.Results.Extensions.HttpClient.Options");
    }
}
