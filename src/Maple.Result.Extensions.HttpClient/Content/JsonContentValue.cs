// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.HttpClient.Content;

/// <summary>
///     The value that a content read as <i>JSON</i> gives, or that the content is empty: it has no bytes.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
/// <param name="Value">The value; <see langword="null" /> for the <i>JSON</i> value <c>null</c>, and the default value for an empty content.</param>
/// <param name="IsEmpty">Whether the content has no bytes, so that there was nothing to read.</param>
internal readonly record struct JsonContentValue<T>(T? Value, bool IsEmpty);
