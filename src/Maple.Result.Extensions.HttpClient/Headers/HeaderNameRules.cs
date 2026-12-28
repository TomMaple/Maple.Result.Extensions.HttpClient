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
using System;
using System.Buffers;
using System.Collections.Frozen;
using System.Linq;

namespace Maple.Results.Extensions.HttpClient.Headers;

/// <summary>
///     The rules for the name of a header that the options name (<see cref="HeaderMetadataCollection.Add" /> and
///     <see cref="RateLimitResetCollection.Add" />), so that both report a mistake in the same way, when the application starts.
/// </summary>
internal static class HeaderNameRules
{
    #region consts

    // The credentials of a request and the answer of the server to them (RFC 9110, sections 11.6 and 11.7), and cookies (RFC 6265).
    private static readonly FrozenSet<string> CredentialHeaderNames = new[]
    {
        "Authentication-Info",
        "Authorization",
        "Cookie",
        "Proxy-Authentication-Info",
        "Proxy-Authorization",
        "Set-Cookie"
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    // RFC 9110, section 5.6.2: token = 1*tchar.
    private static readonly SearchValues<char> FieldNameCharacters =
        SearchValues.Create("!#$%&'*+-.^_`|~0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

    #endregion

    /// <summary>
    ///     Checks that a name is the name of a header (a token of <i>RFC 9110</i>, section 5.1) and not one that carries credentials.
    /// </summary>
    /// <param name="headerName">The name.</param>
    /// <param name="parameterName">The name of the parameter that gave it, for the exception.</param>
    /// <exception cref="ArgumentException">
    ///     If <paramref name="headerName" /> is <see langword="null" />, empty or not a token, or is, in any case, <c>Authorization</c>,
    ///     <c>Proxy-Authorization</c>, <c>Cookie</c>, <c>Set-Cookie</c>, <c>Authentication-Info</c> or <c>Proxy-Authentication-Info</c>.
    /// </exception>
    internal static void Validate(string? headerName, string parameterName)
    {
        if (string.IsNullOrEmpty(headerName)
            || headerName.AsSpan().ContainsAnyExcept(FieldNameCharacters))
        {
            throw new ArgumentException(
                $"‘{headerName}’ is not the name of a header. A name is a token (RFC 9110, section 5.1), e.g., ‘X-Request-ID’: "
                + "letters, digits and some punctuation, without white space or a colon.",
                parameterName);
        }

        if (CredentialHeaderNames.Contains(headerName))
        {
            throw new ArgumentException(
                $"The header ‘{headerName}’ carries credentials and is never read: the metadata of an error is logged, and it is "
                + "written into problem details that other services read.",
                parameterName);
        }
    }
}
