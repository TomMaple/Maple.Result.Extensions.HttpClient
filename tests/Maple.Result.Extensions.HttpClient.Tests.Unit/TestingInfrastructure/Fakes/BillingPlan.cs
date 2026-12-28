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

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Fakes;

/// <summary>
/// An internal extension item of an application, which has no member name: it is read from a response only when the options name its
/// member. <c>System.Text.Json</c> reads it from an object as <c>{"name":"basic"}</c>.
/// </summary>
internal sealed record BillingPlan(string? Name) : IErrorExtension<BillingPlan>
{
    public static bool TryRead(string? value, [NotNullWhen(true)] out BillingPlan? item)
    {
        item = new BillingPlan(value);
        return true;
    }

    public string? Write()
    {
        return Name;
    }
}
