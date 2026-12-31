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
using Maple.Results.Extensions.Resilience.Abstractions;
using Maple.Results.Http;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Mime;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.ProblemDetails;

/// <summary>
///     Reads a problem details body (<i>RFC 9457</i>) into the builder of an error, as <i>Reading problem details</i> of
///     <c>docs/problem-details.md</c> of the core describes.
/// </summary>
/// <remarks>
///     <para>
///         The body is parsed into a <see cref="JsonDocument" />, without reflection, so the reader works in a trimmed or Native AOT
///         application. The member names are the constants of <see cref="ProblemDetailsMembers" /> and are matched exactly; when a member
///         is repeated, the last one is read.
///     </para>
///     <para>
///         The builder has the error of the status code; each member that is read replaces a part of it, and a member that cannot be read
///         leaves that part as it is. A body that is not a <i>JSON</i> object leaves the builder unchanged. Nothing throws, apart from an
///         exception of the code of the caller (the naming policy, and the functions, the items and the types of
///         <see cref="MapleResultHttpClientOptions.ExtensionsFromBody" /> and <see cref="MapleResultHttpClientOptions.MetadataFromBody" />).
///     </para>
///     <para>
///         A member that is not a standard one is dropped, unless it is <c>traceId</c>, <c>retryAfter</c> or <c>retryable</c>, or accepted
///         by one of these options. Every text that becomes a part of the error is cut to
///         <see cref="MapleResultHttpClientOptions.MaxErrorTextLength" /> (<see cref="StringExtensions" />), and the pointers of the error
///         details are kept up to the total length of <see cref="MapleResultHttpClientOptions.MaxErrorPointersLength" />.
///     </para>
///     <para>
///         A text with the escape of a lone surrogate is a value that cannot be read, and a member with such a name is ignored
///         (<see cref="JsonElementReader" />).
///     </para>
/// </remarks>
internal static class ProblemDetailsReader
{
    #region consts

    // The structured syntax suffix of JSON (RFC 6839, section 3.1), e.g., application/problem+json; MediaTypeNames has no constant of it.
    private const string JsonMediaTypeSuffix = "+json";

    // The characters of a URI besides letters, digits, % and # (RFC 3986, section 2): unreserved, sub-delims, ":", "@", "/" and "?".
    private const string UriCharacters = "-._~!$&'()*+,;=:@/?";

    #endregion

