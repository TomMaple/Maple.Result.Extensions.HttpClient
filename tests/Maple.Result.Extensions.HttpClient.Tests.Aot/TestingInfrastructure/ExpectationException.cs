// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.HttpClient.Tests.Aot.TestingInfrastructure;

/// <summary>
/// A failed assertion of <see cref="Expect" />.
/// </summary>
internal sealed class ExpectationException(string message) : Exception(message);
