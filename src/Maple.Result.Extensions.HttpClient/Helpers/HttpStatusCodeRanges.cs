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

namespace Maple.Results.Extensions.HttpClient.Helpers;

/// <summary>
///     The ranges of the HTTP status codes (<i>RFC 9110</i>, section 15): the classes 1xx to 5xx, and the client and server errors.
/// </summary>
internal static class HttpStatusCodeRanges
{
    #region consts

    private const int MaxErrorStatusCode = 599;
    private const int MinErrorStatusCode = 400;
    private const int MinStatusCode = 100;

    #endregion

    /// <summary>
    ///     Returns whether the code is a client or a server error, from 400 to 599.
    /// </summary>
    internal static bool IsError(HttpStatusCode statusCode)
    {
        return (int)statusCode is >= MinErrorStatusCode and <= MaxErrorStatusCode;
    }

    /// <summary>
    ///     Returns whether the number is in one of the classes of status codes, from 100 to 599.
    /// </summary>
    internal static bool IsStatusCode(int number)
    {
        return number is >= MinStatusCode and <= MaxErrorStatusCode;
    }
}