    /// <summary>
    ///     Whether the body is read as problem details: its media type is <c>application/json</c> or has the <c>+json</c> suffix (e.g.,
    ///     <c>application/problem+json</c>), or the response has no <c>Content-Type</c> and the body starts with <c>{</c>.
    /// </summary>
    /// <param name="content">The content of the response, for its <c>Content-Type</c> header.</param>
    /// <param name="text">The body as text.</param>
    internal static bool CanRead(HttpContent content, string text)
    {
        var mediaType = content.Headers.ContentType?.MediaType;
        if (mediaType is null)
        {
            return text
                .AsSpan()
                .TrimStart(" \t\r\n")
                .StartsWith('{');
        }

        return mediaType.Equals(MediaTypeNames.Application.Json, StringComparison.OrdinalIgnoreCase)
            || mediaType.EndsWith(JsonMediaTypeSuffix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Whether the media type of the content is exactly <c>application/problem+json</c>, its case and its parameters ignored: the
    ///     problem details of a success that <see cref="MapleResultHttpClientOptions.MapSuccessProblemDetailsAsError" /> maps to an error.
    /// </summary>
    /// <remarks>
    ///     Unlike <see cref="CanRead" />, neither <c>application/json</c>, another <c>+json</c> type nor the body counts: they are those of
    ///     a normal success body, which often has members named <c>title</c>, <c>status</c> or <c>type</c>.
    /// </remarks>
    /// <param name="content">The content of the response, for its <c>Content-Type</c> header.</param>
    internal static bool IsProblemJson(HttpContent content)
    {
        return string.Equals(content.Headers.ContentType?.MediaType, MediaTypeNames.Application.ProblemJson, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Reads the members of the body into the builder.
    /// </summary>
    /// <param name="text">The body as text.</param>
    /// <param name="builder">The builder with the error of the status code.</param>
    /// <param name="requestUri">The URI of the request, against which a relative <c>type</c> or <c>instance</c> is resolved.</param>
    /// <param name="options">
    ///     The options: the naming policy of the keys of the <c>errors</c> object of ASP.NET Core, the members that become extension
    ///     items or metadata, and the greatest length of a text.
    /// </param>
    internal static void Read(string text, ErrorBuilder builder, Uri? requestUri, MapleResultHttpClientOptions options)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            // Not JSON (or nested deeper than the reader allows): the error of the status code stays.
            return;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
                ReadMembers(root, builder, requestUri, options);
        }
    }

    /// <summary>
    ///     Reads the <c>status</c> member of problem details of a success, before the error is mapped: it gives the category, the title
    ///     and the retry hint of the error, as the status code of an error response does.
    /// </summary>
    /// <param name="text">The body as text.</param>
    /// <returns>
    ///     The status code, when the member is a whole number from 100 to 599; when it is repeated, the last one. Otherwise, and for a body
    ///     that is not a <i>JSON</i> object, <see langword="null" />.
    /// </returns>
    /// <remarks>The body is parsed again by <see cref="Read" /> or as the error body of the caller; this happens only for such a response.</remarks>
    internal static HttpStatusCode? ReadStatus(string text)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            // Not JSON (or nested deeper than the reader allows): no status.
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return null;

            int? status = null;
            foreach (var member in root.EnumerateObject())
            {
                if (JsonElementReader.HasName(member, ProblemDetailsMembers.Status))
                    status = ReadWholeNumber(member.Value);
            }

            return status is { } code
                && HttpStatusCodeRanges.IsStatusCode(code)
                    ? (HttpStatusCode)code
                    : null;
        }
    }

    #region helper methods

    /// <summary>
    ///     Returns the URI of the request without its user information and its query, against which a relative reference is resolved.
    /// </summary>
    private static Uri CreateBaseUri(Uri requestUri)
    {
        // Both can hold credentials (e.g., an API key), and the error is logged and sent on. The reference #x would keep the two, and any
        // other one the user information. Uri.GetComponents throws for a Uri that is not canonicalized; UriBuilder does not.
        var baseUriBuilder = new UriBuilder(requestUri)
        {
            UserName = string.Empty,
            Password = string.Empty,
            Query = string.Empty
        };

        return baseUriBuilder.Uri;
    }

    /// <summary>
    ///     Returns the text of a string, cut to the <paramref name="maxLength" />, or <see langword="null" /> if the element is missing, not a
    ///     string that can be read, or blank (also after the cut).
    /// </summary>
    private static string? GetText(JsonElement? element, int? maxLength)
    {
        if (element is not { } textElement)
            return null;

        var text = JsonElementReader
            .GetText(textElement)
            ?.Truncate(maxLength);

        return string.IsNullOrWhiteSpace(text)
            ? null
            : text;
    }

