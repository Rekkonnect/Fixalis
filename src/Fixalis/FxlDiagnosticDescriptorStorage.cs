// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;
using System.Resources;

namespace Fixalis;

public sealed class FxlDiagnosticDescriptorStorage : DiagnosticDescriptorStorageBase
{
    // Workaround to RoseLynn's lack of retrieving all diagnostics
    private readonly HashSet<Type> _diagnosticAnalyzerTypes = new();

    protected override string BaseRuleDocsURI => "https://fixalis.dev/rules";
    protected override string DiagnosticIDPrefix => "FXL";
    protected override ResourceManager ResourceManager => AnalyzerResources.ResourceManager;

    #region Rules
    public FxlDiagnosticDescriptorStorage()
    {
        CreateDiagnosticDescriptors<SyncTaskWaitAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0001, Categories.Asynchrony, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<SyncTaskWaitReferenceAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0002, Categories.Asynchrony, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<NonTrivialPropertyAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0003, Categories.Performance, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<MemberCanBeConvertedToStaticAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0004, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<ClassCanBeConvertedToStaticAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0005, Categories.Guidelines, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<StaticCtorDeadlockThreatAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0006, Categories.Concurrency, DiagnosticSeverity.Warning));

        // Epic 3: Nullability & Annotation Analysis
        CreateDiagnosticDescriptors<NullWhenAttributeMisuseAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0017, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<RedundantNullCheckAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0018, Categories.Brevity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<PreferIsNullAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0019, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<CancellationTokenNotPassedAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0020, Categories.Performance, DiagnosticSeverity.Warning));

        // Epic 4: Tuples Analysis
        CreateDiagnosticDescriptors<AvoidTuplesAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0021, Categories.Guidelines, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<AvoidTupleTypeNameAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0022, Categories.Guidelines, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<PreferNamedTupleFieldsAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0023, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<UnmatchedTupleFieldNamesAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0024, Categories.Guidelines, DiagnosticSeverity.Warning));

        // Epic 5: Using, Namespace & Type Management
        CreateDiagnosticDescriptors<GlobalUsingInFileWithOtherElementsAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0025, Categories.Guidelines, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<ConflictableTypeIdentifierAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0026, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<RedundantNamespaceAliasAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0027, Categories.Brevity, DiagnosticSeverity.Info));

        // Epic 6: Properties, Accessors, Dynamic & Reflection
        CreateDiagnosticDescriptors<DynamicCodeCouldBeStaticAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0028, Categories.Design, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<DynamicMemberAccessWillFailAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0029, Categories.Validity, DiagnosticSeverity.Warning),
            new CreateDiagnosticDescriptorInfo(
                0121, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<InvalidBindingFlagsAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0030, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<PreferNameofForReflectionAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0031, Categories.Guidelines, DiagnosticSeverity.Info));

        // Epic 7: Enum, Pattern Matching & Comparisons
        CreateDiagnosticDescriptors<SwitchCasesNotInEnumOrderAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0033, Categories.Guidelines, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<UnintendedEnumPatternMatchingAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0034, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<ConstantOnLhsAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0035, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<ContractElidedInReleaseAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0036, Categories.Design, DiagnosticSeverity.Warning));

        // Epic 8: Resource Management & Allocation
        CreateDiagnosticDescriptors<EmptyStringAllocationAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0038, Categories.Performance, DiagnosticSeverity.Info));

        // Epic 9: Pass by Reference, Struct & Unsafe
        CreateDiagnosticDescriptors<UnnecessaryRefOnReferenceTypeAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0039, Categories.Guidelines, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<StructParameterMutationWithoutRefAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0040, Categories.Design, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<UnsafeSizeOfOnReferenceTypeAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0041, Categories.Validity, DiagnosticSeverity.Warning));

        // Epic 10: Cancellation Analysis
        CreateDiagnosticDescriptors<MethodShouldAcceptCancellationTokenAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0043, Categories.Performance, DiagnosticSeverity.Info));

        // Epic 11: Static Initialization, Thread Safety & Code Patterns
        CreateDiagnosticDescriptors<ApmPatternCanBeModernizedAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0046, Categories.Asynchrony, DiagnosticSeverity.Info));

        // Epic 12: LINQ, Arguments & Code Quality
        CreateDiagnosticDescriptors<LinqFilteringOrderAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0048, Categories.Performance, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<ArgumentPassedAsUnusedParameterAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0049, Categories.Guidelines, DiagnosticSeverity.Warning));

        // Optional code styles
        CreateDiagnosticDescriptors<NoEventsAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0050, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<NoDoWhileAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0051, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<ComplexWhileConditionAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0052, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<ArgumentExceptionParameterNameAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0053, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<CancellationTokenParameterNotLastAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0054, Categories.Performance, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<RethrowLosesStackTraceAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0055, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<ThrowInFinallyAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0056, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<LockOnWeakIdentityAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0057, Categories.Concurrency, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<OverrideSignatureModifierAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0058, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<StaticMutableFieldVisibleAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0059, Categories.Concurrency, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<ThrowIfNullOnValueTypeAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0060, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<CanonicalBclConstantAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0061, Categories.Performance, DiagnosticSeverity.Info),
            new CreateDiagnosticDescriptorInfo(
                0116, Categories.Performance, DiagnosticSeverity.Info),
            new CreateDiagnosticDescriptorInfo(
                0117, Categories.Performance, DiagnosticSeverity.Info),
            new CreateDiagnosticDescriptorInfo(
                0118, Categories.Performance, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<RedundantDictionaryLookupAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0062, Categories.Performance, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<CountVsAnyAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0063, Categories.Performance, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<AsyncVoidAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0064, Categories.Asynchrony, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<TaskCompletionSourceContinuationsAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0065, Categories.Asynchrony, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<UnobservedTaskAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0068, Categories.Asynchrony, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<RegexWithoutTimeoutAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0069, Categories.Performance, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<EqualityContractAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0070, Categories.Validity, DiagnosticSeverity.Warning),
            new CreateDiagnosticDescriptorInfo(
                0112, Categories.Validity, DiagnosticSeverity.Warning),
            new CreateDiagnosticDescriptorInfo(
                0113, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<MultipleEnumerationAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0071, Categories.Performance, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<AwaitBeforeDisposeAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0072, Categories.Asynchrony, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<DirectTaskReturnAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0073, Categories.Asynchrony, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<ValueTaskConsumptionAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0074, Categories.Asynchrony, DiagnosticSeverity.Warning),
            new CreateDiagnosticDescriptorInfo(
                0119, Categories.Asynchrony, DiagnosticSeverity.Warning),
            new CreateDiagnosticDescriptorInfo(
                0120, Categories.Asynchrony, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<CustomInterpolationHandlerAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0075, Categories.Validity, DiagnosticSeverity.Warning),
            new CreateDiagnosticDescriptorInfo(
                0114, Categories.Validity, DiagnosticSeverity.Warning),
            new CreateDiagnosticDescriptorInfo(
                0115, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<CollectionExpressionHandlerAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0076, Categories.Validity, DiagnosticSeverity.Warning),
            new CreateDiagnosticDescriptorInfo(
                0111, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<LocalFunctionNestingDepthAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0077, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<SharedMemberInterfaceAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0078, Categories.Design, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<DeepInheritanceAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0079, Categories.Design, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<OverrideDoesNotReuseBaseAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0080, Categories.Design, DiagnosticSeverity.Hidden));

        CreateDiagnosticDescriptors<DuplicateOverrideLogicAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0081, Categories.Design, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<RangeForEachAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0082, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<ObjectInitializerMemberOrderAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0083, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<WithExpressionMemberOrderAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0084, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<PropertyPatternMemberOrderAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0085, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<NotNullIfNotNullAttributeMisuseAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0086, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<MemberNotNullAttributeMisuseAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0087, Categories.Validity, DiagnosticSeverity.Warning),
            new CreateDiagnosticDescriptorInfo(
                0109, Categories.Validity, DiagnosticSeverity.Warning),
            new CreateDiagnosticDescriptorInfo(
                0110, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<DoesNotReturnIfAttributeMisuseAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0088, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<IncompleteAwaitableContractAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0089, Categories.Design, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<IncompleteLinqContractAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0090, Categories.Design, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<NotNullAttributeMisuseAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0091, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<MaybeNullAttributeMisuseAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0092, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<AllowNullAttributeMisuseAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0093, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<DisallowNullAttributeMisuseAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0094, Categories.Validity, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<CommonUsingAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0095, Categories.Guidelines, DiagnosticSeverity.Info));
        CreateDiagnosticDescriptors<UnusedParameterChainAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0096, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<PrimaryConstructorCaptureAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0097, Categories.Design, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<LongLambdaBodyAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0098, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<LongAnonymousMethodBodyAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0099, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<ImplicitLocalCaptureAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0100, Categories.Design, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<RedundantLocalFunctionParameterAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0101, Categories.Design, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<StaticDisposableFieldAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0104, Categories.Performance, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<AwaitCompletedTaskAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0105, Categories.Asynchrony, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<AsyncVoidDelegateAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0106, Categories.Asynchrony, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<UnobservedTaskResultAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0107, Categories.Asynchrony, DiagnosticSeverity.Warning));

        CreateDiagnosticDescriptors<RequiredMemberRedundantInitializerAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0108, Categories.Performance, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<LocalFunctionTailAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0102, Categories.Guidelines, DiagnosticSeverity.Info));

        CreateDiagnosticDescriptors<LocalFunctionScopeAnalyzer>(
            new CreateDiagnosticDescriptorInfo(
                0103, Categories.Design, DiagnosticSeverity.Info));
    }
    #endregion

    private void CreateDiagnosticDescriptors<T>(
        params IReadOnlyList<CreateDiagnosticDescriptorInfo> descriptors)
        where T : DiagnosticAnalyzer
    {
        UseDefaultAnalyzer<T>();
        foreach (var descriptor in descriptors)
        {
            CreateDiagnosticDescriptor(descriptor);
        }
    }

    private void CreateDiagnosticDescriptor(CreateDiagnosticDescriptorInfo info)
    {
        CreateDiagnosticDescriptor(info.Id, info.Category, info.Severity);
    }

    private NoOpDisposableBlock UseDefaultAnalyzer<T>()
        where T : DiagnosticAnalyzer
    {
        SetDefaultDiagnosticAnalyzer<T>();
        _diagnosticAnalyzerTypes.Add(typeof(T));
        return new();
    }

    public IEnumerable<Type> GetRegisteredAnalyzers()
    {
        return _diagnosticAnalyzerTypes;
    }

    public IEnumerable<DiagnosticDescriptor> GetRegisteredDiagnostics()
    {
        return _diagnosticAnalyzerTypes
            .SelectMany(GetAnalyzerSupportedDiagnostics);

        static IEnumerable<DiagnosticDescriptor> GetAnalyzerSupportedDiagnostics(Type type)
        {
            var analyzer = Activator.CreateInstance(type) as DiagnosticAnalyzer;
            return analyzer?.SupportedDiagnostics ?? [];
        }
    }

    private static class Categories
    {
        public const string
            Asynchrony = "Asynchrony",
            Performance = "Performance",
            ApiRestrictions = "API Restrictions",
            Brevity = "Brevity",
            Concurrency = "Concurrency",
            Design = "Design",
            Guidelines = "Guidelines",
            Information = "Information",
            Validity = "Validity"
            ;
    }

    private readonly record struct CreateDiagnosticDescriptorInfo(
        int Id, string Category, DiagnosticSeverity Severity);
}

