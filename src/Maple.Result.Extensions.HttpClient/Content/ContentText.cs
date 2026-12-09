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
///     The text of a content, and whether it is only the start of the content because the content is longer than the limit of the read.
/// </summary>
/// <param name="Text">The text that was read.</param>
/// <param name="IsTruncated">Whether the content is longer than the limit of the read, so that the text is only its start.</param>
internal readonly record struct ContentText(string Text, bool IsTruncated);
