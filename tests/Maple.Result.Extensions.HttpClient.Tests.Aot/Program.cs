// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Tests.Aot;
using Maple.Results.Extensions.HttpClient.Tests.Aot.TestingInfrastructure;

// Runs every scenario and prints its outcome; the exit code is 1 when a scenario fails.
var failedCount = 0;
foreach (var scenario in Scenarios.GetAll())
{
    var failure = await RunAsync(scenario);
    if (failure is null)
    {
        Console.WriteLine($"PASS {scenario.Name}");
        continue;
    }

    failedCount++;
    Console.WriteLine($"FAIL {scenario.Name}: {failure}");
}

Console.WriteLine(failedCount == 0
    ? "All scenarios passed."
    : $"{failedCount} scenario(s) failed.");

return failedCount == 0
    ? 0
    : 1;

static async Task<string?> RunAsync(Scenario scenario)
{
    try
    {
        await scenario.RunAsync();

        return null;
    }
    catch (ExpectationException exception)
    {
        return exception.Message;
    }
    catch (Exception exception)
    {
        return $"Unexpected {exception}";
    }
}
