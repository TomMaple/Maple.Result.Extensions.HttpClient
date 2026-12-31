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
using System.Text;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;

/// <summary>
/// A content whose body takes time to arrive: reading it moves the clock forward, as a large or slow body would.
/// </summary>
internal sealed class SlowHttpContent : HttpContent
{
    #region dependencies

    private readonly FakeTimeProvider _timeProvider;

    #endregion

    #region fields

    private readonly byte[] _body;
    private readonly TimeSpan _readTime;

    #endregion

    #region constructors

    public SlowHttpContent(string body, FakeTimeProvider timeProvider, TimeSpan readTime, string contentType = "application/problem+json")
    {
        _body = Encoding.UTF8.GetBytes(body);
        _timeProvider = timeProvider;
        _readTime = readTime;
        Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
    }

    #endregion

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        _timeProvider.Advance(_readTime);
        await stream.WriteAsync(_body);
    }

    protected override bool TryComputeLength(out long length)
    {
        length = _body.Length;
        return true;
    }
}