    /// <summary>
    ///     Whether the text is a relative-path reference (<i>RFC 3986</i>, section 4.2), e.g., <c>out-of-credit</c>, <c>../probs/x</c> or
    ///     <c>#x</c>: not a reference with a scheme, not one that starts with <c>/</c>, and only with the characters of a URI.
    /// </summary>
    /// <remarks>
    ///     <see cref="Uri.IsWellFormedUriString" /> is not used: it rejects a reference with only a fragment (<c>#x</c>), and
    ///     <see cref="Uri.TryCreate(Uri, string, out Uri)" /> escapes what is not allowed (e.g., a space) instead of rejecting it.
    /// </remarks>
    private static bool IsRelativePathReference(string text)
    {
        if (text.StartsWith('/'))
            return false;

        // A colon before the first /, ? or # makes a scheme (RFC 3986, section 4.2), e.g., http: or tag:.
        var end = text.AsSpan().IndexOfAny(":/?#");
        if (end >= 0
            && text[end] == ':')
        {
            return false;
        }

        var hasFragment = false;
        for (var i = 0; i < text.Length; i++)
        {
            var character = text[i];
            if (character == '%')
            {
                // A percent-encoded octet: % and two hexadecimal digits.
                if (i + 2 >= text.Length
                    || !char.IsAsciiHexDigit(text[i + 1])
                    || !char.IsAsciiHexDigit(text[i + 2]))
                {
                    return false;
                }

                i += 2;
            }
            else if (character == '#')
            {
                if (hasFragment)
                    return false;

                hasFragment = true;
            }
            else if (!char.IsAsciiLetterOrDigit(character)
                     && !UriCharacters.Contains(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     Reads the extension members, the last one of each name (the names ignore the case, as those of the raw members of the core do).
    /// </summary>
    /// <remarks>
    ///     The values with a type are stored last: a <see cref="Metadata" /> item hides the raw members that are added after it from the
    ///     metadata of the error.
    /// </remarks>
    private static void ReadExtensionMembers(Dictionary<string, JsonProperty> members, ErrorBuilder builder, MapleResultHttpClientOptions options)
    {
        var typedValues = new List<KeyValuePair<string, object?>>();

        foreach (var member in members.Values)
        {
            var name = member.Name;
            if (!ExtensionMemberNames.IsValid(name))
                continue;

            // Unlike the headers, the hint of the body is a part of the problem, so it does not depend on the status code.
            if (ExtensionMemberNames.IsRetryHint(name)
                && TryReadRetryHint(name, member.Value, builder))
            {
                continue;
            }

            var itemReader = options.ExtensionsFromBody.FindReader(name);
            var typedValueReader = options.MetadataFromBody.FindValueReader(name);
            var isKept = itemReader is not null
                || typedValueReader is not null
                || string.Equals(name, ExtensionMemberNames.TraceId, StringComparison.OrdinalIgnoreCase)
                || options.MetadataFromBody.Accepts(name);

            var isRead = isKept
                && !JsonElementReader.HasLoneSurrogate(member.Value);

            if (!isRead)
                continue;

            var value = JsonValueConverter.CutTexts(member.Value, options.MaxErrorTextLength);
            if (itemReader is not null)
            {
                if (itemReader(value, builder, options.JsonSerializerOptions))
                    continue;
            }
            else if (typedValueReader?.Invoke(value, options.JsonSerializerOptions) is { } typedValue)
            {
                var typedMember = new KeyValuePair<string, object?>(name, typedValue);
                typedValues.Add(typedMember);

                continue;
            }

            var rawValue = JsonValueConverter.ConvertToRawValue(value);
            builder.SetRawMember(name, rawValue);
        }

        if (typedValues.Count > 0)
            builder.WithMetadata(typedValues);
    }

    private static void ReadMembers(JsonElement root, ErrorBuilder builder, Uri? requestUri, MapleResultHttpClientOptions options)
    {
        var maxLength = options.MaxErrorTextLength;
        JsonElement? typeElement = null;
        JsonElement? titleElement = null;
        JsonElement? detailElement = null;
        JsonElement? instanceElement = null;
        JsonElement? errorsElement = null;
        JsonElement? detailTemplatedElement = null;
        var extensionMembers = new Dictionary<string, JsonProperty>(StringComparer.OrdinalIgnoreCase);

        foreach (var member in root.EnumerateObject())
        {
            if (!JsonElementReader.TryGetName(member, out var name))
                continue;

            switch (name)
            {
                case ProblemDetailsMembers.Type:
                    typeElement = member.Value;
                    break;

                case ProblemDetailsMembers.Title:
                    titleElement = member.Value;
                    break;

                case ProblemDetailsMembers.Status:
                    // The status code of the response decides the category; the status member is advisory (RFC 9457, section 3.1.2).
                    // Problem details of a success are the exception, and ReadStatus has read it before.
                    break;

                case ProblemDetailsMembers.Detail:
                    detailElement = member.Value;
                    break;

                case ProblemDetailsMembers.Instance:
                    instanceElement = member.Value;
                    break;

                case ProblemDetailsMembers.Errors:
                    errorsElement = member.Value;
                    break;

                case ProblemDetailsMembers.DetailTemplated:
                    detailTemplatedElement = member.Value;
                    break;

                default:
                    // Removed first, so that the last one is also the last in the order.
                    extensionMembers.Remove(name);
                    extensionMembers.Add(name, member);
                    break;
            }
        }

        var typeUri = ReadUri(typeElement, requestUri);
        if (typeUri is not null)
            builder.WithTypeUri(typeUri.Value);

        var title = GetText(titleElement, maxLength);
        if (title is not null)
            builder.WithTitle(title);

        var detail = GetText(detailElement, maxLength);
        if (detail is not null)
            builder.WithDetail(detail);

        var instanceUri = ReadUri(instanceElement, requestUri);
        if (instanceUri is not null)
            builder.WithInstanceUri(instanceUri);

        if (errorsElement is { } errors)
        {
            var errorDetails = ErrorDetailsReader.Read(errors, options.ErrorKeyNamingPolicy, maxLength, options.MaxErrorPointersLength);
            foreach (var errorDetail in errorDetails)
                builder.AddErrorDetail(errorDetail);
        }

        var detailTemplated = detailTemplatedElement is { } detailTemplatedValue
            ? TemplatedMessageReader.Read(detailTemplatedValue, maxLength)
            : null;

        if (detailTemplated is not null)
            builder.WithDetailTemplated(detailTemplated);

        ReadExtensionMembers(extensionMembers, builder, options);
    }

    /// <summary>
    ///     Reads a <c>type</c> or an <c>instance</c> with <see cref="ErrorUri.TryParse" />; a relative-path reference (e.g.,
    ///     <c>out-of-credit</c>) is resolved against the URI of the request (<i>RFC 3986</i>, section 5), without the user information and
    ///     the query of that URI.
    /// </summary>
    /// <returns>The URI, or <see langword="null" /> if the member is missing, blank, not a string or not a URI reference.</returns>
    private static ErrorUri? ReadUri(JsonElement? element, Uri? requestUri)
    {
        // An identifier is not cut: a part of a URI is a different URI.
        var text = GetText(element, null);
        if (text is null)
            return null;

        if (ErrorUri.TryParse(text, out var errorUri))
            return errorUri;

        if (requestUri is not { IsAbsoluteUri: true }
            || !IsRelativePathReference(text))
        {
            return null;
        }

        var baseUri = CreateBaseUri(requestUri);
        if (!Uri.TryCreate(baseUri, text, out var resolvedUri))
            return null;

        return ErrorUri.TryParse(resolvedUri.AbsoluteUri, out var resolvedErrorUri)
            ? resolvedErrorUri
            : null;
    }

    /// <summary>
    ///     Reads a <i>JSON</i> number that is a whole number in the range of an <see cref="int" /> (e.g., not <c>409.5</c> or <c>4.09e2</c>).
    /// </summary>
    private static int? ReadWholeNumber(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number
            && element.TryGetInt32(out var number))
        {
            return number;
        }

        return null;
    }

    /// <summary>
    ///     Reads a member of the retry hint as its item.
    /// </summary>
    /// <returns><see langword="false" /> if the value cannot be read; the builder is unchanged then.</returns>
    private static bool TryReadRetryHint(string name, JsonElement value, ErrorBuilder builder)
    {
        if (string.Equals(name, Retryable.MemberName, StringComparison.OrdinalIgnoreCase))
        {
            if (!Retryable.TryReadValue(value, out var retryable))
                return false;

            builder.Set(retryable);

            return true;
        }

        if (!RetryAfter.TryReadValue(value, out var retryAfter))
            return false;

        builder.Set(retryAfter);

        return true;
    }

    #endregion
}
