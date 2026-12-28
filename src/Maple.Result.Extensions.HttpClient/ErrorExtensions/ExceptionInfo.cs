// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.Helpers;
using Maple.Results.Extensions.HttpClient.Options;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.ErrorExtensions;

/// <summary>
///     The exception that an error of this package was created from.
/// </summary>
/// <remarks>
///     <para>
///         This is an extension item (see <see cref="IErrorExtension" />) of the errors for content that could not be read or deserialized, and
///         for a request without a response (see <see cref="HttpClientErrors" />). Read it with
///         <c>error.TryGet&lt;ExceptionInfo&gt;(out var exceptionInfo)</c>.
///     </para>
///     <para>
///         It is an internal item: a service that passes the error on does not write it into its response.
///     </para>
/// </remarks>
/// <param name="TypeName">The full name of the type of the exception, e.g., <c>System.Text.Json.JsonException</c>.</param>
/// <param name="Message">
///     The message of the exception, only with <see cref="MapleResultHttpClientOptions.IncludeExceptionMessage" /> and when it is not blank;
///     otherwise, <see langword="null" />.
/// </param>
/// <exception cref="ArgumentNullException">If the <paramref name="TypeName" /> is <see langword="null" />.</exception>
public sealed record ExceptionInfo(string TypeName, string? Message) : IErrorExtension<ExceptionInfo>
{
    #region consts

    private const string MessageMember = "message";
    private const string TypeNameMember = "typeName";

    #endregion

    /// <summary>
    ///     The message of the exception, only with <see cref="MapleResultHttpClientOptions.IncludeExceptionMessage" /> and when it is not
    ///     blank; otherwise, <see langword="null" />.
    /// </summary>
    public string? Message { get; } = Message;

    /// <summary>
    ///     The full name of the type of the exception, e.g., <c>System.Text.Json.JsonException</c>.
    /// </summary>
    public string TypeName { get; } = TypeName
        ?? throw new ArgumentNullException(nameof(TypeName));

    /// <summary>
    ///     Reads an item from the text that <see cref="Write" /> returned.
    /// </summary>
    /// <param name="value">The written text: a JSON object. A member with another name is ignored.</param>
    /// <param name="item">The item, or <see langword="null" /> if the <paramref name="value" /> cannot be read.</param>
    /// <returns><see langword="true" /> if the item was read; otherwise, <see langword="false" />. This method never throws.</returns>
    public static bool TryRead(string? value, [NotNullWhen(true)] out ExceptionInfo? item)
    {
        item = null;

        if (!JsonText.TryReadObject(value, out var element)
            || !TryReadText(element, TypeNameMember, out var typeName)
            || !TryReadText(element, MessageMember, out var message)
            || typeName is null)
        {
            return false;
        }

        item = new ExceptionInfo(typeName, message);

        return true;
    }

    /// <summary>
    ///     Writes the item as a text, e.g., <c>{"typeName":"System.Text.Json.JsonException"}</c>.
    /// </summary>
    /// <returns>The text, which <see cref="TryRead" /> reads back.</returns>
    public string Write()
    {
        return JsonText.WriteObject(this, static (writer, item) =>
        {
            writer.WriteString(TypeNameMember, item.TypeName);
            if (item.Message is not null)
                writer.WriteString(MessageMember, item.Message);
        });
    }

    #region helper methods

    /// <summary>
    ///     Reads a text; a member that is missing or <c>null</c> is <see langword="null" />.
    /// </summary>
    /// <returns><see langword="false" /> if the member is not a text, or a text that is not valid Unicode.</returns>
    private static bool TryReadText(JsonElement element, string memberName, out string? text)
    {
        text = null;

        if (!element.TryGetProperty(memberName, out var textElement)
            || textElement.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (textElement.ValueKind != JsonValueKind.String)
            return false;

        try
        {
            text = textElement.GetString();
        }
        catch (InvalidOperationException)
        {
            // An escaped lone surrogate, e.g., \ud800.
            return false;
        }

        return true;
    }

    #endregion
}
