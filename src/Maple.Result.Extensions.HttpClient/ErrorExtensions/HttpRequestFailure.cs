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
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;

namespace Maple.Results.Extensions.HttpClient.ErrorExtensions;

/// <summary>
///     The kind of failure that .NET reports for a request without a response, or for content that could not be read.
/// </summary>
/// <remarks>
///     <para>
///         This is an extension item (see <see cref="IErrorExtension" />) of the errors <see cref="HttpClientErrors.RequestFailed" /> and
///         <see cref="HttpClientErrors.UnreadableContent" />. Read it with <c>error.TryGet&lt;HttpRequestFailure&gt;(out var failure)</c>. An
///         error has none when .NET gives no kind (<see cref="HttpRequestError.Unknown" />).
///     </para>
///     <para>
///         It is an internal item: it describes the call of this client, so a service that passes the error on does not write it into its
///         response.
///     </para>
/// </remarks>
/// <param name="RequestError">
///     The kind of failure, e.g., <see cref="HttpRequestError.NameResolutionError" />.
/// </param>
public sealed record HttpRequestFailure(HttpRequestError RequestError) : IErrorExtension<HttpRequestFailure>
{
    /// <summary>
    ///     The kind of failure, e.g., <see cref="HttpRequestError.NameResolutionError" />.
    /// </summary>
    public HttpRequestError RequestError { get; } = RequestError;

    #region serialization

    /// <summary>
    ///     Reads an item from the text that <see cref="Write" /> returned.
    /// </summary>
    /// <param name="value">The written text: the name of the kind of failure, with its case.</param>
    /// <param name="item">The item, or <see langword="null" /> if the <paramref name="value" /> is any other text.</param>
    /// <returns><see langword="true" /> if the item was read; otherwise, <see langword="false" />. This method never throws.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool TryRead(string? value, [NotNullWhen(true)] out HttpRequestFailure? item)
    {
        // The parser also accepts other texts (e.g., a number for a member that has a name, or white space), which Write never returns.
        var isParsed = Enum.TryParse<HttpRequestError>(value, out var requestError);
        var writtenValue = requestError.ToString();
        var isWritten = isParsed
            && string.Equals(writtenValue, value, StringComparison.Ordinal);

        item = isWritten
            ? new HttpRequestFailure(requestError)
            : null;

        return isWritten;
    }

    /// <summary>
    ///     Writes the item as a text: the name of its <see cref="RequestError" />, e.g., <c>NameResolutionError</c>.
    /// </summary>
    /// <returns>The text, which <see cref="TryRead" /> reads back.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public string Write()
    {
        return RequestError.ToString();
    }

    #endregion
}
