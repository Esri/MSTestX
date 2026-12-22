// Copyright 2026 Esri
// 
// Licensed under the Apache License Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// 
//     http://www.apache.org/licenses/LICENSE-2.0
// 
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.VisualStudio.TestPlatform.MSTestAdapter.PlatformServices;

/// <summary>
/// Gives the testfx adapter sources access to the MSTest.TestFramework internals they rely on.
/// </summary>
/// <remarks>
/// MSTest.TestFramework only grants InternalsVisibleTo to adapters signed with Microsoft's key, and this assembly isn't.
/// The extension members deliberately have the same names as the internal members, so the testfx sources compile unmodified.
/// </remarks>
internal static class MSTestInternals
{
    extension(TestResult result)
    {
        internal string? IgnoreReason { get => Accessors.GetIgnoreReason(result); set => Accessors.SetIgnoreReason(result, value); }

        internal string? ExceptionMessage => Accessors.GetExceptionMessage(result);

        internal string? ExceptionStackTrace => Accessors.GetExceptionStackTrace(result);

        internal static TestResult CreateIgnoredResult(string? ignoreReason) => Accessors.CreateIgnoredResult(null, ignoreReason);
    }

    extension(DataRowAttribute)
    {
        internal static TestIdGenerationStrategy TestIdGenerationStrategy { set => Accessors.SetTestIdGenerationStrategy(null, value); }
    }

    extension(TimeoutAttribute attribute)
    {
        internal bool HasCorrectTimeout => attribute.Timeout > 0;

        internal bool IsCooperativeCancellationSet => Accessors.GetIsCooperativeCancellationSet(attribute);
    }

    extension(ExpectedExceptionBaseAttribute attribute)
    {
        internal string NoExceptionMessage => Accessors.GetNoExceptionMessage(attribute);

        internal void Verify(Exception exception) => Accessors.Verify(attribute, exception);
    }

    extension(TestMethodAttribute attribute)
    {
        internal Task<TestResult[]> ExecuteAsync(ITestMethod testMethod) => Accessors.ExecuteAsync(attribute, testMethod);
    }

    extension(RetryBaseAttribute attribute)
    {
        internal Task<RetryResult> ExecuteAsync(RetryContext retryContext) => Accessors.ExecuteAsync(attribute, retryContext);

        internal static bool IsAcceptableResultForRetry(TestResult[] results) => Accessors.IsAcceptableResultForRetry(null, results);
    }

    extension(RetryResult result)
    {
        internal TestResult[]? TryGetLast() => Accessors.TryGetLast(result);
    }

    extension(ITestDataSource dataSource)
    {
        // The implementation lives in an internal static class, which UnsafeAccessor can't target.
        internal Exception GetExceptionForEmptyDataSource(MethodInfo testMethodInfo)
            => typeof(ITestDataSource).Assembly
                .GetType("Microsoft.VisualStudio.TestTools.UnitTesting.EmptyDataSourceExceptionInfoExtensions")?
                .GetMethod("GetExceptionForEmptyDataSource", BindingFlags.Static | BindingFlags.NonPublic, [typeof(ITestDataSource), typeof(MethodInfo)])?
                .Invoke(null, [dataSource, testMethodInfo]) as Exception
                ?? new ArgumentException($"{dataSource.GetType().Name}.GetData returned no data for test method '{testMethodInfo.Name}'.");
    }

    internal static RetryContext CreateRetryContext(Func<Task<TestResult[]>> executeTaskGetter, TestResult[] firstRunResults)
        => Accessors.CreateRetryContext(executeTaskGetter, firstRunResults);

    internal static void SetCancellationTokenSource(TestContext testContext, CancellationTokenSource value)
        => Accessors.SetCancellationTokenSource(testContext, value);

    internal static void IncrementTestRunCount(TestContext testContext)
        => Accessors.SetTestRunCount(testContext, testContext.TestRunCount + 1);

