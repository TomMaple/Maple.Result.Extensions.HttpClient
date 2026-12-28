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
using Maple.Results.Extensions.HttpClient.ErrorExtensions;
using Maple.Results.Extensions.HttpClient.Options;

namespace Maple.Results.Extensions.HttpClient.Mappers;

/// <summary>
///     Turns the body of an error response into the builder of its error.
/// </summary>
/// <remarks>
///     The items about the response (e.g., <see cref="HttpResponseStatus" />) and <see cref="MapleResultHttpClientOptions.ConfigureError" /> are
///     applied to the builder afterwards, so they win over what a mapper stores.
/// </remarks>
internal abstract class ErrorMapper
{
    /// <summary>
    ///     Returns the builder of the error of the response that the <paramref name="context" /> describes.
    /// </summary>
    internal abstract ErrorBuilder CreateBuilder(HttpErrorContext context, MapleResultHttpClientOptions options);

    /// <summary>
    ///     Returns a builder with the error of the status code: its category, the type <c>about:blank</c> and its phrase as the title.
    /// </summary>
    protected static ErrorBuilder CreateDefaultBuilder(HttpErrorContext context)
    {
        return new ErrorBuilder(context.DefaultCategory, ErrorUri.None, context.DefaultTitle);
    }

    /// <summary>
    ///     Reads the body as a <typeparamref name="TError" />; the default value when the body was cut
    ///     (<see cref="HttpErrorContext.IsContentTruncated" />), as a part of a body is not the body, and when it is blank, not <i>JSON</i>
    ///     or not a <typeparamref name="TError" />.
    /// </summary>
    /// <exception cref="System.NotSupportedException">If the options have no metadata of <typeparamref name="TError" />.</exception>
    protected static TError? ReadBody<TError>(HttpErrorContext context, MapleResultHttpClientOptions options)
    {
        return context.IsContentTruncated
            ? default
            : JsonReader.ReadOrDefault<TError>(context.Content, options.JsonSerializerOptions);
    }
}
