// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System;
using System.IO;
using System.IO.Pipelines;
using System.Threading;
using System.Threading.Tasks;

namespace Maple.Results.Extensions.HttpClient.Content;

/// <summary>
///     Reads the stream of a content, and throws an <see cref="InvalidDataException" /> for a corrupt body, whatever its compression.
/// </summary>
/// <param name="reader">The reader of the stream, which is completed with this one.</param>
internal sealed class ContentPipeReader(PipeReader reader) : PipeReader
{
    /// <inheritdoc />
    public override void AdvanceTo(SequencePosition consumed)
    {
        reader.AdvanceTo(consumed);
    }

    /// <inheritdoc />
    public override void AdvanceTo(SequencePosition consumed, SequencePosition examined)
    {
        reader.AdvanceTo(consumed, examined);
    }

    /// <inheritdoc />
    public override void CancelPendingRead()
    {
        reader.CancelPendingRead();
    }

    /// <inheritdoc />
    public override void Complete(Exception? exception = null)
    {
        reader.Complete(exception);
    }

    /// <inheritdoc />
    public override ValueTask CompleteAsync(Exception? exception = null)
    {
        return reader.CompleteAsync(exception);
    }

    /// <inheritdoc />
    /// <exception cref="InvalidDataException">If the content is compressed and corrupt.</exception>
    public override async ValueTask<ReadResult> ReadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidOperationException exception) when (HttpContentReader.IsCorruptBody(exception))
        {
            throw new InvalidDataException(exception.Message, exception);
        }
    }

    /// <inheritdoc />
    public override bool TryRead(out ReadResult result)
    {
        return reader.TryRead(out result);
    }
}
