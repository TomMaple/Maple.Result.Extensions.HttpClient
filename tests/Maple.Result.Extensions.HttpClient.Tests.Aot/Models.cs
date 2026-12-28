// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System.Diagnostics.CodeAnalysis;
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
/// An extension item of the application, which problem details have as an object.
/// </summary>
internal sealed record Quota(int Limit, int Remaining) : IPublicErrorExtension<Quota>
{
    public static string MemberName => "quota";

    public object GetValue()
    {
        return new Dictionary<string, object?> { ["limit"] = Limit, ["remaining"] = Remaining };
    }

    public static bool TryRead(string? value, [NotNullWhen(true)] out Quota? item)
    {
        item = value is null
            ? null
            : JsonSerializer.Deserialize(value, AppJsonContext.Default.Quota);

        return item is not null;
    }

    public static bool TryReadValue(object? value, [NotNullWhen(true)] out Quota? item)
    {
        item = value is JsonElement { ValueKind: JsonValueKind.Object } element
            ? element.Deserialize(AppJsonContext.Default.Quota)
            : null;

        return item is not null;
    }

    public string Write()
    {
        return JsonSerializer.Serialize(this, AppJsonContext.Default.Quota);
    }
}

/// <summary>
/// The metadata of the types that the application reads, generated at compile time.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(ApiError))]
[JsonSerializable(typeof(Quota))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
internal sealed partial class AppJsonContext : JsonSerializerContext;
