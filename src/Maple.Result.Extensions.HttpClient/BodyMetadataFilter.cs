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
using System.Collections.Generic;

namespace Maple.Results.Extensions.HttpClient;

/// <summary>
///     The members of a problem details body that are stored in the metadata of its error: names, functions over the name, or both.
/// </summary>
/// <remarks>
///     <para>
///         It is the <see cref="MapleResultHttpClientOptions.MetadataFromBody" /> of the options and is empty by default: a member that is
///         not a standard one (<c>type</c>, <c>title</c>, <c>status</c>, <c>detail</c>, <c>instance</c>, <c>errors</c>,
///         <c>detailTemplated</c>) is stored only because an entry accepts it, apart from the keys that the package reads itself:
///         <c>traceId</c> always, and the retry hint (<c>retryable</c>, <c>retryAfterSeconds</c>, <c>retryAfterDate</c>) on the status
///         codes of <see cref="MapleResultHttpClientOptions.RetryAfterStatusCodes" />. The keys of <see cref="HttpErrorMetadataKeys" /> are
///         never read from a body: they describe the call of this client.
///     </para>
///     <para>
///         A member is kept when any entry accepts it, in whatever order the entries were added: a name matches it ignoring the case, and
///         a function is asked with its name. <c>Add(_ =&gt; true)</c> keeps every member. A member keeps its own name as the key, and
///         its value is read as a plain .NET value, with its texts cut to <see cref="MapleResultHttpClientOptions.MaxErrorTextLength" />.
///     </para>
///     <para>
///         The body of another service is not trusted, and the metadata of an error goes wherever the error goes: into the logs, and into
///         the problem details that a service writes when it passes the error on. A member under a name that no entry knows (e.g., the
///         <c>exception</c> of the developer exception page of ASP.NET Core, with the headers of the request) is therefore dropped.
///     </para>
///     <para>
///         The filter becomes read-only together with its options; after that, <see cref="Add(IEnumerable{string})" /> and
///         <see cref="Add(Func{string, bool})" /> throw an <see cref="InvalidOperationException" />.
///     </para>
/// </remarks>
public sealed class BodyMetadataFilter
{
    #region consts

    private const string ReadOnlyMessage =
        "The members of the body are read-only, because their options were used or MakeReadOnly was called; create new options to add an entry.";

