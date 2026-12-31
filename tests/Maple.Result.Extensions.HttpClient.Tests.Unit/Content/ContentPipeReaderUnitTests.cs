// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Content;
using System.IO.Pipelines;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.Content;

/// <summary>
/// The members that the serializer does not need; the others are tested through ToResultFromJsonAsync
/// (HttpResponseMessageExtensionsContentFailureUnitTests).
/// </summary>
public sealed class ContentPipeReaderUnitTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    #region CancelPendingRead

    [Fact]
    public async Task CancelPendingRead_NextRead_IsCanceled()
    {
        // Arrange
        var sut = CreateReader(new MemoryStream("abc"u8.ToArray()));
        sut.CancelPendingRead();

        // Act
        var result = await sut.ReadAsync(CancellationToken);

        // Assert
        result.IsCanceled.ShouldBeTrue();
    }

    #endregion

    #region Complete

    [Fact]
    public void Complete_OpenStream_DisposesTheStream()
    {
        // Arrange
        var stream = new MemoryStream();
        var sut = CreateReader(stream);

        // Act
        sut.Complete();

        // Assert
        stream.CanRead.ShouldBeFalse();
    }

    #endregion

    #region TryRead

    [Fact]
    public void TryRead_NothingRead_ReturnsFalse()
    {
        // Arrange
        var sut = CreateReader(new MemoryStream("abc"u8.ToArray()));

        // Act
        var hasRead = sut.TryRead(out _);

        // Assert
        hasRead.ShouldBeFalse();
    }

    [Fact]
    public async Task TryRead_BytesThatWereNotConsumed_ReturnsThem()
    {
        // Arrange
        var sut = CreateReader(new MemoryStream("abc"u8.ToArray()));
        var firstResult = await sut.ReadAsync(CancellationToken);
        sut.AdvanceTo(firstResult.Buffer.Start);

        // Act
        var hasRead = sut.TryRead(out var result);

        // Assert
        hasRead.ShouldBeTrue();
        result.Buffer.Length.ShouldBe(3);
    }

    #endregion

    #region helper methods

    private static ContentPipeReader CreateReader(Stream stream)
    {
        var streamReader = PipeReader.Create(stream);
        return new ContentPipeReader(streamReader);
    }

    #endregion
}
