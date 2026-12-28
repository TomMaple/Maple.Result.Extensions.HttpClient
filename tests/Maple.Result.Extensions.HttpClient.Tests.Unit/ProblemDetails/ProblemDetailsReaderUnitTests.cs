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
using Maple.Results.Extensions.HttpClient.ProblemDetails;
using Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;
using System.Net;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.ProblemDetails;

/// <summary>
/// The reader on its own; the rules of each member are tested through ToResultAsync (HttpResponseMessageExtensionsProblemDetailsUnitTests).
/// </summary>
public class ProblemDetailsReaderUnitTests
{
    #region Read

    // A metadata key, a pointer and templated messages that the core rejects are checked without an exception, not caught.
    [Fact]
    public void Read_ValuesThatTheCoreRejects_ThrowsNoExceptionInside()
    {
        // Arrange
        const string Body = """
            {
              "Title": "A reserved member in another case.",
              " ": "A blank key.",
              "errors": [{ "pointer": "email", "detail": "Required.", "detailTemplated": { "templateId": " " } }],
              "detailTemplated": { "templateId": "error.template", "params": { "name": 1, "Name": 2 } },
              "traceId": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01"
            }
            """;

        var builder = ErrorBuilder.Failure(ErrorUri.None, "Title");
        var options = MapleResultHttpClientOptions.Default;

        // Act
        var result = FirstChanceExceptionHelper.CountThrown(() => ProblemDetailsReader.Read(Body, builder, null, HttpStatusCode.Forbidden, options));

        // Assert
        result.ShouldBe(0);

        var error = builder.Build();
        error.GetMetadata().Keys.ShouldBe(["traceId"]);
        error.GetErrorDetails().ShouldBe([new ErrorDetail(null, "Required.")]);
        error.DetailTemplated.ShouldBeNull();
    }

    // A body can have any number of them, and an exception for each one would make it slow to read.
    [Fact]
    public void Read_LoneSurrogates_ThrowsNoExceptionInside()
    {
        // Arrange
        const string Body = """
            {
              "title\ud800": "T",
              "title": "\ud800",
              "type": "\ud800",
              "errors": [{ "pointer": "\ud800", "detail": "Required.", "detail\ud800": 1 }, { "detail": "\udc00" }],
              "detailTemplated": { "templateId": "id", "params": { "a\ud800": 1, "b": "\ud800" } },
              "retryAfter": { "seconds\ud800": 1 },
              "traceId": "\ud800",
              "plan": { "name": "\ud800" }
            }
            """;

        var builder = ErrorBuilder.Failure(ErrorUri.None, "Title");
        var options = new MapleResultHttpClientOptions();
        options.MetadataFromBody.Add(_ => true);

        // Act
        var result = FirstChanceExceptionHelper.CountThrown(
            () => ProblemDetailsReader.Read(Body, builder, null, HttpStatusCode.ServiceUnavailable, options));

        // Assert
        result.ShouldBe(0);

        var error = builder.Build();
        error.Title.ShouldBe("Title");
        error.Extensions.RawMembers.ShouldBeEmpty();
        error.GetErrorDetails().ShouldBe([new ErrorDetail(null, "Required.")]);
    }

    #endregion
}
