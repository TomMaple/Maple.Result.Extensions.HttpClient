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
using Maple.Results.Http;
using System.Collections.Generic;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.ProblemDetails;

/// <summary>
///     Reads the <c>errors</c> member of problem details into error details.
/// </summary>
/// <remarks>
///     Two shapes are read: the array of <i>RFC 9457</i> and of the core (items with <c>pointer</c>, <c>detail</c> and
///     <c>detailTemplated</c>), and the object of ASP.NET Core (<c>ValidationProblemDetails</c>, a key with its messages, e.g.,
///     <c>{"Email": ["…"]}</c>). Any other value has no error details.
/// </remarks>
internal static class ErrorDetailsReader
{
    /// <summary>
    ///     Returns the error details of the element, in the order of the document.
    /// </summary>
    /// <param name="element">The value of the <c>errors</c> member.</param>
    /// <param name="errorKeyNamingPolicy">The policy that changes the names in the keys of the object of ASP.NET Core.</param>
    /// <param name="maxLength">
    ///     The greatest length of a detail and of a text of a parameter of its template, or <see langword="null" /> for no limit; a detail
    ///     that is blank after the cut is dropped. A pointer and the identifier of a template are not cut.
    /// </param>
    /// <param name="maxPointersLength">
    ///     The greatest total length of the pointers, or <see langword="null" /> for no limit; a detail whose pointer does not fit is kept
    ///     without it (<see cref="ErrorPointerLimiter" />).
    /// </param>
    /// <returns>The error details; empty when the element is neither an array nor an object, or has no error detail that can be read.</returns>
    internal static List<ErrorDetail> Read(JsonElement element, JsonNamingPolicy? errorKeyNamingPolicy, int? maxLength, int? maxPointersLength)
    {
        var pointerLimiter = new ErrorPointerLimiter(maxPointersLength);
        var errorDetails = new List<ErrorDetail>();
        switch (element.ValueKind)
        {
            case JsonValueKind.Array:
                ReadArray(element, maxLength, pointerLimiter, errorDetails);
                break;

            case JsonValueKind.Object:
                ReadObject(element, errorKeyNamingPolicy, maxLength, pointerLimiter, errorDetails);
                break;
        }

        return errorDetails;
    }

    #region helper methods

    private static void AddMessage(string? pointer, JsonElement element, int? maxLength, ErrorPointerLimiter pointerLimiter, List<ErrorDetail> errorDetails)
    {
        var message = GetMessage(element, maxLength);
        if (message is null)
            return;

        // The core checks the whole pointer of every detail, so a pointer over the limit is dropped before.
        var propertyPointer = pointerLimiter.Limit(pointer);
        var errorDetail = new ErrorDetail(propertyPointer, message);
        errorDetails.Add(errorDetail);
    }

    /// <summary>
    ///     Creates the error detail; an invalid pointer (<i>RFC 6901</i>, section 7) and one over the limit are dropped, and the detail is
    ///     kept.
    /// </summary>
    private static ErrorDetail CreateErrorDetail(string? pointer, string detail, TemplatedMessage? detailTemplated, ErrorPointerLimiter pointerLimiter)
    {
        var propertyPointer = ErrorDetail.IsValidPointer(pointer)
            ? pointerLimiter.Limit(pointer)
            : null;

        return new ErrorDetail(propertyPointer, detail, detailTemplated);
    }

    private static string? GetMessage(JsonElement element, int? maxLength)
    {
        var message = JsonElementReader
            .GetText(element)
            ?.Truncate(maxLength);

        return string.IsNullOrWhiteSpace(message)
            ? null
            : message;
    }

    private static void ReadArray(JsonElement element, int? maxLength, ErrorPointerLimiter pointerLimiter, List<ErrorDetail> errorDetails)
    {
        foreach (var item in element.EnumerateArray())
        {
            var errorDetail = ReadItem(item, maxLength, pointerLimiter);
            if (errorDetail is not null)
                errorDetails.Add(errorDetail);
        }
    }

    /// <summary>
    ///     Reads an item of the array; one without a detail that the core accepts is dropped.
    /// </summary>
    private static ErrorDetail? ReadItem(JsonElement item, int? maxLength, ErrorPointerLimiter pointerLimiter)
    {
        if (item.ValueKind != JsonValueKind.Object)
            return null;

        JsonElement? pointerElement = null;
        JsonElement? detailElement = null;
        JsonElement? detailTemplatedElement = null;
        foreach (var property in item.EnumerateObject())
        {
            // A name that cannot be read is another one.
            JsonElementReader.TryGetName(property, out var name);

            switch (name)
            {
                case ProblemDetailsMembers.ErrorPointer:
                    pointerElement = property.Value;
                    break;

                case ProblemDetailsMembers.ErrorDetail:
                    detailElement = property.Value;
                    break;

                case ProblemDetailsMembers.ErrorDetailTemplated:
                    detailTemplatedElement = property.Value;
                    break;
            }
        }

        var detail = detailElement is { } detailValue
            ? GetMessage(detailValue, maxLength)
            : null;

        if (detail is null)
            return null;

        var pointer = pointerElement is { } pointerValue
            ? JsonElementReader.GetText(pointerValue)
            : null;

        var detailTemplated = detailTemplatedElement is { } detailTemplatedValue
            ? TemplatedMessageReader.Read(detailTemplatedValue, maxLength)
            : null;

        return CreateErrorDetail(pointer, detail, detailTemplated, pointerLimiter);
    }

    /// <summary>
    ///     Reads the object of ASP.NET Core: one error detail per message of a key, with the pointer of the key. A single message instead
    ///     of an array is read too; a value that is not a message is dropped. The messages of a key that cannot be read have no pointer.
    /// </summary>
    private static void ReadObject(JsonElement element, JsonNamingPolicy? errorKeyNamingPolicy, int? maxLength, ErrorPointerLimiter pointerLimiter,
        List<ErrorDetail> errorDetails)
    {
        foreach (var property in element.EnumerateObject())
        {
            var messages = property.Value;
            if (messages.ValueKind is not (JsonValueKind.Array or JsonValueKind.String))
                continue;

            var pointer = JsonElementReader.TryGetName(property, out var key)
                ? ErrorKeyConverter.ConvertToPointer(key, errorKeyNamingPolicy)
                : null;

            if (messages.ValueKind == JsonValueKind.String)
            {
                AddMessage(pointer, messages, maxLength, pointerLimiter, errorDetails);
                continue;
            }

            foreach (var message in messages.EnumerateArray())
                AddMessage(pointer, message, maxLength, pointerLimiter, errorDetails);
        }
    }

    #endregion
}
