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

namespace Maple.Results.Extensions.HttpClient.ProblemDetails;

/// <summary>
///     Creates the base URI against which a relative <c>type</c> or <c>instance</c> of a problem details body is resolved.
/// </summary>
internal static class BaseUriFactory
{
    /// <summary>
    ///     Returns the <paramref name="requestUri" /> without its user information and its query, or the URI that the
    ///     <paramref name="mapBaseUri" /> function chooses for it.
    /// </summary>
    /// <param name="requestUri">The URI of the request, which is absolute.</param>
    /// <param name="mapBaseUri">
    ///     The function of the options (<see cref="MapleResultHttpClientOptions.MapBaseUri" />), or <see langword="null" /> if they have none.
    /// </param>
    /// <returns>The base URI, or <see langword="null" /> if the function returns <see langword="null" /> or <c>about:blank</c>.</returns>
    /// <exception cref="InvalidOperationException">If the function returns a relative URI.</exception>
    internal static Uri? Create(Uri requestUri, Func<Uri, Uri?>? mapBaseUri)
    {
        // Both can hold credentials (e.g., an API key), and the error is logged and sent on. The reference #x would keep the two, and any
        // other one the user information. Uri.GetComponents throws for a Uri that is not canonicalized; UriBuilder does not.
        var baseUriBuilder = new UriBuilder(requestUri)
        {
            UserName = string.Empty,
            Password = string.Empty,
            Query = string.Empty
        };

        var baseUri = baseUriBuilder.Uri;
        if (mapBaseUri is null)
            return baseUri;

        var mappedUri = mapBaseUri(baseUri);
        if (mappedUri is null)
            return null;

        if (!mappedUri.IsAbsoluteUri)
        {
            throw new InvalidOperationException(
                $"The function ‘{nameof(MapleResultHttpClientOptions.MapBaseUri)}’ of the options returned a relative URI; "
                + "it has to return an absolute URI, or null.");
        }

        // There is nothing to resolve against, but .NET would do it, e.g., to about:out-of-credit.
        var isAboutBlank = string.Equals(mappedUri.AbsoluteUri, ErrorUri.None.Value, StringComparison.OrdinalIgnoreCase);

        return isAboutBlank
            ? null
            : mappedUri;
    }
}
