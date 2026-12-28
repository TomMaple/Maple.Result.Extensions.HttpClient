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
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace Maple.Results.Extensions.HttpClient.ProblemDetails;

/// <summary>
///     Turns a <i>JSON</i> value into what an error can hold after the document is disposed: a raw member or a parameter of a template.
/// </summary>
/// <remarks>
///     A value with a lone surrogate throws: the caller drops it first (<see cref="JsonElementReader.HasLoneSurrogate(JsonElement)" />).
/// </remarks>
internal static class JsonValueConverter
{
    /// <summary>
    ///     Returns the value of the element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="maxLength">
    ///     The greatest length of a text, at any depth (<see cref="MapleResultHttpClientOptions.MaxErrorTextLength" />), or
    ///     <see langword="null" /> for no limit; see <see cref="StringExtensions" />. The names of an object are not cut.
    /// </param>
    /// <returns>
    ///     A <see cref="string" />, a <see cref="bool" />, <see langword="null" />, a number (see <see cref="ConvertNumber" />), an
    ///     <see cref="object" /> array for an array, or a <see cref="Dictionary{TKey,TValue}" /> for an object (with the same rules inside,
    ///     and the last value of a name that is repeated).
    /// </returns>
    internal static object? ConvertToValue(JsonElement element, int? maxLength)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString()!.Truncate(maxLength),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Number => ConvertNumber(element, maxLength),
            JsonValueKind.Array => ConvertArray(element, maxLength),
            JsonValueKind.Object => ConvertObject(element, maxLength),
            _ => null
        };
    }

    /// <summary>
    ///     Returns the value of an element of <see cref="CutTexts" /> as a raw member of an error: an object or an array as it is, so that the
    ///     item that reads the member gets what <i>System.Text.Json</i> would give it, and any other value as a plain one
    ///     (<see cref="ConvertToValue" />).
    /// </summary>
    internal static object? ConvertToRawValue(JsonElement element)
    {
        return element.ValueKind is JsonValueKind.Object or JsonValueKind.Array
            ? element
            : ConvertToValue(element, null);
    }

    /// <summary>
    ///     Returns a copy of the element that does not depend on its document, with every text, at any depth, cut to the
    ///     <paramref name="maxLength" /> (see <see cref="ConvertToValue" />). The names of an object are not cut.
    /// </summary>
    internal static JsonElement CutTexts(JsonElement element, int? maxLength)
    {
        if (!HasLongerText(element, maxLength))
            return element.Clone();

        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
            WriteWithCutTexts(writer, element, maxLength);

        using var document = JsonDocument.Parse(buffer.WrittenMemory);

        return document.RootElement.Clone();
    }

    #region helper methods

    private static object?[] ConvertArray(JsonElement element, int? maxLength)
    {
        var values = new object?[element.GetArrayLength()];
        var index = 0;

        foreach (var item in element.EnumerateArray())
        {
            values[index] = ConvertToValue(item, maxLength);
            index++;
        }

        return values;
    }

    /// <summary>
    ///     Returns the number: an integer as an <see cref="int" />, else a <see cref="long" />, else a <see cref="decimal" />; a number with a
    ///     fraction or an exponent as a <see cref="decimal" />; else a <see cref="double" /> (with the precision of a double); else, beyond
    ///     the range of a double, its text, which is cut as any other text.
    /// </summary>
    /// <remarks>
    ///     A <see cref="decimal" /> keeps the digits that a <see cref="double" /> would round (e.g., <c>0.1</c>). A number that a decimal
    ///     rounds to zero (e.g., <c>1e-30</c>) is a double, and infinity is never returned, as <i>JSON</i> cannot write it.
    /// </remarks>
    private static object ConvertNumber(JsonElement element, int? maxLength)
    {
        var text = element.GetRawText();
        var isInteger = text.AsSpan().IndexOfAny('.', 'e', 'E') < 0;
        if (isInteger)
        {
            if (element.TryGetInt32(out var intValue))
                return intValue;

            if (element.TryGetInt64(out var longValue))
                return longValue;
        }

        // A decimal that is zero for a number that is not (all digits of its mantissa are 0) lost the number.
        var exponentStart = text.AsSpan().IndexOfAny('e', 'E');
        var mantissa = exponentStart < 0
            ? text.AsSpan()
            : text.AsSpan(0, exponentStart);

        var isZero = !mantissa.ContainsAnyInRange('1', '9');
        if (decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var decimalValue)
            && (decimalValue != 0 || isZero))
        {
            return decimalValue;
        }

        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var doubleValue)
            && double.IsFinite(doubleValue))
        {
            return doubleValue;
        }

        return text.Truncate(maxLength);
    }

    private static Dictionary<string, object?> ConvertObject(JsonElement element, int? maxLength)
    {
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
            values[property.Name] = ConvertToValue(property.Value, maxLength);

        return values;
    }

    private static bool HasLongerText(JsonElement element, int? maxLength)
    {
        switch (element.ValueKind)
        {
            // A comparison with null is false, and null means no limit.
            case JsonValueKind.String:
                return element.GetString()!.Length > maxLength;

            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    if (HasLongerText(item, maxLength))
                        return true;
                }

                return false;

            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    if (HasLongerText(property.Value, maxLength))
                        return true;
                }

                return false;

            default:
                return false;
        }
    }

    private static void WriteWithCutTexts(Utf8JsonWriter writer, JsonElement element, int? maxLength)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                var text = element
                    .GetString()!
                    .Truncate(maxLength);

                writer.WriteStringValue(text);
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray())
                    WriteWithCutTexts(writer, item, maxLength);

                writer.WriteEndArray();
                break;

            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in element.EnumerateObject())
                {
                    writer.WritePropertyName(property.Name);
                    WriteWithCutTexts(writer, property.Value, maxLength);
                }

                writer.WriteEndObject();
                break;

            default:
                element.WriteTo(writer);
                break;
        }
    }

    #endregion
}
