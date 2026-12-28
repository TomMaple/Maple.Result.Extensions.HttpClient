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
using System.Globalization;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;

/// <summary>
/// A public extension item of an application, which reads itself from the member <c>quota</c> of a response, an object as
/// <c>{"limit":100,"remaining":0}</c>.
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
        var parts = value?.Split('/') ?? [];
        item = parts.Length == 2
            ? new Quota(int.Parse(parts[1], CultureInfo.InvariantCulture), int.Parse(parts[0], CultureInfo.InvariantCulture))
            : null;

        return item is not null;
    }

    public static bool TryReadValue(object? value, [NotNullWhen(true)] out Quota? item)
    {
        item = null;

        if (value is JsonElement { ValueKind: JsonValueKind.Object } element
            && element.TryGetProperty("limit", out var limit)
            && element.TryGetProperty("remaining", out var remaining)
            && limit.TryGetInt32(out var limitValue)
            && remaining.TryGetInt32(out var remainingValue))
        {
            item = new Quota(limitValue, remainingValue);
        }

        return item is not null;
    }

    public string Write()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{Remaining}/{Limit}");
    }
}
