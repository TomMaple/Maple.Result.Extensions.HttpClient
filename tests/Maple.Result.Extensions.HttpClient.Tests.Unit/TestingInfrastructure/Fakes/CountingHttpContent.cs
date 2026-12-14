// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System.Net;
using System.Net.Http.Headers;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;

/// <summary>
/// A streamed content without a Content-Length header, as the body of a response read with <c>ResponseHeadersRead</c>: its stream
/// cannot seek, and it counts the bytes that were read from it.
/// </summary>
internal sealed class CountingHttpContent : HttpContent
{
    #region read-only fields

    private readonly CountingStream _stream;

    #endregion

    #region constructors

    public CountingHttpContent(byte[] body, string contentType)
    {
        _stream = new CountingStream(body);
        Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
    }

    #endregion

    /// <summary>
    /// Gets the number of the bytes that were read from the stream of the content.
    /// </summary>
    public long BytesRead => _stream.BytesRead;

    protected override Task<Stream> CreateContentReadStreamAsync()
    {
        return Task.FromResult<Stream>(_stream);
    }

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        return _stream.CopyToAsync(stream);
    }

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }

    #region nested types

    private sealed class CountingStream(byte[] body) : Stream
    {
        #region read-only fields

        private readonly MemoryStream _inner = new(body, writable: false);

        #endregion

        public long BytesRead { get; private set; }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = _inner.Read(buffer, offset, count);
            BytesRead += read;

            return read;
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = _inner.Read(buffer.Span);
            BytesRead += read;

            return ValueTask.FromResult(read);
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }
    }

    #endregion
}
