// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.HttpClient library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.HttpClient
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.HttpClient.ErrorExtensions;
using System;
using System.ComponentModel;
using System.Reflection;

namespace Maple.Results.Extensions.HttpClient.Tests.Unit.ErrorExtensions;

/// <summary>
/// The methods that write and read an item are for libraries, which call them through the interfaces: an editor does not offer them.
/// </summary>
public sealed class EditorBrowsableUnitTests
{
    [Theory]
    [InlineData(typeof(ExceptionInfo), nameof(ExceptionInfo.TryRead))]
    [InlineData(typeof(ExceptionInfo), nameof(ExceptionInfo.Write))]
    [InlineData(typeof(HttpRequestFailure), nameof(HttpRequestFailure.TryRead))]
    [InlineData(typeof(HttpRequestFailure), nameof(HttpRequestFailure.Write))]
    [InlineData(typeof(HttpResponseStatus), nameof(HttpResponseStatus.TryRead))]
    [InlineData(typeof(HttpResponseStatus), nameof(HttpResponseStatus.Write))]
    public void Method_ThatWritesOrReadsTheItem_IsHiddenInEditors(Type itemType, string methodName)
    {
        // Arrange
        var method = itemType.GetMethod(methodName);
        method.ShouldNotBeNull();

        // Act
        var attribute = method.GetCustomAttribute<EditorBrowsableAttribute>();

        // Assert
        attribute.ShouldNotBeNull();
        attribute.State.ShouldBe(EditorBrowsableState.Never);
    }
}
