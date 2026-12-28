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
using System.Collections.Generic;
using System.Threading;

namespace Maple.Results.Extensions.HttpClient.Handlers;

/// <summary>
///     The options of one <c>AddMapleResult</c> with a function that sets them: a copy of the options of the earlier registration of the
///     client (e.g., in <c>ConfigureHttpClientDefaults</c>), or new options, changed by the function and made read-only.
/// </summary>
/// <remarks>
///     The options are created once for each earlier options, not for each handler: the handlers of a client are created again when their
///     lifetime ends. A registration has the same earlier registration for every client that it applies to, so there is one entry in
///     practice.
/// </remarks>
internal sealed class ConfiguredOptions(Action<MapleResultHttpClientOptions> configure)
{
    #region consts

    // The key of the options of a registration without an earlier one.
    private static readonly object NoEarlierOptions = new();

    #endregion

    #region read-only fields

    private readonly Lock _lock = new();
    private readonly Dictionary<object, MapleResultHttpClientOptions> _optionsByEarlierOptions = new(ReferenceEqualityComparer.Instance);

    #endregion

    /// <summary>
    ///     Returns the options that start from the <paramref name="earlierOptions" />, or from new options when there are none.
    /// </summary>
    internal MapleResultHttpClientOptions GetOrCreate(MapleResultHttpClientOptions? earlierOptions)
    {
        var key = (object?)earlierOptions ?? NoEarlierOptions;
        lock (_lock)
        {
            if (!_optionsByEarlierOptions.TryGetValue(key, out var options))
            {
                options = Create(earlierOptions);
                _optionsByEarlierOptions.Add(key, options);
            }

            return options;
        }
    }

    #region helper methods

    private MapleResultHttpClientOptions Create(MapleResultHttpClientOptions? earlierOptions)
    {
        var options = earlierOptions?.Copy() ?? new MapleResultHttpClientOptions();
        configure(options);
        options.MakeReadOnly();

        return options;
    }

    #endregion
}