    // The keys that the package decides about itself: it reads them (traceId, the retry hint, the status of problem details of a
    // success) or never reads them from a body.
    private static readonly FrozenSet<string> PackageKeys = new[]
    {
        HttpErrorMetadataKeys.ExceptionMessage,
        HttpErrorMetadataKeys.ExceptionType,
        HttpErrorMetadataKeys.ProblemStatusCode,
        HttpMetadataKeys.HttpRequestError,
        HttpMetadataKeys.HttpStatusCode,
        HttpMetadataKeys.TraceId,
        ResilienceMetadataKeys.RetryAfterDate,
        ResilienceMetadataKeys.RetryAfterSeconds,
        ResilienceMetadataKeys.Retryable
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    #endregion

    #region read-only fields

    private readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Func<string, bool>> _predicates = [];

    #endregion

    private volatile bool _isReadOnly;

    #region constructors

    internal BodyMetadataFilter()
    {
    }

    #endregion

    /// <summary>
    ///     Adds the names of members that are stored, e.g., <c>orderId</c>.
    /// </summary>
    /// <param name="memberNames">
    ///     The names of the members, given one by one or as a collection, which is read once; the names ignore the case. A name that is
    ///     added twice is kept once, and no name adds nothing. The names are checked and added one by one: when one is not valid, the
    ///     names before it stay added.
    /// </param>
    /// <exception cref="ArgumentNullException">If <paramref name="memberNames" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    ///     If one of the names is <see langword="null" />, empty or white space, starts or ends with white space, matches (in any case) a
    ///     member of problem details (e.g., <c>type</c>, <c>title</c>, <c>status</c>), or is a key that the package reads itself or never
    ///     reads from a body: <c>traceId</c>, a key of the retry hint (<c>retryable</c>, <c>retryAfterSeconds</c>, <c>retryAfterDate</c>)
    ///     or a key of <see cref="HttpErrorMetadataKeys" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">If the options of the filter are read-only.</exception>
    public void Add(params IEnumerable<string> memberNames)
    {
        ArgumentNullException.ThrowIfNull(memberNames);
        EnsureMutable();

        foreach (var name in memberNames)
        {
            ValidateMemberName(name, nameof(memberNames));
            _names.Add(name);
        }
    }

    /// <summary>
    ///     Adds a function that tells whether a member is stored, from its name, e.g., <c>name =&gt; name.StartsWith("order")</c>, or
    ///     <c>_ =&gt; true</c> for every member.
    /// </summary>
    /// <param name="predicate">
    ///     The function: it gets the name of a member as the body spells it, and returns <see langword="true" /> to store the member. It
    ///     is not asked about a standard member, a name that the core rejects as a key, or a key that the package reads itself or never
    ///     reads from a body (see <see cref="Add(IEnumerable{string})" />). An exception that it throws is not caught.
    /// </param>
    /// <exception cref="ArgumentNullException">If <paramref name="predicate" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">If the options of the filter are read-only.</exception>
    public void Add(Func<string, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        EnsureMutable();

        _predicates.Add(predicate);
    }

    #region internal methods

    /// <summary>
    ///     Returns whether an entry accepts the member: one of the names matches it (in any case), or one of the functions returns
    ///     <see langword="true" />.
    /// </summary>
    internal bool Accepts(string memberName)
    {
        if (_names.Contains(memberName))
            return true;

        foreach (var predicate in _predicates)
        {
            if (predicate(memberName))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Adds the names and the functions of the <paramref name="source" /> filter, which were checked when they were added, to the new
    ///     filter of a copy of the options (see <see cref="MapleResultHttpClientOptions.Copy" />).
    /// </summary>
    internal void CopyFrom(BodyMetadataFilter source)
    {
        _names.UnionWith(source._names);
        _predicates.AddRange(source._predicates);
    }

    /// <summary>
    ///     Returns whether the package decides about the member itself, so that no entry is asked: <c>traceId</c>, a key of the retry hint
    ///     or a key of <see cref="HttpErrorMetadataKeys" />, in any case.
    /// </summary>
    internal static bool IsPackageKey(string memberName)
    {
        return PackageKeys.Contains(memberName);
    }

    /// <summary>
    ///     Makes the filter read-only, with its options; calling it again does nothing.
    /// </summary>
    internal void MakeReadOnly()
    {
        _isReadOnly = true;
    }

    #endregion

    #region helper methods

    private void EnsureMutable()
    {
        if (_isReadOnly)
            throw new InvalidOperationException(ReadOnlyMessage);
    }

    private static void ValidateMemberName(string? memberName, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(memberName))
            throw new ArgumentException("The name of a member is empty or white space.", parameterName);

        if (char.IsWhiteSpace(memberName[0])
            || char.IsWhiteSpace(memberName[^1]))
        {
            throw new ArgumentException(
                $"The name ‘{memberName}’ starts or ends with white space, which the core rejects in a metadata key; remove the white space.",
                parameterName);
        }

        if (!Error.IsValidMetadataKey(memberName))
        {
            throw new ArgumentException(
                $"The name ‘{memberName}’ matches (case-insensitively) a standard member of problem details, which is a field of the "
                + "error and never metadata.",
                parameterName);
        }

        if (PackageKeys.Contains(memberName))
        {
            throw new ArgumentException(
                $"The name ‘{memberName}’ matches (case-insensitively) a key that the package decides about itself: ‘traceId’ is always "
                + "read; ‘retryable’, ‘retryAfterSeconds’ and ‘retryAfterDate’ are read on the status codes of RetryAfterStatusCodes; "
                + "‘problemStatusCode’ is the status member of problem details of a success; and ‘httpStatusCode’, ‘exceptionType’, "
                + "‘exceptionMessage’ and ‘httpRequestError’ are never read from a body, as they describe the call of this client.",
                parameterName);
        }
    }

    #endregion
}
