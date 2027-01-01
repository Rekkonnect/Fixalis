; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/master/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
FXL0017 | Validity | Warning | NullWhenAttributeMisuseAnalyzer
FXL0018 | Brevity | Warning | RedundantNullCheckAnalyzer
FXL0019 | Guidelines | Info | PreferIsNullAnalyzer
FXL0020 | Performance | Warning | CancellationTokenNotPassedAnalyzer
FXL0021 | Guidelines | Warning | AvoidTuplesAnalyzer
FXL0022 | Guidelines | Warning | AvoidTupleTypeNameAnalyzer
FXL0023 | Guidelines | Info | PreferNamedTupleFieldsAnalyzer
FXL0024 | Guidelines | Warning | UnmatchedTupleFieldNamesAnalyzer
FXL0025 | Guidelines | Warning | GlobalUsingInFileWithOtherElementsAnalyzer
FXL0026 | Validity | Warning | ConflictableTypeIdentifierAnalyzer
FXL0027 | Brevity | Info | RedundantNamespaceAliasAnalyzer
FXL0028 | Design | Warning | DynamicCodeCouldBeStaticAnalyzer
FXL0029 | Validity | Warning | DynamicMemberAccessWillFailAnalyzer
FXL0030 | Validity | Warning | InvalidBindingFlagsAnalyzer
FXL0031 | Guidelines | Info | PreferNameofForReflectionAnalyzer
FXL0033 | Guidelines | Warning | SwitchCasesNotInEnumOrderAnalyzer
FXL0034 | Validity | Warning | UnintendedEnumPatternMatchingAnalyzer
FXL0035 | Guidelines | Info | ConstantOnLhsAnalyzer
FXL0036 | Design | Warning | ContractElidedInReleaseAnalyzer
FXL0038 | Performance | Info | EmptyStringAllocationAnalyzer
FXL0039 | Guidelines | Warning | UnnecessaryRefOnReferenceTypeAnalyzer
FXL0040 | Design | Warning | StructParameterMutationWithoutRefAnalyzer
FXL0041 | Validity | Warning | UnsafeSizeOfOnReferenceTypeAnalyzer
FXL0043 | Performance | Info | MethodShouldAcceptCancellationTokenAnalyzer
FXL0046 | Asynchrony | Info | ApmPatternCanBeModernizedAnalyzer
FXL0048 | Performance | Info | LinqFilteringOrderAnalyzer
FXL0049 | Guidelines | Warning | ArgumentPassedAsUnusedParameterAnalyzer
FXL0050 | Guidelines | Info | NoEventsAnalyzer, [Documentation](../../../docs/rules/FXL0050.md)
FXL0051 | Guidelines | Info | NoDoWhileAnalyzer, [Documentation](../../../docs/rules/FXL0051.md)
FXL0052 | Guidelines | Info | ComplexWhileConditionAnalyzer, [Documentation](../../../docs/rules/FXL0052.md)
FXL0053 | Validity | Warning | ArgumentExceptionParameterNameAnalyzer, [Documentation](../../../docs/rules/FXL0053.md)
FXL0054 | Performance | Warning | CancellationTokenParameterNotLastAnalyzer, [Documentation](../../../docs/rules/FXL0054.md)
FXL0055 | Validity | Warning | RethrowLosesStackTraceAnalyzer, [Documentation](../../../docs/rules/FXL0055.md)
FXL0056 | Validity | Warning | ThrowInFinallyAnalyzer, [Documentation](../../../docs/rules/FXL0056.md)
FXL0057 | Concurrency | Warning | LockOnWeakIdentityAnalyzer, [Documentation](../../../docs/rules/FXL0057.md)
FXL0058 | Validity | Warning | OverrideSignatureModifierAnalyzer, [Documentation](../../../docs/rules/FXL0058.md)
FXL0059 | Concurrency | Warning | StaticMutableFieldVisibleAnalyzer, [Documentation](../../../docs/rules/FXL0059.md)
FXL0060 | Validity | Warning | ThrowIfNullOnValueTypeAnalyzer, [Documentation](../../../docs/rules/FXL0060.md)
FXL0061 | Performance | Info | CanonicalBclConstantAnalyzer, [Documentation](../../../docs/rules/FXL0061.md)
FXL0062 | Performance | Info | RedundantDictionaryLookupAnalyzer, [Documentation](../../../docs/rules/FXL0062.md)
FXL0063 | Performance | Info | CountVsAnyAnalyzer, [Documentation](../../../docs/rules/FXL0063.md)
FXL0064 | Asynchrony | Warning | AsyncVoidAnalyzer, [Documentation](../../../docs/rules/FXL0064.md)
FXL0065 | Asynchrony | Warning | TaskCompletionSourceContinuationsAnalyzer, [Documentation](../../../docs/rules/FXL0065.md)
FXL0068 | Asynchrony | Warning | UnobservedTaskAnalyzer, [Documentation](../../../docs/rules/FXL0068.md)
FXL0069 | Performance | Warning | RegexWithoutTimeoutAnalyzer, [Documentation](../../../docs/rules/FXL0069.md)
FXL0070 | Validity | Warning | EqualityContractAnalyzer, [Documentation](../../../docs/rules/FXL0070.md)
FXL0071 | Performance | Warning | MultipleEnumerationAnalyzer, [Documentation](../../../docs/rules/FXL0071.md)
FXL0072 | Asynchrony | Warning | AwaitBeforeDisposeAnalyzer, [Documentation](../../../docs/rules/FXL0072.md)
FXL0073 | Asynchrony | Warning | DirectTaskReturnAnalyzer, [Documentation](../../../docs/rules/FXL0073.md)
FXL0074 | Asynchrony | Warning | ValueTaskConsumptionAnalyzer, [Documentation](../../../docs/rules/FXL0074.md)
FXL0075 | Validity | Warning | CustomInterpolationHandlerAnalyzer, [Documentation](../../../docs/rules/FXL0075.md)
FXL0076 | Validity | Warning | CollectionExpressionHandlerAnalyzer, [Documentation](../../../docs/rules/FXL0076.md)
FXL0077 | Guidelines | Info | LocalFunctionNestingDepthAnalyzer, [Documentation](../../../docs/rules/FXL0077.md)
FXL0078 | Design | Info | SharedMemberInterfaceAnalyzer, [Documentation](../../../docs/rules/FXL0078.md)
FXL0079 | Design | Info | DeepInheritanceAnalyzer, [Documentation](../../../docs/rules/FXL0079.md)
FXL0080 | Design | Info | OverrideDoesNotReuseBaseAnalyzer, [Documentation](../../../docs/rules/FXL0080.md)
FXL0081 | Design | Info | DuplicateOverrideLogicAnalyzer, [Documentation](../../../docs/rules/FXL0081.md)
FXL0082 | Guidelines | Info | RangeForEachAnalyzer, [Documentation](../../../docs/rules/FXL0082.md)
FXL0083 | Guidelines | Info | ObjectInitializerMemberOrderAnalyzer, [Documentation](../../../docs/rules/FXL0083.md)
FXL0084 | Guidelines | Info | WithExpressionMemberOrderAnalyzer, [Documentation](../../../docs/rules/FXL0084.md)
FXL0085 | Guidelines | Info | PropertyPatternMemberOrderAnalyzer, [Documentation](../../../docs/rules/FXL0085.md)
FXL0086 | Validity | Warning | NotNullIfNotNullAttributeMisuseAnalyzer, [Documentation](../../../docs/rules/FXL0086.md)
FXL0087 | Validity | Warning | MemberNotNullAttributeMisuseAnalyzer, [Documentation](../../../docs/rules/FXL0087.md)
FXL0088 | Validity | Warning | DoesNotReturnIfAttributeMisuseAnalyzer, [Documentation](../../../docs/rules/FXL0088.md)

