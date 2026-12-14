// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Maple.Results.Extensions.HttpClient.Tests.Aot;

/// <summary>
/// The value of a successful result.
/// </summary>
internal sealed record Order(int Id, string Name, decimal Total);

/// <summary>
/// The error body of an API that does not write problem details.
/// </summary>
internal sealed record ApiError(string Code, string Message);

/// <summary>
/// A type that <see cref="AppJsonContext" /> does not name.
/// </summary>
internal sealed record Invoice(int Id);

/// <summary>
/// The metadata of the types that the application reads, generated at compile time.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(ApiError))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
internal sealed partial class AppJsonContext : JsonSerializerContext;
