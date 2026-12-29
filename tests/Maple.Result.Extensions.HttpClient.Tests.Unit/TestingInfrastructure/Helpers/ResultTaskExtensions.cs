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
/// Reads the error of a result that is not awaited yet, so that overloads with different results have one type in the test data.
/// </summary>
internal static class ResultTaskExtensions
{
    extension(Task<Result> resultTask)
    {
        internal async Task<Error?> GetErrorAsync()
        {
            var result = await resultTask;

            return result.Error;
        }
    }

    extension<T>(Task<Result<T>> resultTask)
    {
        internal async Task<Error?> GetErrorAsync()
        {
            var result = await resultTask;

            return result.Error;
        }
    }
}
