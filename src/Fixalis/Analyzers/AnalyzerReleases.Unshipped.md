; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/master/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
FXL0017 | Validity | Warning | NullabilityAttributeMisuseAnalyzer
FXL0018 | Validity | Warning | RedundantNullCheckAnalyzer
FXL0019 | Guidelines | Info | PreferIsNullAnalyzer
FXL0020 | Design | Warning | CancellationTokenNotPassedAnalyzer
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
FXL0037 | Design | Warning | UnnecessaryListAllocationAnalyzer
FXL0038 | Brevity | Info | EmptyStringAllocationAnalyzer
FXL0039 | Guidelines | Warning | UnnecessaryRefOnReferenceTypeAnalyzer
FXL0040 | Design | Warning | StructParameterMutationWithoutRefAnalyzer
FXL0041 | Validity | Warning | UnsafeSizeOfOnReferenceTypeAnalyzer
FXL0042 | Design | Warning | CancellationTokenNotPassedAnalyzerEpic10
FXL0043 | Design | Info | MethodShouldAcceptCancellationTokenAnalyzer
FXL0044 | Design | Info | MissingCancellationTokenForAttributedMethodAnalyzer
FXL0046 | Design | Info | ApmPatternCanBeModernizedAnalyzer
FXL0047 | Validity | Warning | DefaultInterfaceMethodNotSupportedAnalyzer
FXL0048 | Design | Info | LinqFilteringOrderAnalyzer
FXL0049 | Guidelines | Warning | ArgumentPassedAsUnusedParameterAnalyzer
FXL0050 | Guidelines | Info | NoEventsAnalyzer, [Documentation](../../../docs/rules/FXL0050.md)
FXL0051 | Guidelines | Info | NoDoWhileAnalyzer, [Documentation](../../../docs/rules/FXL0051.md)
FXL0052 | Guidelines | Info | ComplexWhileConditionAnalyzer, [Documentation](../../../docs/rules/FXL0052.md)
FXL0053 | Validity | Warning | ArgumentExceptionParameterNameAnalyzer, [Documentation](../../../docs/rules/FXL0053.md)
FXL0054 | Design | Warning | CancellationTokenParameterNotLastAnalyzer, [Documentation](../../../docs/rules/FXL0054.md)
FXL0055 | Validity | Warning | RethrowLosesStackTraceAnalyzer, [Documentation](../../../docs/rules/FXL0055.md)
FXL0056 | Validity | Warning | ThrowInFinallyAnalyzer, [Documentation](../../../docs/rules/FXL0056.md)
FXL0057 | Concurrency | Warning | LockOnWeakIdentityAnalyzer, [Documentation](../../../docs/rules/FXL0057.md)
FXL0058 | Validity | Warning | OverrideSignatureModifierAnalyzer, [Documentation](../../../docs/rules/FXL0058.md)
FXL0059 | Design | Warning | StaticMutableFieldVisibleAnalyzer, [Documentation](../../../docs/rules/FXL0059.md)
FXL0060 | Validity | Warning | ThrowIfNullOnValueTypeAnalyzer, [Documentation](../../../docs/rules/FXL0060.md)
FXL0061 | Guidelines | Info | CanonicalBclConstantAnalyzer, [Documentation](../../../docs/rules/FXL0061.md)
FXL0062 | Design | Info | RedundantDictionaryLookupAnalyzer, [Documentation](../../../docs/rules/FXL0062.md)
FXL0063 | Design | Info | CountVsAnyAnalyzer, [Documentation](../../../docs/rules/FXL0063.md)
FXL0064 | Asynchrony | Warning | AsyncVoidAnalyzer, [Documentation](../../../docs/rules/FXL0064.md)
FXL0065 | Asynchrony | Warning | TaskCompletionSourceContinuationsAnalyzer, [Documentation](../../../docs/rules/FXL0065.md)
FXL0066 | Validity | Warning | StringComparisonMissingAnalyzer, [Documentation](../../../docs/rules/FXL0066.md)
FXL0067 | Validity | Warning | IFormatProviderMissingAnalyzer, [Documentation](../../../docs/rules/FXL0067.md)
FXL0068 | Asynchrony | Warning | UnobservedTaskAnalyzer, [Documentation](../../../docs/rules/FXL0068.md)
FXL0069 | Validity | Warning | RegexWithoutTimeoutAnalyzer, [Documentation](../../../docs/rules/FXL0069.md)
FXL0070 | Validity | Warning | EqualityContractAnalyzer, [Documentation](../../../docs/rules/FXL0070.md)
FXL0071 | Design | Warning | MultipleEnumerationAnalyzer, [Documentation](../../../docs/rules/FXL0071.md)
FXL0072 | Validity | Warning | AwaitBeforeDisposeAnalyzer, [Documentation](../../../docs/rules/FXL0072.md)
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
