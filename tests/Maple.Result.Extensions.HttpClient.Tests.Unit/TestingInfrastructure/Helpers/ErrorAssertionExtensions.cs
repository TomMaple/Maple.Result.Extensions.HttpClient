// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.TestingInfrastructure.Helpers;

/// <summary>
/// Assertions on the extension items of an error.
/// </summary>
internal static class ErrorAssertionExtensions
{
    extension(Error error)
    {
        /// <summary>
        /// Asserts that the error has an item of the type, and returns it.
        /// </summary>
        internal T ShouldHaveItem<T>()
            where T : class, IErrorExtension<T>
        {
            error.TryGet<T>(out var item);
            item.ShouldNotBeNull($"The error has no {typeof(T).Name} item.");

            return item;
        }
    }
}
