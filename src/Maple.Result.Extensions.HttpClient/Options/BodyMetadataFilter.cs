// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Content;
using Maple.Results.Extensions.HttpClient.Helpers;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Options;

/// <summary>
///     The members of a problem details body that are kept as the metadata of its error: names, functions over the name, and types.
/// </summary>
/// <remarks>
///     <para>
///         It is the <see cref="MapleResultHttpClientOptions.MetadataFromBody" /> of the options and is empty by default: a member that is
///         not a standard one (<c>type</c>, <c>title</c>, <c>status</c>, <c>detail</c>, <c>instance</c>, <c>errors</c>,
///         <c>detailTemplated</c>) is dropped unless an entry accepts it. The exceptions are <c>traceId</c>, which is always kept; a member
///         that <see cref="MapleResultHttpClientOptions.ExtensionsFromBody" /> reads as an item; and the retry hint (<c>retryAfter</c> and
///         <c>retryable</c>), which becomes items, whatever the entries accept.
///     </para>
///     <para>
///         A member is kept when any entry accepts it, in whatever order the entries were added: a name matches it ignoring the case, and
///         a function is asked with its name. <c>Add(_ =&gt; true)</c> keeps every member. It becomes a raw member of the error
///         (<see cref="ErrorExtensionCollection.RawMembers" />), with its own name: a text, a number, a <see cref="bool" /> or
///         <see langword="null" /> as a plain .NET value, and an object or an array as a <see cref="JsonElement" />. Its texts are cut to
///         <see cref="MapleResultHttpClientOptions.MaxErrorTextLength" />. <c>error.GetMetadata()</c> and
///         <c>error.TryGetMetadata&lt;T&gt;()</c> read it, and so does <c>error.TryGet&lt;T&gt;()</c> for a public item with that name.
///     </para>
///     <para>
///         The body of another service is not trusted, and the metadata of an error goes wherever the error goes: into the logs, and into
///         the problem details that a service writes when it passes the error on. A member under a name that no entry knows (e.g., the
///         <c>exception</c> of the developer exception page of ASP.NET Core, with the headers of the request) is therefore dropped.
///     </para>
///     <para>
///         The filter becomes read-only together with its options; after that, the methods that change it throw an
///         <see cref="InvalidOperationException" />.
///     </para>
/// </remarks>
public sealed class BodyMetadataFilter
{
    #region consts

    private const string ReadOnlyMessage =
        "The members of the body are read-only, because their options were used or MakeReadOnly was called; create new options to change them.";

    #endregion

    #region fields

    private readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Func<string, bool>> _predicates = [];
    private readonly Dictionary<string, Func<JsonElement, JsonSerializerOptions, object?>> _valueReaders = new(StringComparer.OrdinalIgnoreCase);
    private volatile bool _isReadOnly;

    #endregion

    #region constructors

    internal BodyMetadataFilter()
    {
    }

    #endregion

    /// <summary>
    ///     Adds the names of members that are kept, e.g., <c>orderId</c>.
    /// </summary>
    /// <param name="memberNames">
    ///     The names of the members, given one by one or as a collection, which is read once; the names ignore the case. A name that is
    ///     added twice is kept once, and no name adds nothing. The names are checked and added one by one: when one is not valid, the
    ///     names before it stay added.
    /// </param>
    /// <exception cref="ArgumentNullException">If <paramref name="memberNames" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    ///     If one of the names is <see langword="null" />, empty or white space, starts or ends with white space, or matches (in any case) a
    ///     standard member of problem details (e.g., <c>type</c>, <c>title</c>, <c>status</c>).
    /// </exception>
    /// <exception cref="InvalidOperationException">If the options of the filter are read-only.</exception>
    public void Add(params IEnumerable<string> memberNames)
    {
        ArgumentNullException.ThrowIfNull(memberNames);
        EnsureMutable();

        foreach (var name in memberNames)
        {
            ExtensionMemberNames.Validate(name, nameof(memberNames));
            _names.Add(name);
        }
    }

    /// <summary>
    ///     Adds a function that tells whether a member is kept, from its name, e.g., <c>name =&gt; name.StartsWith("order")</c>, or
    ///     <c>_ =&gt; true</c> for every member.
    /// </summary>
    /// <param name="predicate">
    ///     The function: it gets the name of a member as the body spells it, and returns <see langword="true" /> to keep the member. It
    ///     is not asked about a standard member (in any case), a name that is blank or has white space at its ends, <c>traceId</c>, a retry
    ///     hint that is read or dropped, or a member that another entry or <see cref="MapleResultHttpClientOptions.ExtensionsFromBody" />
    ///     names. An exception that it throws is not caught.
    /// </param>
    /// <exception cref="ArgumentNullException">If <paramref name="predicate" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">If the options of the filter are read-only.</exception>
    public void Add(Func<string, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        EnsureMutable();

        _predicates.Add(predicate);
    }

