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
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.ErrorExtensions;

/// <summary>
///     The status code of the HTTP response that an error was mapped from.
/// </summary>
/// <remarks>
///     <para>
///         This is an extension item (see <see cref="IErrorExtension" />) that every error mapped from a response has. Read it with
///         <c>error.TryGet&lt;HttpResponseStatus&gt;(out var status)</c>, or only the status code with
///         <see cref="ErrorHttpExtensions.TryGetHttpStatusCode" />.
///     </para>
///     <para>
///         It is an internal item: it describes the call of this client, so a service that passes the error on does not write it into its
///         response.
///     </para>
/// </remarks>
/// <param name="StatusCode">The status code of the response as it was received.</param>
/// <param name="ProblemStatusCode">
///     The <c>status</c> member (100 to 599) of the problem details of a response with a <b>success</b> status code, which
///     <see cref="MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError" /> maps to an error; otherwise, <see langword="null" />. An
///     error response has none: its status code decides, and the member is advisory (<i>RFC 9457</i>, section 3.1.2).
/// </param>
public sealed record HttpResponseStatus(HttpStatusCode StatusCode, HttpStatusCode? ProblemStatusCode) : IErrorExtension<HttpResponseStatus>
{
    #region consts

    private const string ProblemStatusCodeMember = "problemStatusCode";
    private const string StatusCodeMember = "statusCode";

    // The range of the status codes that an HttpResponseMessage can have.
    private const int MaxStatusCode = 999;
    private const int MinStatusCode = 0;

    #endregion

    /// <summary>
    ///     The <c>status</c> member (100 to 599) of the problem details of a response with a <b>success</b> status code; otherwise,
    ///     <see langword="null" />.
    /// </summary>
    public HttpStatusCode? ProblemStatusCode { get; } = ProblemStatusCode;

    /// <summary>
    ///     The status code of the response as it was received.
    /// </summary>
    public HttpStatusCode StatusCode { get; } = StatusCode;

    #region serialization

    /// <summary>
    ///     Reads an item from the text that <see cref="Write" /> returned.
    /// </summary>
    /// <param name="value">The written text: a JSON object. A member with another name is ignored.</param>
    /// <param name="item">The item, or <see langword="null" /> if the <paramref name="value" /> cannot be read.</param>
    /// <returns><see langword="true" /> if the item was read; otherwise, <see langword="false" />. This method never throws.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool TryRead(string? value, [NotNullWhen(true)] out HttpResponseStatus? item)
    {
        item = null;

        if (!ErrorExtensionSerializer.TryReadObject(value, out var element)
            || JsonElementReader.GetMember(element, StatusCodeMember) is not { } statusCodeElement
            || !TryReadStatusCode(statusCodeElement, out var statusCode))
        {
            return false;
        }

        HttpStatusCode? problemStatusCode = null;
        if (JsonElementReader.GetMember(element, ProblemStatusCodeMember) is { ValueKind: not JsonValueKind.Null } problemElement)
        {
            if (!TryReadStatusCode(problemElement, out var problemCode))
                return false;

            problemStatusCode = problemCode;
        }

        item = new HttpResponseStatus(statusCode, problemStatusCode);

        return true;
    }

    /// <summary>
    ///     Writes the item as a text, e.g., <c>{"statusCode":404}</c>.
    /// </summary>
    /// <returns>The text, which <see cref="TryRead" /> reads back.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public string Write()
    {
        return ErrorExtensionSerializer.WriteObject(this, static (writer, item) =>
        {
            writer.WriteNumber(StatusCodeMember, (int)item.StatusCode);
            if (item.ProblemStatusCode is { } problemStatusCode)
                writer.WriteNumber(ProblemStatusCodeMember, (int)problemStatusCode);
        });
    }

    private static bool TryReadStatusCode(JsonElement element, out HttpStatusCode statusCode)
    {
        statusCode = default;

        if (element.ValueKind != JsonValueKind.Number
            || !element.TryGetInt32(out var code)
            || code is < MinStatusCode or > MaxStatusCode)
        {
            return false;
        }

        statusCode = (HttpStatusCode)code;

        return true;
    }

    #endregion
}
