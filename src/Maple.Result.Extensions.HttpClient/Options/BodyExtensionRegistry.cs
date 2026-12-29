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
using Maple.Results.Extensions.HttpClient.ProblemDetails;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.Options;

/// <summary>
///     Reads a member of a problem details body into the builder of an error.
/// </summary>
/// <param name="value">The value of the member.</param>
/// <param name="builder">The builder of the error.</param>
/// <param name="jsonSerializerOptions">The options that read the types of the caller.</param>
/// <returns><see langword="false" /> if the value cannot be read; the builder is unchanged then.</returns>
internal delegate bool BodyExtensionReader(JsonElement value, ErrorBuilder builder, JsonSerializerOptions jsonSerializerOptions);

/// <summary>
///     The members of a problem details body that are read as extension items of the error (see <see cref="IErrorExtension" />).
/// </summary>
/// <remarks>
///     <para>
///         It is the <see cref="MapleResultHttpClientOptions.ExtensionsFromBody" /> of the options and is empty by default. A member that is
///         read as an item is in no other place of the error: <see cref="MapleResultHttpClientOptions.MetadataFromBody" /> is not asked about it.
///     </para>
///     <para>
///         The names ignore the case. A value that cannot be read as the item (e.g., another service sends a text instead of an object) stays
///         among the <see cref="ErrorExtensionCollection.RawMembers" /> of the error, and nothing throws. The texts of a value are cut to
///         <see cref="MapleResultHttpClientOptions.MaxErrorTextLength" /> before it is read.
///     </para>
///     <para>
///         The retry hint (<c>retryAfter</c> and <c>retryable</c>) is read by the package itself; adding its items changes nothing.
///     </para>
///     <para>
///         The registry becomes read-only together with its options; after that, its methods throw an <see cref="InvalidOperationException" />.
///     </para>
/// </remarks>
public sealed class BodyExtensionRegistry
{
    #region consts

    private const string ReadOnlyMessage =
        "The items of the body are read-only, because their options were used or MakeReadOnly was called; create new options to change them.";

    #endregion

    #region fields

    private readonly Dictionary<string, BodyExtensionReader> _readers = new(StringComparer.OrdinalIgnoreCase);
    private volatile bool _isReadOnly;

    #endregion

    #region constructors

    internal BodyExtensionRegistry()
    {
    }

    #endregion

    /// <summary>
    ///     Adds a public item, which is read from the member that has its name (<see cref="IPublicErrorExtension{TSelf}.MemberName" />), with
    ///     its own method (<see cref="IPublicErrorExtension{TSelf}.TryReadValue" />).
    /// </summary>
    /// <typeparam name="T">The type of the item.</typeparam>
    /// <remarks>
    ///     The method gets a plain value for a text, a number, a <see cref="bool" /> or <c>null</c>, and a <see cref="JsonElement" /> for an
    ///     object or an array. An exception that it throws is not caught.
    /// </remarks>
    /// <exception cref="ArgumentException">
    ///     If the name of the item is not valid for a member (see <see cref="Add{T}(string)" />) or was added already, or the item is
    ///     <see cref="Metadata" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">If the options of the registry are read-only.</exception>
    public void Add<T>()
        where T : class, IPublicErrorExtension<T>
    {
        AddReader<T>(T.MemberName, nameof(T), static (value, builder, _) =>
        {
            var plainValue = JsonValueConverter.ConvertToRawValue(value);

            return T.TryReadValue(plainValue, out var item)
                && TrySetItem(builder, item);
        });
    }

    /// <summary>
    ///     Adds an item that is deserialized from a member, with <see cref="MapleResultHttpClientOptions.JsonSerializerOptions" />.
    /// </summary>
    /// <typeparam name="T">The type of the item.</typeparam>
    /// <param name="memberName">The name of the member, e.g., <c>plan</c>.</param>
    /// <remarks>
    ///     A trimmed or Native AOT application needs the metadata of <typeparamref name="T" /> in the options, as for any type that it reads:
    ///     without it, mapping a response that has the member throws a <see cref="NotSupportedException" />.
    /// </remarks>
    /// <exception cref="ArgumentException">
    ///     If <paramref name="memberName" /> is <see langword="null" />, empty or white space, starts or ends with white space, matches (in
    ///     any case) a standard member of problem details (e.g., <c>title</c>, <c>errors</c>) or was added already, or the item is
    ///     <see cref="Metadata" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">If the options of the registry are read-only.</exception>
    public void Add<T>(string memberName)
        where T : class, IErrorExtension<T>
    {
        AddReader<T>(memberName, nameof(memberName), static (value, builder, jsonSerializerOptions) =>
            JsonReader.TryRead<T>(value, jsonSerializerOptions, out var item)
            && TrySetItem(builder, item));
    }

