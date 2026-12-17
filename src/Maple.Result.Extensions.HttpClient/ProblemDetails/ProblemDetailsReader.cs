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
using Maple.Results.Extensions.Resilience.Abstractions;
using Maple.Results.Http;
using System;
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
///         exception of the naming policy or of a function of <see cref="MapleResultHttpClientOptions.MetadataFromBody" /> of the caller.
///     </para>
///     <para>
///         A member that is not a standard one becomes metadata only when a rule of <see cref="ShouldStore" /> keeps it, and every text that
///         becomes a part of the error is cut to <see cref="MapleResultHttpClientOptions.MaxErrorTextLength" /> (<see cref="StringExtensions" />).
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
    /// <param name="statusCode">
    ///     The status code that the error maps from (of the response, or the <c>status</c> member of problem details of a success), which
    ///     decides whether the retry hint of the body is read.
    /// </param>
    /// <param name="options">
    ///     The options: the naming policy of the keys of the <c>errors</c> object of ASP.NET Core, the members that become metadata and the
    ///     greatest length of a text.
    /// </param>
    internal static void Read(string text, ErrorBuilder builder, Uri? requestUri, HttpStatusCode statusCode, MapleResultHttpClientOptions options)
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
                ReadMembers(root, builder, requestUri, statusCode, options);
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
                if (member.NameEquals(ProblemDetailsMembers.Status))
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
    ///     Adds an extension member to the metadata, under its own name, when <see cref="ShouldStore" /> keeps it; a key that the core rejects
    ///     (e.g., blank, with white space at the ends, or a reserved member in another case such as <c>Title</c>) is dropped first.
    /// </summary>
    private static void AddMetadata(ErrorBuilder builder, JsonProperty member, HttpStatusCode statusCode, MapleResultHttpClientOptions options)
    {
        var name = member.Name;
        if (!Error.IsValidMetadataKey(name)
            || !ShouldStore(name, statusCode, options))
        {
            return;
        }

        var value = JsonValueConverter.ConvertToValue(member.Value, options.MaxErrorTextLength);
        builder.WithMetadata(name, value);
    }

    /// <summary>
    ///     Returns the text of a string, cut to the <paramref name="maxLength" />, or <see langword="null" /> if the element is missing, not a
    ///     string, or blank (also after the cut).
    /// </summary>
    private static string? GetText(JsonElement? element, int? maxLength)
    {
        if (element is not { ValueKind: JsonValueKind.String } textElement)
            return null;

        var text = textElement
            .GetString()!
            .Truncate(maxLength);

        return string.IsNullOrWhiteSpace(text)
            ? null
            : text;
    }

    private static bool IsRetryHintKey(string memberName)
    {
        return string.Equals(memberName, ResilienceMetadataKeys.Retryable, StringComparison.OrdinalIgnoreCase)
               || string.Equals(memberName, ResilienceMetadataKeys.RetryAfterSeconds, StringComparison.OrdinalIgnoreCase)
               || string.Equals(memberName, ResilienceMetadataKeys.RetryAfterDate, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Returns whether an extension member becomes metadata: <c>traceId</c> always; the retry hint (<c>retryable</c>,
    ///     <c>retryAfterSeconds</c>, <c>retryAfterDate</c>) on the status codes of <see cref="MapleResultHttpClientOptions.RetryAfterStatusCodes" />;
    ///     a key of <see cref="HttpErrorMetadataKeys" /> never, as it describes the call of this client; any other member when
    ///     <see cref="MapleResultHttpClientOptions.MetadataFromBody" /> accepts it. The names are compared ignoring the case.
    /// </summary>
    private static bool ShouldStore(string memberName, HttpStatusCode statusCode, MapleResultHttpClientOptions options)
    {
        if (string.Equals(memberName, HttpMetadataKeys.TraceId, StringComparison.OrdinalIgnoreCase))
            return true;

        // A hint makes any error retryable, so it is read only where the headers of the hint are.
        if (IsRetryHintKey(memberName))
            return options.RetryAfterStatusCodes.Contains(statusCode);

        if (BodyMetadataFilter.IsPackageKey(memberName))
            return false;

        return options.MetadataFromBody.Accepts(memberName);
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

    private static void ReadMembers(JsonElement root, ErrorBuilder builder, Uri? requestUri, HttpStatusCode statusCode, MapleResultHttpClientOptions options)
    {
        var maxLength = options.MaxErrorTextLength;
        JsonElement? typeElement = null;
        JsonElement? titleElement = null;
        JsonElement? detailElement = null;
        JsonElement? instanceElement = null;
        JsonElement? errorsElement = null;
        JsonElement? detailTemplatedElement = null;

        foreach (var member in root.EnumerateObject())
        {
            switch (member.Name)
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
                    AddMetadata(builder, member, statusCode, options);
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
            var errorDetails = ErrorDetailsReader.Read(errors, options.ErrorKeyNamingPolicy, maxLength);
            foreach (var errorDetail in errorDetails)
                builder.AddErrorDetail(errorDetail);
        }

        var detailTemplated = detailTemplatedElement is { } detailTemplatedValue
            ? TemplatedMessageReader.Read(detailTemplatedValue, maxLength)
            : null;

        if (detailTemplated is not null)
            builder.WithDetailTemplated(detailTemplated);
    }

    /// <summary>
    ///     Reads a <c>type</c> or an <c>instance</c> with <see cref="ErrorUri.TryParse" />; a relative-path reference (e.g.,
    ///     <c>out-of-credit</c>) is resolved against the URI of the request (<i>RFC 3986</i>, section 5).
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

        if (!Uri.TryCreate(requestUri, text, out var resolvedUri))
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

    #endregion
}
