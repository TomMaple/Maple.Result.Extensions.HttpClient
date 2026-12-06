// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System.Net.Http;

namespace Maple.Results.Extensions.HttpClient.Helpers;

/// <summary>
///     Stores the headers of a response that the options name in the metadata of an error.
/// </summary>
internal static class ErrorBuilderHeaderMetadataExtensions
{
    /// <summary>
    ///     The members that store the headers of a response on an <see cref="ErrorBuilder" />.
    /// </summary>
    /// <param name="builder">The builder of the error.</param>
    extension(ErrorBuilder builder)
    {
        /// <summary>
        ///     Sets an entry for every entry of <see cref="MapleResultHttpClientOptions.MetadataFromHeaders" /> that the
        ///     <paramref name="response" /> has a header for; an entry with the same key (in any case) is replaced. A header that is
        ///     missing or has no value leaves the metadata as it is.
        /// </summary>
        internal ErrorBuilder WithHeaderMetadata(HttpResponseMessage response, MapleResultHttpClientOptions options)
        {
            var entries = options.MetadataFromHeaders;
            var maxLength = options.MaxHeaderMetadataLength ?? int.MaxValue;

            for (var index = 0; index < entries.Count; index++)
            {
                var (metadataKey, headerNames) = entries.GetEntry(index);
                var headerValue = HeaderValueReader.Read(response, headerNames, maxLength);
                if (headerValue is not null)
                    builder.WithMetadata(metadataKey, headerValue);
            }

            return builder;
        }
    }
}