    private static class Accessors
    {
        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_IgnoreReason")]
        internal static extern string? GetIgnoreReason(TestResult result);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_IgnoreReason")]
        internal static extern void SetIgnoreReason(TestResult result, string? value);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_ExceptionMessage")]
        internal static extern string? GetExceptionMessage(TestResult result);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_ExceptionStackTrace")]
        internal static extern string? GetExceptionStackTrace(TestResult result);

        [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "CreateIgnoredResult")]
        internal static extern TestResult CreateIgnoredResult(TestResult? type, string? ignoreReason);

        [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "set_TestIdGenerationStrategy")]
        internal static extern void SetTestIdGenerationStrategy(DataRowAttribute? type, TestIdGenerationStrategy value);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_IsCooperativeCancellationSet")]
        internal static extern bool GetIsCooperativeCancellationSet(TimeoutAttribute attribute);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_NoExceptionMessage")]
        internal static extern string GetNoExceptionMessage(ExpectedExceptionBaseAttribute attribute);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "Verify")]
        internal static extern void Verify(ExpectedExceptionBaseAttribute attribute, Exception exception);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "ExecuteAsync")]
        internal static extern Task<TestResult[]> ExecuteAsync(TestMethodAttribute attribute, ITestMethod testMethod);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "ExecuteAsync")]
        internal static extern Task<RetryResult> ExecuteAsync(RetryBaseAttribute attribute, RetryContext retryContext);

        [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "IsAcceptableResultForRetry")]
        internal static extern bool IsAcceptableResultForRetry(RetryBaseAttribute? type, TestResult[] results);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "TryGetLast")]
        internal static extern TestResult[]? TryGetLast(RetryResult result);

        [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
        internal static extern RetryContext CreateRetryContext(Func<Task<TestResult[]>> executeTaskGetter, TestResult[] firstRunResults);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_CancellationTokenSource")]
        internal static extern void SetCancellationTokenSource(TestContext testContext, CancellationTokenSource value);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_TestRunCount")]
        internal static extern void SetTestRunCount(TestContext testContext, int value);
    }
}

/// <summary>
/// Separate from <see cref="MSTestInternals"/>, because its setter would clash with the one for <see cref="DataRowAttribute"/>.
/// </summary>
internal static class DynamicDataInternals
{
    extension(DynamicDataAttribute)
    {
        internal static TestIdGenerationStrategy TestIdGenerationStrategy { set => SetTestIdGenerationStrategy(null, value); }
    }

    [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "set_TestIdGenerationStrategy")]
    private static extern void SetTestIdGenerationStrategy(DynamicDataAttribute? type, TestIdGenerationStrategy value);
}

/// <summary>
/// Names of the <see cref="TestContext"/> properties, which are internal constants on <see cref="TestContext"/>.
/// </summary>
internal static class TestContextLabels
{
    internal const string FullyQualifiedTestClassNameLabel = nameof(TestContext.FullyQualifiedTestClassName);
    internal const string ManagedTypeLabel = "ManagedType";
    internal const string ManagedMethodLabel = "ManagedMethod";
    internal const string TestNameLabel = nameof(TestContext.TestName);
}

/// <summary>
/// Reads a <see cref="TestDataRow{T}"/> through the internal ITestDataRow interface it implements.
/// </summary>
internal sealed class TestDataRowReader
{
    private static readonly Type? InterfaceType = typeof(ITestDataSource).Assembly.GetType("Microsoft.VisualStudio.TestTools.UnitTesting.ITestDataRow");

    private readonly object _row;

    private TestDataRowReader(object row) => _row = row;

    internal object? Value => Get(nameof(Value));

    internal string? IgnoreMessage => (string?)Get(nameof(IgnoreMessage));

    internal string? DisplayName => (string?)Get(nameof(DisplayName));

    internal IList<string>? TestCategories => (IList<string>?)Get(nameof(TestCategories));

    internal static TestDataRowReader? TryCreate(object? data)
        => InterfaceType?.IsInstanceOfType(data) == true ? new TestDataRowReader(data!) : null;

    private object? Get(string propertyName) => InterfaceType!.GetProperty(propertyName)!.GetValue(_row);
}
