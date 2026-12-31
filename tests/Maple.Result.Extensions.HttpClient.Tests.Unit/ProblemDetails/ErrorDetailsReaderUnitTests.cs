// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.ProblemDetails;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.ProblemDetails;

/// <summary>
/// The errors member of problem details on its own; the rules of each shape are tested through ToResultAsync
/// (HttpResponseMessageExtensionsProblemDetailsUnitTests).
/// </summary>
public sealed class ErrorDetailsReaderUnitTests
{
    #region Read

    [Fact]
    public void Read_Array_ReturnsTheErrorDetailsInTheOrderOfTheDocument()
    {
        // Act
        var result = Read("""[{"pointer":"/b","detail":"First."},{"detail":"Second.","pointer":42},{"pointer":"/a","detail":"Third."}]""", null);

        // Assert
        result.ShouldBe(
        [
            new ErrorDetail("/b", "First."),
            new ErrorDetail(null, "Second."),
            new ErrorDetail("/a", "Third.")
        ]);
    }

    [Fact]
    public void Read_Object_ReturnsOneErrorDetailPerMessage()
    {
        // Act
        var result = Read("""{"Email":["Required.","Not valid."],"Items[0].Name":"Required."}""", JsonNamingPolicy.CamelCase);

        // Assert
        result.ShouldBe(
        [
            new ErrorDetail("/email", "Required."),
            new ErrorDetail("/email", "Not valid."),
            new ErrorDetail("/items/0/name", "Required.")
        ]);
    }

    [Theory]
    [InlineData("""[]""")]
    [InlineData("""{}""")]
    [InlineData("""null""")]
    [InlineData("""true""")]
    [InlineData("""42""")]
    [InlineData("\"Required.\"")]
    [InlineData("""[{"pointer":"/email"},"Required.",null]""")]
    public void Read_NoErrorDetailThatCanBeRead_ReturnsAnEmptyList(string json)
    {
        // Act
        var result = Read(json, null);

        // Assert
        result.ShouldBeEmpty();
    }

    #endregion

    #region helper methods

    private static List<ErrorDetail> Read(string json, JsonNamingPolicy? errorKeyNamingPolicy, int? maxLength = null)
    {
        using var document = JsonDocument.Parse(json);
        return ErrorDetailsReader.Read(document.RootElement, errorKeyNamingPolicy, maxLength, null);
    }

    #endregion
}
