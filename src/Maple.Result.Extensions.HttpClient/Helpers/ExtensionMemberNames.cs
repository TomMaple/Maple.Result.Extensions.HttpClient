// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.Resilience.Abstractions;
using Maple.Results.Http;
using System;
using System.Collections.Frozen;

namespace Maple.Results.Extensions.HttpClient.Helpers;

/// <summary>
///     The rules for the names of the extension members of problem details (<i>RFC 9457</i>, section 3.2) and for the keys of the metadata,
///     which are the same names. They are compared ignoring the case, as the core does.
/// </summary>
internal static class ExtensionMemberNames
{
    #region consts

    /// <summary>
    ///     <c>traceId</c>: the identifier of the trace that ASP.NET Core writes, the one extension member that is always kept.
    /// </summary>
    internal const string TraceId = "traceId";

    private static readonly FrozenSet<string> RetryHintNames = new[]
    {
        RetryAfter.MemberName,
        Retryable.MemberName
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenSet<string> StandardNames = new[]
    {
        ProblemDetailsMembers.Detail,
        ProblemDetailsMembers.DetailTemplated,
        ProblemDetailsMembers.Errors,
        ProblemDetailsMembers.Instance,
        ProblemDetailsMembers.Status,
        ProblemDetailsMembers.Title,
        ProblemDetailsMembers.Type
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    #endregion

    /// <summary>
    ///     Whether the name is one of the retry hint: <c>retryAfter</c> or <c>retryable</c>.
    /// </summary>
    internal static bool IsRetryHint(string name)
    {
        return RetryHintNames.Contains(name);
    }

    /// <summary>
    ///     Whether the name is a standard member of problem details in any case, which is a field of the error.
    /// </summary>
    internal static bool IsStandard(string name)
    {
        return StandardNames.Contains(name);
    }

    /// <summary>
    ///     Whether a member of a body with this name can be kept: it is not blank, has no white space at its ends and is not a standard
    ///     member (e.g., <c>Title</c>, which a client that ignores the case would take for the title).
    /// </summary>
    internal static bool IsValid(string name)
    {
        return !string.IsNullOrWhiteSpace(name)
            && !HasWhiteSpaceAtTheEnds(name)
            && !IsStandard(name);
    }

    /// <summary>
    ///     Rejects a name of the options that <see cref="IsValid" /> does not accept, so that no member could match it.
    /// </summary>
    /// <exception cref="ArgumentException">If the name is not valid.</exception>
    internal static void Validate(string? name, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("The name of a member is empty or white space.", parameterName);

        if (HasWhiteSpaceAtTheEnds(name))
        {
            throw new ArgumentException(
                $"The name ‘{name}’ starts or ends with white space. A name is not trimmed; remove the white space.",
                parameterName);
        }

        if (IsStandard(name))
        {
            throw new ArgumentException(
                $"The name ‘{name}’ matches (case-insensitively) a standard member of problem details, which is read into the error already.",
                parameterName);
        }
    }

    #region helper methods

    private static bool HasWhiteSpaceAtTheEnds(string name)
    {
        return char.IsWhiteSpace(name[0])
            || char.IsWhiteSpace(name[^1]);
    }

    #endregion
}