    /// <summary>
    ///     Adds an item that a function creates from a member.
    /// </summary>
    /// <typeparam name="T">The type of the item.</typeparam>
    /// <param name="memberName">The name of the member, e.g., <c>plan</c>.</param>
    /// <param name="map">
    ///     The function: it gets the value of the member, which stays valid after the call, and returns the item, or <see langword="null" /> if
    ///     the value is not one. The value comes from another service, so it can be of any kind; an exception that the function throws is not
    ///     caught.
    /// </param>
    /// <exception cref="ArgumentNullException">If <paramref name="map" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">If <paramref name="memberName" /> is not valid (see <see cref="Add{T}(string)" />).</exception>
    /// <exception cref="InvalidOperationException">If the options of the registry are read-only.</exception>
    public void Add<T>(string memberName, Func<JsonElement, T?> map)
        where T : class, IErrorExtension<T>
    {
        ArgumentNullException.ThrowIfNull(map);

        AddReader<T>(memberName, nameof(memberName), (value, builder, _) =>
        {
            var item = map(value);

            return TrySetItem(builder, item);
        });
    }

    /// <summary>
    ///     Removes every item, so that no member is read as one.
    /// </summary>
    /// <exception cref="InvalidOperationException">If the options of the registry are read-only.</exception>
    public void Clear()
    {
        EnsureMutable();

        _readers.Clear();
    }

    /// <summary>
    ///     Removes the item of a member, which is then read as any other member.
    /// </summary>
    /// <param name="memberName">
    ///     The name of the member, e.g., <c>plan</c>; it ignores the case. A public item that was added without a name has the one of
    ///     <see cref="IPublicErrorExtension{TSelf}.MemberName" />.
    /// </param>
    /// <returns><see langword="true" /> if the item was removed; <see langword="false" /> if the member was not read as one.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="memberName" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">If the options of the registry are read-only.</exception>
    public bool Remove(string memberName)
    {
        ArgumentNullException.ThrowIfNull(memberName);
        EnsureMutable();

        return _readers.Remove(memberName);
    }

    #region internal methods

    /// <summary>
    ///     Adds the items of the <paramref name="source" /> registry, which were checked when they were added, to the new registry of a copy of
    ///     the options (see <see cref="MapleResultHttpClientOptions.Copy" />).
    /// </summary>
    internal void CopyFrom(BodyExtensionRegistry source)
    {
        foreach (var (memberName, reader) in source._readers)
            _readers.Add(memberName, reader);
    }

    /// <summary>
    ///     Returns the reader of the item of a member, or <see langword="null" /> if the member is not read as an item.
    /// </summary>
    internal BodyExtensionReader? FindReader(string memberName)
    {
        return _readers.GetValueOrDefault(memberName);
    }

    /// <summary>
    ///     Makes the registry read-only, with its options; calling it again does nothing.
    /// </summary>
    internal void MakeReadOnly()
    {
        _isReadOnly = true;
    }

    #endregion

    #region helper methods

    private void AddReader<T>(string memberName, string parameterName, BodyExtensionReader reader)
        where T : class, IErrorExtension<T>
    {
        EnsureMutable();
        ExtensionMemberNames.Validate(memberName, parameterName);

        // A Metadata item hides the raw members (e.g., traceId) from the metadata of the error.
        if (typeof(T) == typeof(Metadata))
        {
            throw new ArgumentException(
                $"The item ‘{nameof(Metadata)}’ is not read from one member; add the names of the members to MetadataFromBody.",
                parameterName);
        }

        if (!_readers.TryAdd(memberName, reader))
            throw new ArgumentException($"The member ‘{memberName}’ is read as an item already; the names ignore the case.", parameterName);
    }

    private void EnsureMutable()
    {
        if (_isReadOnly)
            throw new InvalidOperationException(ReadOnlyMessage);
    }

    private static bool TrySetItem<T>(ErrorBuilder builder, T? item)
        where T : class, IErrorExtension<T>
    {
        if (item is null)
            return false;

        builder.Set(item);

        return true;
    }

    #endregion
}