FXL0089 | Design | Info | IncompleteAwaitableContractAnalyzer, [Documentation](../../../docs/rules/FXL0089.md)
FXL0090 | Design | Info | IncompleteLinqContractAnalyzer, [Documentation](../../../docs/rules/FXL0090.md)

FXL0091 | Validity | Warning | NotNullAttributeMisuseAnalyzer, [Documentation](../../../docs/rules/FXL0091.md)
FXL0092 | Validity | Warning | MaybeNullAttributeMisuseAnalyzer, [Documentation](../../../docs/rules/FXL0092.md)
FXL0093 | Validity | Warning | AllowNullAttributeMisuseAnalyzer, [Documentation](../../../docs/rules/FXL0093.md)
FXL0094 | Validity | Warning | DisallowNullAttributeMisuseAnalyzer, [Documentation](../../../docs/rules/FXL0094.md)
FXL0095 | Guidelines | Info | CommonUsingAnalyzer, [Documentation](../../../docs/rules/FXL0095.md)
FXL0096 | Guidelines | Info | UnusedParameterChainAnalyzer, [Documentation](../../../docs/rules/FXL0096.md)
FXL0097 | Design | Info | PrimaryConstructorCaptureAnalyzer, [Documentation](../../../docs/rules/FXL0097.md)
FXL0098 | Guidelines | Info | LongLambdaBodyAnalyzer, [Documentation](../../../docs/rules/FXL0098.md)
FXL0099 | Guidelines | Info | LongAnonymousMethodBodyAnalyzer, [Documentation](../../../docs/rules/FXL0099.md)
FXL0100 | Design | Info | ImplicitLocalCaptureAnalyzer, [Documentation](../../../docs/rules/FXL0100.md)
FXL0101 | Design | Info | RedundantLocalFunctionParameterAnalyzer, [Documentation](../../../docs/rules/FXL0101.md)
FXL0104 | Performance | Info | StaticDisposableFieldAnalyzer, [Documentation](../../../docs/rules/FXL0104.md)
FXL0102 | Guidelines | Info | LocalFunctionTailAnalyzer, [Documentation](../../../docs/rules/FXL0102.md)
FXL0103 | Design | Info | LocalFunctionScopeAnalyzer, [Documentation](../../../docs/rules/FXL0103.md)
FXL0105 | Asynchrony | Warning | AwaitCompletedTaskAnalyzer, [Documentation](../../../docs/rules/FXL0105.md)
FXL0106 | Asynchrony | Warning | AsyncVoidDelegateAnalyzer, [Documentation](../../../docs/rules/FXL0106.md)
FXL0107 | Asynchrony | Warning | UnobservedTaskResultAnalyzer, [Documentation](../../../docs/rules/FXL0107.md)
FXL0108 | Performance | Info | RequiredMemberRedundantInitializerAnalyzer, [Documentation](../../../docs/rules/FXL0108.md)
FXL0109 | Validity | Warning | MemberNotNullAttributeMisuseAnalyzer, [Documentation](../../../docs/rules/FXL0109.md)
FXL0110 | Validity | Warning | MemberNotNullAttributeMisuseAnalyzer, [Documentation](../../../docs/rules/FXL0110.md)
FXL0111 | Validity | Warning | CollectionExpressionHandlerAnalyzer, [Documentation](../../../docs/rules/FXL0111.md)
FXL0112 | Validity | Warning | EqualityContractAnalyzer, [Documentation](../../../docs/rules/FXL0112.md)
FXL0113 | Validity | Warning | EqualityContractAnalyzer, [Documentation](../../../docs/rules/FXL0113.md)
FXL0114 | Validity | Warning | CustomInterpolationHandlerAnalyzer, [Documentation](../../../docs/rules/FXL0114.md)
FXL0115 | Validity | Warning | CustomInterpolationHandlerAnalyzer, [Documentation](../../../docs/rules/FXL0115.md)
FXL0116 | Performance | Info | CanonicalBclConstantAnalyzer, [Documentation](../../../docs/rules/FXL0116.md)
FXL0117 | Performance | Info | CanonicalBclConstantAnalyzer, [Documentation](../../../docs/rules/FXL0117.md)
FXL0118 | Performance | Info | CanonicalBclConstantAnalyzer, [Documentation](../../../docs/rules/FXL0118.md)
FXL0119 | Asynchrony | Warning | ValueTaskConsumptionAnalyzer, [Documentation](../../../docs/rules/FXL0119.md)
FXL0120 | Asynchrony | Warning | ValueTaskConsumptionAnalyzer, [Documentation](../../../docs/rules/FXL0120.md)
FXL0121 | Validity | Warning | DynamicMemberAccessWillFailAnalyzer, [Documentation](../../../docs/rules/FXL0121.md)