    /// <summary>
    ///     Adds a member whose value is stored in the metadata as a <typeparamref name="T" />, deserialized with
    ///     <see cref="MapleResultHttpClientOptions.JsonSerializerOptions" />.
    /// </summary>
    /// <typeparam name="T">The type of the value, e.g., a class of the application.</typeparam>
    /// <param name="memberName">The name of the member, e.g., <c>address</c>; it ignores the case.</param>
    /// <remarks>
    ///     <para>
    ///         <c>error.TryGetMetadata&lt;T&gt;()</c> returns the value. A value that cannot be deserialized, and <c>null</c>, stay a raw member
    ///         of the error, as if only the name had been added. The entry wins over a name and a function that accept the member too.
    ///     </para>
    ///     <para>
    ///         A trimmed or Native AOT application needs the metadata of <typeparamref name="T" /> in the options, as for any type that it
    ///         reads: without it, mapping a response that has the member throws a <see cref="NotSupportedException" />.
    ///     </para>
    /// </remarks>
    /// <exception cref="ArgumentException">
    ///     If <paramref name="memberName" /> is not valid (see <see cref="Add(IEnumerable{string})" />), or was added with a type already.
    /// </exception>
    /// <exception cref="InvalidOperationException">If the options of the filter are read-only.</exception>
    public void Add<T>(string memberName)
    {
        EnsureMutable();
        ExtensionMemberNames.Validate(memberName, nameof(memberName));

        if (!_valueReaders.TryAdd(memberName, ReadValue<T>))
        {
            throw new ArgumentException(
                $"The member ‘{memberName}’ was added with a type already; the names ignore the case.",
                nameof(memberName));
        }
    }

    /// <summary>
    ///     Removes every entry: the names, the types and the functions.
    /// </summary>
    /// <remarks><c>traceId</c> is not an entry: it is still kept.</remarks>
    /// <exception cref="InvalidOperationException">If the options of the filter are read-only.</exception>
    public void Clear()
    {
        EnsureMutable();

        _names.Clear();
        _predicates.Clear();
        _valueReaders.Clear();
    }

    /// <summary>
    ///     Removes the name of a member, whether it was added with a type, without one, or both.
    /// </summary>
    /// <param name="memberName">The name of the member, e.g., <c>orderId</c>; it ignores the case.</param>
    /// <returns><see langword="true" /> if the name was removed; <see langword="false" /> if it was not added.</returns>
    /// <remarks>
    ///     A function has no name, so only <see cref="Clear" /> removes it: a member that a function accepts is still kept.
    /// </remarks>
    /// <exception cref="ArgumentNullException">If <paramref name="memberName" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">If the options of the filter are read-only.</exception>
    public bool Remove(string memberName)
    {
        ArgumentNullException.ThrowIfNull(memberName);
        EnsureMutable();

        // Both, as a member can be added with a type and without one.
        var isNameRemoved = _names.Remove(memberName);
        var isTypeRemoved = _valueReaders.Remove(memberName);

        return isNameRemoved
            || isTypeRemoved;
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
    ///     Adds the entries of the <paramref name="source" /> filter, which were checked when they were added, to the new filter of a copy of
    ///     the options (see <see cref="MapleResultHttpClientOptions.Copy" />).
    /// </summary>
    internal void CopyFrom(BodyMetadataFilter source)
    {
        _names.UnionWith(source._names);
        _predicates.AddRange(source._predicates);

        foreach (var (memberName, valueReader) in source._valueReaders)
            _valueReaders.Add(memberName, valueReader);
    }

    /// <summary>
    ///     Returns the function that reads the value of a member as its type, or <see langword="null" /> if the member has no type. The
    ///     function returns <see langword="null" /> for a value that cannot be read.
    /// </summary>
    internal Func<JsonElement, JsonSerializerOptions, object?>? FindValueReader(string memberName)
    {
        return _valueReaders.GetValueOrDefault(memberName);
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

    private static object? ReadValue<T>(JsonElement value, JsonSerializerOptions jsonSerializerOptions)
    {
        // Not the default value of T: for a value type, it would be stored as if the response had sent it.
        return JsonReader.TryRead<T>(value, jsonSerializerOptions, out var typedValue)
            ? typedValue
            : null;
    }

    #endregion
}
