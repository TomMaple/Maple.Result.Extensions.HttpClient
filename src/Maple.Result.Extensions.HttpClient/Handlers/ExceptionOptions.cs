// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Options;
using System;
using System.Runtime.CompilerServices;

namespace Maple.Results.Extensions.HttpClient.Handlers;

/// <summary>
///     The options of the request that an exception passed in the handler of <c>AddMapleResult</c>, so that a method of
///     <see cref="HttpResponseMessageTaskExtensions" /> on the task of the request finds the options of the client without a response.
/// </summary>
/// <remarks>
///     An entry lives as long as its exception (<see cref="ConditionalWeakTable{TKey,TValue}" />): the table keeps neither the exception
///     nor the options alive.
/// </remarks>
internal static class ExceptionOptions
{
    #region consts

    private static readonly ConditionalWeakTable<Exception, MapleResultHttpClientOptions> OptionsByException = new();

    #endregion

    /// <summary>
    ///     Returns the options that were remembered for the <paramref name="exception" /> or for one of its inner exceptions, as
    ///     <see cref="System.Net.Http.HttpClient" /> and other handlers wrap the exception that passed the handler (e.g., in the
    ///     <see cref="System.Threading.Tasks.TaskCanceledException" /> of a timeout); <see langword="null" /> without any.
    /// </summary>
    internal static MapleResultHttpClientOptions? Find(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (OptionsByException.TryGetValue(current, out var options))
                return options;
        }

        return null;
    }

    /// <summary>
    ///     Remembers the <paramref name="options" /> for the <paramref name="exception" />, replacing earlier ones.
    /// </summary>
    /// <returns>
    ///     Always <see langword="false" />, so that an exception filter that calls it lets the exception pass as it is: not caught and not
    ///     thrown again, with its stack trace.
    /// </returns>
    internal static bool Remember(Exception exception, MapleResultHttpClientOptions options)
    {
        OptionsByException.AddOrUpdate(exception, options);

        return false;
    }
}
