// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace Fixalis.Core.Semantic;

/// <summary>
/// The kind of region in a conservative code-flow graph.
/// </summary>
public enum CodeFlowRegionKind
{
    Root,
    If,
    Else,
    Loop,
    Switch,
    SwitchCase,
    Try,
    Catch,
    Finally,
    Lock,
    Using,
    NestedFunction,
}

/// <summary>
/// A region in a conservative code-flow graph. Regions are only created for
/// constructs that can conditionally skip or repeat statements; plain blocks are
/// flattened into their containing region.
/// </summary>
public sealed class CodeFlowRegion
{
    private readonly List<CodeFlowRegion> _children = [];

    public CodeFlowRegion(
        CodeFlowRegionKind kind,
        CodeFlowRegion? parent,
        TextSpan span)
    {
        Kind = kind;
        Parent = parent;
        Span = span;
        parent?._children.Add(this);
    }

    public CodeFlowRegionKind Kind { get; }
    public CodeFlowRegion? Parent { get; }
    public TextSpan Span { get; }
    public IReadOnlyList<CodeFlowRegion> Children => _children;

    public bool IsAncestorOf(CodeFlowRegion other)
    {
        for (var current = other; current is not null; current = current.Parent)
        {
            if (ReferenceEquals(current, this))
            {
                return true;
            }
        }

        return false;
    }

    public bool IsInside(CodeFlowRegionKind kind)
    {
        for (var current = this; current is not null; current = current.Parent)
        {
            if (current.Kind == kind)
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>
/// A write to a local in a <see cref="CodeFlowGraph"/>.
/// <see cref="Value"/> is null when the write's resulting value is not
/// statically known (for example a compound assignment, a <c>ref</c>/<c>out</c>
/// argument to an unknown callee, or a write whose effect is only conditional).
/// </summary>
public sealed record CodeFlowWrite(
    ILocalSymbol Local,
    IOperation? Value,
    int Position,
    CodeFlowRegion Region)
{
    /// <summary>
    /// When this write is a deferred marker, the nested function whose
    /// eventual execution it represents. A deferred marker makes accesses
    /// outside that function ambiguous, because the function may run at an
    /// unknown time; accesses inside it are governed by the function's own
    /// writes.
    /// </summary>
    internal CodeFlowRegion? DeferredFunctionRegion { get; init; }
}

/// <summary>
/// A named label in the declaration body. <see cref="Scope"/> is the nearest
/// nested function region (or the root) so labels in different functions never
/// match each other.
/// </summary>
internal sealed record CodeFlowLabel(
    string Name,
    int Position,
    CodeFlowRegion Scope);

/// <summary>
/// A control transfer that can bypass straight-line execution.
/// <see cref="CaseOrDefault"/> is false for named labels.
/// </summary>
internal sealed record CodeFlowGoto(
    string? TargetName,
    int Position,
    bool CaseOrDefault,
    CodeFlowRegion Scope,
    CodeFlowRegion Region);
/// Tracks the possible targets of <c>ref</c> local aliases. An alias that is
/// reassigned to another target becomes ambiguous; writes through it are then
/// recorded with an unknown value against every possible target so no exact
/// value is claimed.
/// </summary>
internal sealed class RefAliasTracker
{
    private readonly Dictionary<ILocalSymbol, HashSet<ILocalSymbol>> _targets =
        new(SymbolEqualityComparer.Default);

    private readonly HashSet<ILocalSymbol> _ambiguous =
        new(SymbolEqualityComparer.Default);

    public bool IsAlias(ILocalSymbol local) => _targets.ContainsKey(local);

    public void Register(ILocalSymbol alias, ILocalSymbol? target)
    {
        if (!_targets.TryGetValue(alias, out var targets))
        {
            targets = new HashSet<ILocalSymbol>(SymbolEqualityComparer.Default);
            _targets.Add(alias, targets);
        }

        if (target is null)
        {
            _ambiguous.Add(alias);
            return;
        }

        targets.Add(target);
    }

    public void MarkReassigned(ILocalSymbol alias, ILocalSymbol? target)
    {
        _ambiguous.Add(alias);
        Register(alias, target);
    }

    public IReadOnlyList<ILocalSymbol> GetRoots(ILocalSymbol local, out bool isAmbiguous)
    {
        isAmbiguous = _ambiguous.Contains(local);
        var roots = new List<ILocalSymbol>();
        var pending = new Stack<ILocalSymbol>();
        var visited = new HashSet<ILocalSymbol>(SymbolEqualityComparer.Default);
        pending.Push(local);

        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (!visited.Add(current))
            {
                isAmbiguous = true;
                continue;
            }

            if (_ambiguous.Contains(current))
            {
                isAmbiguous = true;
            }

            if (!_targets.TryGetValue(current, out var targets))
            {
                roots.Add(current);
                continue;
            }

            if (targets.Count != 1)
            {
                isAmbiguous = true;
            }

            foreach (var target in targets)
            {
                pending.Push(target);
            }
        }

        return roots;
    }
}

/// <summary>
/// A conservative code-flow graph for a declaration body. It records writes to
/// locals and the conditional regions in which they occur. It deliberately
/// models only the constructs needed for dominance queries; it is not a full
/// Roslyn control-flow graph.
/// </summary>
public sealed class CodeFlowGraph
{
    private readonly CodeFlowWrite[] _writes;
    private readonly Dictionary<ILocalSymbol, List<CodeFlowWrite>> _writesByLocal;
    private readonly IReadOnlyList<CodeFlowLabel> _labels;
    private readonly IReadOnlyList<CodeFlowGoto> _gotos;
    private readonly RefAliasTracker _refAliases;

    internal CodeFlowGraph(
        CodeFlowRegion root,
        IEnumerable<CodeFlowWrite> writes,
        IReadOnlyList<CodeFlowLabel> labels,
        IReadOnlyList<CodeFlowGoto> gotos,
        RefAliasTracker refAliases)
    {
        Root = root;
        _labels = labels;
        _gotos = gotos;
        _refAliases = refAliases;

        // OrderBy is stable, which keeps call-site writes inserted in call order
        // when they share the invocation's end position.
        _writes = writes.OrderBy(static write => write.Position).ToArray();

        _writesByLocal = new(CodeFlowSymbolComparer<ILocalSymbol>.Instance);
        foreach (var write in _writes)
        {
            if (!_writesByLocal.TryGetValue(write.Local, out var localWrites))
            {
                localWrites = [];
                _writesByLocal.Add(write.Local, localWrites);
            }

            localWrites.Add(write);
        }
    }

    public CodeFlowRegion Root { get; }
    public IReadOnlyList<CodeFlowWrite> Writes => _writes;

    /// <summary>
    /// Returns the last write to <paramref name="local"/> before
    /// <paramref name="position"/> that dominates the access, or null when the
    /// value is not unambiguously determined on every path to the access.
    /// </summary>
    public CodeFlowWrite? FindLastDominatingWrite(ILocalSymbol local, int position)
    {
        // Reads through a ref local alias observe writes to the aliased local.
        // A reassigned or otherwise ambiguous alias cannot identify one target.
        ILocalSymbol resolvedLocal;
        if (_refAliases.IsAlias(local))
        {
            var roots = _refAliases.GetRoots(local, out var isAmbiguous);
            if (isAmbiguous || roots.Count != 1)
            {
                return null;
            }

            resolvedLocal = roots[0];
        }
        else
        {
            resolvedLocal = local;
        }

        if (!_writesByLocal.TryGetValue(resolvedLocal, out var writes))
        {
            return null;
        }

        var accessRegion = FindDeepestRegion(position);
        if (accessRegion is null)
        {
            return null;
        }

        CodeFlowWrite? lastDominating = null;
        List<CodeFlowWrite>? candidates = _gotos.Count > 0 ? [] : null;
        foreach (var write in writes)
        {
            if (write.Position >= position)
            {
                break;
            }

            candidates?.Add(write);

            // A write inside a nested function does not execute merely because
            // its declaration appears earlier in the body. Its execution is
            // represented by the writes synthesized at direct call sites, or by
            // a deferred marker at the escape/declaration point. An access that
            // lives inside the same nested function still observes the write.
            if (write.Region.IsInside(CodeFlowRegionKind.NestedFunction)
                && !write.Region.IsAncestorOf(accessRegion))
            {
                continue;
            }

            // A deferred marker means the function may run at an unknown time.
            // Accesses inside that function are handled by its own writes.
            if (write.DeferredFunctionRegion is not null)
            {
                if (write.DeferredFunctionRegion.IsAncestorOf(accessRegion))
                {
                    continue;
                }

                return null;
            }

            // A write in a conditional region that is not on the access path
            // could have skipped execution. In that case the value is
            // ambiguous.
            if (!write.Region.IsAncestorOf(accessRegion))
            {
                return null;
            }

            lastDominating = write;
        }

        // A goto can skip a write on the way to its label, or loop back so a
        // write after the access is observed by a later iteration.
        if (candidates is not null
            && IsBypassedByGoto(resolvedLocal, position, accessRegion, candidates))
        {
            return null;
        }

        return lastDominating;
    }

    private bool IsBypassedByGoto(
        ILocalSymbol local,
        int position,
        CodeFlowRegion accessRegion,
        IReadOnlyList<CodeFlowWrite> candidates)
    {
        var accessScope = FindFunctionScope(accessRegion);
        foreach (var jump in _gotos)
        {
            if (jump.CaseOrDefault)
            {
                // A goto case/default may re-enter a switch section. Without
                // resolving the target, treat any write between the access and
                // the jump as observable by a later iteration of that section.
                if (jump.Position <= position
                    || !ReferenceEquals(accessScope, jump.Scope)
                    || FindRegion(accessRegion, CodeFlowRegionKind.Switch) is not { } accessSwitch
                    || !ReferenceEquals(
                        FindRegion(jump.Region, CodeFlowRegionKind.Switch),
                        accessSwitch))
                {
                    continue;
                }

                if (HasWriteBetween(local, position, jump.Position, jump.Scope))
                {
                    return true;
                }

                continue;
            }

            if (jump.TargetName is null)
            {
                continue;
            }

            foreach (var label in _labels)
            {
                if (!string.Equals(label.Name, jump.TargetName, StringComparison.Ordinal)
                    || !ReferenceEquals(label.Scope, jump.Scope)
                    || !ReferenceEquals(accessScope, label.Scope)
                    || position < label.Position)
                {
                    continue;
                }

                if (jump.Position < label.Position)
                {
                    // A forward goto enters at the label, so writes between the
                    // jump and the label may have been skipped.
                    if (candidates.Any(write =>
                        write.Position > jump.Position
                        && write.Position < label.Position))
                    {
                        return true;
                    }
                }
                else if (jump.Position > position)
                {
                    // A backward goto can carry a write made after the access
                    // into the next iteration that reaches the access again.
                    if (HasWriteBetween(local, position, jump.Position, jump.Scope))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private bool HasWriteBetween(
        ILocalSymbol local,
        int start,
        int end,
        CodeFlowRegion scope)
    {
        foreach (var write in _writes)
        {
            if (write.Position <= start
                || write.Position >= end
                || !SymbolEqualityComparer.Default.Equals(write.Local, local))
            {
                continue;
            }

            if (ReferenceEquals(FindFunctionScope(write.Region), scope))
            {
                return true;
            }
        }

        return false;
    }

    private static CodeFlowRegion? FindRegion(CodeFlowRegion start, CodeFlowRegionKind kind)
    {
        for (var current = start; current is not null; current = current.Parent)
        {
            if (current.Kind == kind)
            {
                return current;
            }
        }

        return null;
    }

    private static CodeFlowRegion FindFunctionScope(CodeFlowRegion region)
    {
        var current = region;
        while (current.Parent is not null)
        {
            if (current.Kind == CodeFlowRegionKind.NestedFunction)
            {
                return current;
            }

            current = current.Parent;
        }

        return current;
    }

    public bool IsInsideTryBlock(int position)
    {
        return FindDeepestRegion(position)?.IsInside(CodeFlowRegionKind.Try) is true;
    }

    public CodeFlowRegion? FindDeepestRegion(int position)
    {
        var region = Root;
        while (true)
        {
            CodeFlowRegion? child = null;
            var children = region.Children;
            for (int i = 0; i < children.Count; i++)
            {
                var candidate = children[i];
                if (candidate.Span.Contains(position))
                {
                    child = candidate;
                    break;
                }
            }

            if (child is null)
            {
                return region;
            }

            region = child;
        }
    }
}

/// <summary>
/// A small bounded cache of <see cref="CodeFlowGraph"/>s keyed by declaration
/// syntax tree, declaration span and semantic model. The analyzer uses one
/// instance so multiple dynamic accesses in the same declaration share a single
/// walk over the body instead of rebuilding the graph for every access.
/// </summary>
/// <remarks>
/// The cache holds at most <see cref="Capacity"/> graphs. A semantic model
/// (and its compilation) is retained only while its graph stays in the cache,
/// so a long-lived analyzer instance cannot accumulate semantic models without
/// bound.
/// </remarks>
public sealed class CodeFlowGraphCache
{
    /// <summary>
    /// The number of graphs retained by a cache created without an explicit
    /// capacity.
    /// </summary>
    public const int DefaultCapacity = 32;

    private readonly int _capacity;
    private readonly object _gate = new();
    private readonly Dictionary<CacheKey, LinkedListNode<CacheEntry>> _entries = [];
    private readonly LinkedList<CacheEntry> _recency = [];
    private int _buildCount;
    private int _hitCount;

    public CodeFlowGraphCache()
        : this(DefaultCapacity)
    {
    }

    /// <summary>
    /// Creates a cache that retains at most <paramref name="capacity"/> graphs.
    /// </summary>
    public CodeFlowGraphCache(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        _capacity = capacity;
    }

    public int Capacity => _capacity;

    /// <summary>The number of graphs currently retained.</summary>
    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _entries.Count;
            }
        }
    }

    /// <summary>The number of graphs actually built by this cache.</summary>
    public int BuildCount => _buildCount;

    /// <summary>The number of requests served from the cache.</summary>
    public int HitCount => _hitCount;

    /// <summary>
    /// Returns the cached graph for <paramref name="declaration"/>, building it
    /// on the first request.
    /// </summary>
    public CodeFlowGraph GetOrBuild(
        SyntaxNode declaration,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (declaration is null)
        {
            throw new ArgumentNullException(nameof(declaration));
        }

        if (semanticModel is null)
        {
            throw new ArgumentNullException(nameof(semanticModel));
        }

        var key = new CacheKey(declaration.SyntaxTree, declaration.Span, semanticModel);
        lock (_gate)
        {
            if (_entries.TryGetValue(key, out var cached))
            {
                _recency.Remove(cached);
                _recency.AddFirst(cached);
                _hitCount++;
                return cached.Value.Graph;
            }
        }

        var graph = CodeFlowWalker.Build(declaration, semanticModel, cancellationToken);
        Interlocked.Increment(ref _buildCount);

        lock (_gate)
        {
            if (_entries.TryGetValue(key, out var raced))
            {
                _recency.Remove(raced);
                _recency.AddFirst(raced);
                return raced.Value.Graph;
            }

            var node = _recency.AddFirst(new CacheEntry(key, graph));
            _entries.Add(key, node);

            while (_entries.Count > _capacity)
            {
                var last = _recency.Last;
                if (last is null)
                {
                    break;
                }

                _recency.RemoveLast();
                _entries.Remove(last.Value.Key);
            }

            return graph;
        }
    }

    /// <summary>Removes every retained graph.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _entries.Clear();
            _recency.Clear();
        }
    }

    private readonly struct CacheKey : IEquatable<CacheKey>
    {
        public CacheKey(SyntaxTree tree, TextSpan span, SemanticModel model)
        {
            Tree = tree;
            Span = span;
            Model = model;
        }

        public SyntaxTree Tree { get; }
        public TextSpan Span { get; }
        public SemanticModel Model { get; }

        public bool Equals(CacheKey other)
        {
            return ReferenceEquals(Tree, other.Tree)
                && Span == other.Span
                && ReferenceEquals(Model, other.Model);
        }

        public override bool Equals(object? obj)
        {
            return obj is CacheKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = RuntimeHelpers.GetHashCode(Tree);
                hash = (hash * 397) ^ Span.GetHashCode();
                hash = (hash * 397) ^ RuntimeHelpers.GetHashCode(Model);
                return hash;
            }
        }
    }

    private sealed class CacheEntry
    {
        public CacheEntry(CacheKey key, CodeFlowGraph graph)
        {
            Key = key;
            Graph = graph;
        }

        public CacheKey Key { get; }
        public CodeFlowGraph Graph { get; }
    }
}

/// <summary>
/// Builds a conservative <see cref="CodeFlowGraph"/> for a declaration body.
/// </summary>
public static class CodeFlowWalker
{
    public static CodeFlowGraph Build(
        SyntaxNode declaration,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var builder = new Builder(
            semanticModel,
            new AnalysisSession(semanticModel.Compilation),
            cancellationToken);
        return builder.Build(declaration);
    }

    /// <summary>
    /// State shared by all builders that analyze one compilation. The session
    /// prevents recursive private static method analysis from looping and
    /// caches the parameter effects of each analyzed method.
    /// </summary>
    private sealed class AnalysisSession(Compilation compilation)
    {
        public Compilation Compilation { get; } = compilation;

        public Dictionary<IMethodSymbol, FunctionEffects?> ExternalMethodEffects { get; }
            = new(CodeFlowSymbolComparer<IMethodSymbol>.Instance);

        public HashSet<IMethodSymbol> MethodsInProgress { get; }
            = new(CodeFlowSymbolComparer<IMethodSymbol>.Instance);
    }

    /// <summary>
    /// The caller-visible effects of invoking a function: writes to captured
    /// locals/parameters, and writes to its own parameters (used for
    /// <c>ref</c>/<c>out</c> arguments). A null value means the write exists but
    /// its value is not statically known.
    /// </summary>
    private sealed class FunctionEffects
    {
        public Dictionary<ISymbol, IOperation?> CapturedWrites { get; }
            = new(CodeFlowSymbolComparer<ISymbol>.Instance);

        public Dictionary<IParameterSymbol, IOperation?> ParameterWrites { get; }
            = new(CodeFlowSymbolComparer<IParameterSymbol>.Instance);
    }

    private abstract class FlowEvent(int position, int sequence)
    {
        public int Position { get; } = position;
        public int Sequence { get; } = sequence;
    }

    private sealed class WriteEvent(
        ISymbol target,
        IOperation? value,
        bool guaranteed,
        int position,
        int sequence)
        : FlowEvent(position, sequence)
    {
        public ISymbol Target { get; } = target;
        public IOperation? Value { get; } = value;

        /// <summary>
        /// True when the write executes on every path through the function,
        /// false when a conditional region can skip it.
        /// </summary>
        public bool Guaranteed { get; } = guaranteed;
    }

    private enum CallTargetKind
    {
        /// <summary>An anonymous function whose scope is already known.</summary>
        Scope,

        /// <summary>A local function declaration in the analyzed body.</summary>
        LocalFunctionDeclaration,

        /// <summary>A private static method declared in this compilation.</summary>
        ExternalMethod,
    }

    private readonly struct ArgumentBinding(
        IParameterSymbol? parameter,
        ISymbol target,
        bool isOut)
    {
        public IParameterSymbol? Parameter { get; } = parameter;
        public ISymbol Target { get; } = target;
        public bool IsOut { get; } = isOut;
    }

    private sealed class CallEvent(
        CallTargetKind kind,
        FunctionScope? scope,
        LocalFunctionStatementSyntax? localFunction,
        IMethodSymbol? method,
        IReadOnlyList<ArgumentBinding> bindings,
        CodeFlowRegion region,
        int position,
        int sequence)
        : FlowEvent(position, sequence)
    {
        public CallTargetKind Kind { get; } = kind;
        public FunctionScope? Scope { get; } = scope;
        public LocalFunctionStatementSyntax? LocalFunction { get; } = localFunction;
        public IMethodSymbol? Method { get; } = method;
        public IReadOnlyList<ArgumentBinding> Bindings { get; } = bindings;
        public CodeFlowRegion Region { get; } = region;
    }

    private sealed class FunctionScope(
        SyntaxNode declaration,
        CodeFlowRegion region,
        FunctionScope? parent)
    {
        public SyntaxNode Declaration { get; } = declaration;
        public CodeFlowRegion Region { get; } = region;
        public FunctionScope? Parent { get; } = parent;
        public List<FlowEvent> Events { get; } = [];
        public FunctionEffects? Effects { get; set; }
        public bool IsRoot { get; set; }

        /// <summary>
        /// Null when every invocation is modeled; otherwise the source
        /// position at which the function may start executing without a
        /// modeled call (its declaration or an escape point).
        /// </summary>
        public int? DeferredPosition { get; set; }
    }

    private sealed class EffectAccumulator
    {
        private readonly Dictionary<ISymbol, EffectState> _states
            = new(CodeFlowSymbolComparer<ISymbol>.Instance);

        public void ApplyWrite(ISymbol target, IOperation? value, bool guaranteed)
        {
            if (guaranteed)
            {
                // A definitely executed write overrides every earlier path.
                _states[target] = new EffectState(true, value, false);
                return;
            }

            if (_states.TryGetValue(target, out var state) && state.HasDefiniteWrite)
            {
                _states[target] = new EffectState(
                    state.HasDefiniteWrite, state.DefiniteValue, true);
                return;
            }

            _states[target] = new EffectState(false, null, true);
        }

        public FunctionEffects ToFunctionEffects(FunctionScope scope)
        {
            var effects = new FunctionEffects();
            foreach (var pair in _states)
            {
                IOperation? value = pair.Value.HasDefiniteWrite && !pair.Value.Ambiguous
                    ? pair.Value.DefiniteValue
                    : null;
                AddEffect(scope, effects, pair.Key, value);
            }

            return effects;
        }

        private readonly struct EffectState(
            bool hasDefiniteWrite,
            IOperation? definiteValue,
            bool ambiguous)
        {
            public bool HasDefiniteWrite { get; } = hasDefiniteWrite;
            public IOperation? DefiniteValue { get; } = definiteValue;
            public bool Ambiguous { get; } = ambiguous;
        }
    }

    private static void AddEffect(
        FunctionScope scope,
        FunctionEffects effects,
        ISymbol target,
        IOperation? value)
    {
        switch (target)
        {
            case ILocalSymbol local:
                if (!IsDeclaredWithin(scope.Declaration, local))
                {
                    effects.CapturedWrites[local] = value;
                }

                break;

            case IParameterSymbol parameter:
                if (IsDeclaredWithin(scope.Declaration, parameter))
                {
                    effects.ParameterWrites[parameter] = value;
                }
                else
                {
                    effects.CapturedWrites[parameter] = value;
                }

                break;
        }
    }

    private static bool IsDeclaredWithin(SyntaxNode declaration, ISymbol symbol)
    {
        foreach (var reference in symbol.DeclaringSyntaxReferences)
        {
            if (reference.SyntaxTree == declaration.SyntaxTree
                && declaration.Span.Contains(reference.Span))
            {
                return true;
            }
        }

        return false;
    }

    private sealed class DelegateTracking(ILocalSymbol local)
    {
        public ILocalSymbol Local { get; } = local;
        public AnonymousFunctionExpressionSyntax? Lambda { get; set; }
        public int InvocationCount { get; set; }
        public int? EscapePosition { get; set; }
    }

    private sealed class LocalFunctionTracking(
        IMethodSymbol symbol,
        LocalFunctionStatementSyntax declaration)
    {
        public IMethodSymbol Symbol { get; } = symbol;
        public LocalFunctionStatementSyntax Declaration { get; } = declaration;
        public int InvocationCount { get; set; }
        public int? EscapePosition { get; set; }
    }

    private sealed class DelegateAssignmentInfo
    {
        public List<AnonymousFunctionExpressionSyntax> Lambdas { get; } = [];
        public bool HasUnknownAssignment { get; set; }
    }

    private sealed class Builder
    {
        private readonly SemanticModel _semanticModel;
        private readonly AnalysisSession _session;
        private readonly CancellationToken _cancellationToken;

        private readonly List<CodeFlowWrite> _writes = [];
        private readonly List<CodeFlowLabel> _labels = [];
        private readonly List<CodeFlowGoto> _gotos = [];
        private readonly RefAliasTracker _refAliases = new();
        private readonly List<FunctionScope> _scopes = [];
        private readonly List<CallEvent> _callSites = [];
        private readonly Dictionary<LocalFunctionStatementSyntax, FunctionScope> _scopesByDeclaration = [];
        private readonly Dictionary<AnonymousFunctionExpressionSyntax, FunctionScope> _scopesByAnonymousFunction = [];

        private readonly Dictionary<ILocalSymbol, DelegateTracking> _delegates
            = new(CodeFlowSymbolComparer<ILocalSymbol>.Instance);

        private readonly Dictionary<IMethodSymbol, LocalFunctionTracking> _localFunctions
            = new(CodeFlowSymbolComparer<IMethodSymbol>.Instance);

        private readonly HashSet<SyntaxNode> _modeledFunctions = [];
        private readonly Dictionary<SyntaxNode, int> _deferredPositions = [];

        private HashSet<FunctionScope> _recursiveScopes = [];
        private CodeFlowRegion _rootRegion = null!;
        private FunctionScope _rootScope = null!;
        private FunctionScope _currentScope = null!;
        private int _sequence;

        public Builder(
            SemanticModel semanticModel,
            AnalysisSession session,
            CancellationToken cancellationToken)
        {
            _semanticModel = semanticModel;
            _session = session;
            _cancellationToken = cancellationToken;
        }

        public CodeFlowGraph Build(SyntaxNode declaration)
        {
            var body = GetBody(declaration);
            var span = body?.Span ?? declaration.Span;

            _rootRegion = new CodeFlowRegion(CodeFlowRegionKind.Root, null, span);
            _rootScope = new FunctionScope(declaration, _rootRegion, null)
            {
                IsRoot = true,
            };
            _scopes.Add(_rootScope);
            _currentScope = _rootScope;

            PrepareNestedFunctionTracking(declaration);

            switch (body)
            {
                case BlockSyntax block:
                    VisitStatements(block, _rootRegion);
                    break;

                case ExpressionSyntax expression:
                    VisitExpression(expression, _rootRegion);
                    break;
            }

            FinalizeScopes();

            return new(_rootRegion, _writes, _labels, _gotos, _refAliases);
        }

        /// <summary>
        /// Returns the effects of the declaration that was analyzed. Used when a
        /// private static method is analyzed as an external callee.
        /// </summary>
        public FunctionEffects GetRootEffects()
        {
            return GetEffects(_rootScope);
        }

        private static SyntaxNode? GetBody(SyntaxNode declaration)
        {
            return declaration switch
            {
                MethodDeclarationSyntax method => (SyntaxNode?)method.Body ?? method.ExpressionBody?.Expression,
                ConstructorDeclarationSyntax constructor => (SyntaxNode?)constructor.Body ?? constructor.ExpressionBody?.Expression,
                DestructorDeclarationSyntax destructor => (SyntaxNode?)destructor.Body ?? destructor.ExpressionBody?.Expression,
                AccessorDeclarationSyntax accessor => (SyntaxNode?)accessor.Body ?? accessor.ExpressionBody?.Expression,
                LocalFunctionStatementSyntax localFunction => (SyntaxNode?)localFunction.Body ?? localFunction.ExpressionBody?.Expression,
                AnonymousFunctionExpressionSyntax anonymousFunction => (SyntaxNode?)anonymousFunction.Body ?? anonymousFunction.ExpressionBody,
                _ => null,
            };
        }

        /// <summary>
        /// Visits the children of a statement list in order and returns false
        /// when an unconditional transfer ends the list. Statements after a
        /// transfer are unreachable and must not contribute writes.
        /// </summary>
        private bool VisitStatements(SyntaxNode node, CodeFlowRegion region)
        {
            foreach (var child in node.ChildNodes())
            {
                if (!VisitStatement(child, region))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Visits one statement and returns true when control can normally
        /// continue with the next statement in the same list.
        /// </summary>
        private bool VisitStatement(SyntaxNode node, CodeFlowRegion region)
        {
            switch (node)
            {
                case LocalDeclarationStatementSyntax localDeclaration:
                    VisitLocalDeclaration(localDeclaration, region);
                    return true;

                case ExpressionStatementSyntax expressionStatement:
                    VisitExpression(expressionStatement.Expression, region);
                    return true;

                case IfStatementSyntax ifStatement:
                    return VisitIf(ifStatement, region);

                case ForStatementSyntax forStatement:
                    VisitFor(forStatement, region);
                    return true;

                case ForEachStatementSyntax forEachStatement:
                    VisitForEach(forEachStatement, region);
                    return true;

                case WhileStatementSyntax whileStatement:
                    VisitLoop(whileStatement.Condition, whileStatement.Statement, whileStatement.Span, region);
                    return true;

                case DoStatementSyntax doStatement:
                    VisitLoop(doStatement.Condition, doStatement.Statement, doStatement.Span, region);
                    return true;

                case SwitchStatementSyntax switchStatement:
                    VisitSwitch(switchStatement, region);
                    return true;

                case TryStatementSyntax tryStatement:
                    VisitTry(tryStatement, region);
                    return true;

                case LockStatementSyntax lockStatement:
                    VisitScopedBody(
                        CodeFlowRegionKind.Lock,
                        lockStatement.Expression,
                        lockStatement.Statement,
                        lockStatement.Span,
                        region);
                    return true;

                case UsingStatementSyntax usingStatement:
                    VisitScopedBody(
                        CodeFlowRegionKind.Using,
                        usingStatement.Expression,
                        usingStatement.Statement,
                        usingStatement.Span,
                        region);
                    return true;

                case BlockSyntax block:
                    return VisitStatements(block, region);

                case LocalFunctionStatementSyntax localFunction:
                    VisitNestedFunction(localFunction, region);
                    return true;

                case AnonymousFunctionExpressionSyntax anonymousFunction:
                    VisitNestedFunction(anonymousFunction, region);
                    return true;

                case ReturnStatementSyntax returnStatement:
                    if (returnStatement.Expression is not null)
                    {
                        VisitExpression(returnStatement.Expression, region);
                    }

                    return false;

                case ThrowStatementSyntax throwStatement:
                    if (throwStatement.Expression is not null)
                    {
                        VisitExpression(throwStatement.Expression, region);
                    }

                    return false;

                case GotoStatementSyntax gotoStatement:
                    if (gotoStatement.Expression is not null)
                    {
                        VisitExpression(gotoStatement.Expression, region);
                    }

                    _gotos.Add(new CodeFlowGoto(
                        gotoStatement.Expression is IdentifierNameSyntax identifier
                            ? identifier.Identifier.ValueText
                            : null,
                        gotoStatement.SpanStart,
                        !gotoStatement.CaseOrDefaultKeyword.IsKind(SyntaxKind.None),
                        FindFunctionScope(region),
                        region));
                    return false;

                case LabeledStatementSyntax labeledStatement:
                    return VisitLabeledStatement(labeledStatement, region);

                case BreakStatementSyntax:
                case ContinueStatementSyntax:
                    return false;

                case YieldStatementSyntax yieldStatement
                    when yieldStatement.IsKind(SyntaxKind.YieldBreakStatement):
                    return false;

                default:
                    VisitChildExpressions(node, region);
                    return true;
            }
        }

        private bool VisitIf(IfStatementSyntax ifStatement, CodeFlowRegion parent)
        {
            var ifRegion = new CodeFlowRegion(
                CodeFlowRegionKind.If, parent, ifStatement.Span);
            VisitExpression(ifStatement.Condition, ifRegion);

            var thenCompletesNormally = ifStatement.Statement is BlockSyntax thenBlock
                ? VisitStatements(thenBlock, ifRegion)
                : VisitStatement(ifStatement.Statement, ifRegion);

            var elseCompletesNormally = true;
            if (ifStatement.Else is not null)
            {
                var elseRegion = new CodeFlowRegion(
                    CodeFlowRegionKind.Else, parent, ifStatement.Else.Span);
                elseCompletesNormally = ifStatement.Else.Statement is BlockSyntax elseBlock
                    ? VisitStatements(elseBlock, elseRegion)
                    : VisitStatement(ifStatement.Else.Statement, elseRegion);
            }

            // The statement after the if is reachable when either the then
            // branch or the else/fall-through path completes normally.
            return thenCompletesNormally || elseCompletesNormally;
        }

        private bool VisitLabeledStatement(
            LabeledStatementSyntax labeledStatement,
            CodeFlowRegion parent)
        {
            _labels.Add(new CodeFlowLabel(
                labeledStatement.Identifier.ValueText,
                labeledStatement.SpanStart,
                FindFunctionScope(parent)));

            // A label is a jump target, not a conditional region: code after it
            // stays in the enclosing region. Goto edges are applied by the
            // dominance query, so a straight-line label adds no ambiguity.
            return VisitStatement(labeledStatement.Statement, parent);
        }

        private static CodeFlowRegion FindFunctionScope(CodeFlowRegion region)
        {
            var current = region;
            while (current.Parent is not null)
            {
                if (current.Kind == CodeFlowRegionKind.NestedFunction)
                {
                    return current;
                }

                current = current.Parent;
            }

            return current;
        }

        private void VisitFor(ForStatementSyntax forStatement, CodeFlowRegion parent)
        {
            var loopRegion = new CodeFlowRegion(
                CodeFlowRegionKind.Loop, parent, forStatement.Span);

            if (forStatement.Declaration is not null)
            {
                VisitVariableDeclaration(forStatement.Declaration, loopRegion);
            }

            foreach (var initializer in forStatement.Initializers)
            {
                VisitExpression(initializer, loopRegion);
            }

            if (forStatement.Condition is not null)
            {
                VisitExpression(forStatement.Condition, loopRegion);
            }

            foreach (var incrementor in forStatement.Incrementors)
            {
                VisitExpression(incrementor, loopRegion);
            }

            VisitStatement(forStatement.Statement, loopRegion);
        }

        private void VisitForEach(ForEachStatementSyntax forEachStatement, CodeFlowRegion parent)
        {
            var loopRegion = new CodeFlowRegion(
                CodeFlowRegionKind.Loop, parent, forEachStatement.Span);
            VisitExpression(forEachStatement.Expression, loopRegion);
            VisitStatement(forEachStatement.Statement, loopRegion);
        }

        private void VisitLoop(
            ExpressionSyntax condition,
            StatementSyntax body,
            TextSpan span,
            CodeFlowRegion parent)
        {
            var loopRegion = new CodeFlowRegion(
                CodeFlowRegionKind.Loop, parent, span);
            VisitExpression(condition, loopRegion);
            VisitStatement(body, loopRegion);
        }

        private void VisitSwitch(SwitchStatementSyntax switchStatement, CodeFlowRegion parent)
        {
            var switchRegion = new CodeFlowRegion(
                CodeFlowRegionKind.Switch, parent, switchStatement.Span);
            VisitExpression(switchStatement.Expression, switchRegion);

            foreach (var section in switchStatement.Sections)
            {
                var caseRegion = new CodeFlowRegion(
                    CodeFlowRegionKind.SwitchCase, switchRegion, section.Span);
                VisitStatements(section, caseRegion);
            }
        }

        /// <summary>
        /// A switch expression evaluates exactly one arm, so every write inside
        /// an arm is conditional. Arms get their own regions under a switch
        /// region, mirroring statement switch sections; a write in one arm can
        /// therefore never dominate an access after the expression.
        /// </summary>
        private void VisitSwitchExpression(
            SwitchExpressionSyntax switchExpression,
            CodeFlowRegion parent)
        {
            var switchRegion = new CodeFlowRegion(
                CodeFlowRegionKind.Switch, parent, switchExpression.Span);
            VisitExpression(switchExpression.GoverningExpression, switchRegion);

            foreach (var arm in switchExpression.Arms)
            {
                var armRegion = new CodeFlowRegion(
                    CodeFlowRegionKind.SwitchCase, switchRegion, arm.Span);
                if (arm.WhenClause is not null)
                {
                    VisitExpression(arm.WhenClause.Condition, armRegion);
                }

                VisitExpression(arm.Expression, armRegion);
            }
        }

        private void VisitTry(TryStatementSyntax tryStatement, CodeFlowRegion parent)
        {
            // The try block, every catch clause and the finally block are
            // siblings. This encodes exception edges: a write inside one of them
            // cannot dominate an access in another or after the whole statement,
            // while a write earlier in the same clause still dominates a later
            // access in that clause.
            var tryRegion = new CodeFlowRegion(
                CodeFlowRegionKind.Try, parent, tryStatement.Block.Span);
            VisitStatements(tryStatement.Block, tryRegion);

            foreach (var catchClause in tryStatement.Catches)
            {
                var catchRegion = new CodeFlowRegion(
                    CodeFlowRegionKind.Catch, parent, catchClause.Span);
                if (catchClause.Filter is not null)
                {
                    VisitExpression(catchClause.Filter.FilterExpression, catchRegion);
                }

                VisitStatements(catchClause.Block, catchRegion);
            }

            if (tryStatement.Finally is not null)
            {
                var finallyRegion = new CodeFlowRegion(
                    CodeFlowRegionKind.Finally, parent, tryStatement.Finally.Span);
                VisitStatements(tryStatement.Finally.Block, finallyRegion);
            }
        }

        private void VisitScopedBody(
            CodeFlowRegionKind kind,
            ExpressionSyntax? expression,
            StatementSyntax body,
            TextSpan span,
            CodeFlowRegion parent)
        {
            var region = new CodeFlowRegion(kind, parent, span);
            if (expression is not null)
            {
                VisitExpression(expression, region);
            }

            VisitStatement(body, region);
        }

        private void VisitLocalDeclaration(
            LocalDeclarationStatementSyntax declaration,
            CodeFlowRegion region)
        {
            VisitVariableDeclaration(declaration.Declaration, region);
        }

        private void VisitVariableDeclaration(
            VariableDeclarationSyntax declaration,
            CodeFlowRegion region)
        {
            foreach (var variable in declaration.Variables)
            {
                var local = _semanticModel.GetDeclaredSymbol(
                    variable, _cancellationToken) as ILocalSymbol;
                if (local is null)
                {
                    continue;
                }

                if (variable.Initializer is { Value: RefExpressionSyntax refExpression })
                {
                    // A ref local alias does not write the aliased storage; it
                    // only makes later reads and writes observe that storage.
                    var target = _semanticModel.GetSymbolInfo(
                        refExpression.Expression, _cancellationToken).Symbol as ILocalSymbol;
                    _refAliases.Register(local, target);
                    VisitExpression(refExpression.Expression, region);
                    continue;
                }

                if (variable.Initializer is null)
                {
                    continue;
                }

                var value = _semanticModel.GetOperation(
                    variable.Initializer.Value, _cancellationToken);
                RecordLocalWrite(local, value, variable.SpanStart, region);
                VisitExpression(variable.Initializer.Value, region);
            }
        }

        private void VisitExpression(ExpressionSyntax expression, CodeFlowRegion region)
        {
            switch (expression)
            {
                case AssignmentExpressionSyntax assignment:
                    VisitAssignment(assignment, region);
                    return;

                case PrefixUnaryExpressionSyntax prefix
                    when prefix.IsKind(SyntaxKind.PreIncrementExpression)
                        || prefix.IsKind(SyntaxKind.PreDecrementExpression):
                    VisitIncrement(prefix.Operand, prefix.SpanStart, region);
                    return;

                case PostfixUnaryExpressionSyntax postfix
                    when postfix.IsKind(SyntaxKind.PostIncrementExpression)
                        || postfix.IsKind(SyntaxKind.PostDecrementExpression):
                    VisitIncrement(postfix.Operand, postfix.SpanStart, region);
                    return;

                case InvocationExpressionSyntax invocation:
                    VisitInvocation(invocation, region);
                    return;

                case SwitchExpressionSyntax switchExpression:
                    VisitSwitchExpression(switchExpression, region);
                    return;

                case AnonymousFunctionExpressionSyntax anonymousFunction:
                    VisitNestedFunction(anonymousFunction, region);
                    return;
            }

            VisitChildExpressions(expression, region);
        }

        private void VisitAssignment(AssignmentExpressionSyntax assignment, CodeFlowRegion region)
        {
            if (assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
            {
                if (assignment.Left is TupleExpressionSyntax
                    or DeclarationExpressionSyntax)
                {
                    // Record at the end of the statement: the right-hand side is
                    // evaluated before any target is written.
                    RecordDeconstructionTarget(
                        assignment.Left,
                        assignment.Right,
                        assignment.Span.End,
                        region);
                    VisitExpression(assignment.Right, region);
                    return;
                }

                if (assignment.Right is RefExpressionSyntax refExpression
                    && _semanticModel.GetSymbolInfo(
                        assignment.Left, _cancellationToken).Symbol is ILocalSymbol alias
                    && _refAliases.IsAlias(alias))
                {
                    // `alias = ref other;` reseats the alias. Keep every prior
                    // target as a possible destination and stop claiming exact
                    // values through the alias.
                    var refTarget = _semanticModel.GetSymbolInfo(
                        refExpression.Expression, _cancellationToken).Symbol as ILocalSymbol;
                    _refAliases.MarkReassigned(alias, refTarget);
                    VisitExpression(refExpression.Expression, region);
                    return;
                }
            }

            var target = _semanticModel.GetSymbolInfo(
                assignment.Left, _cancellationToken).Symbol;
            if (target is ILocalSymbol or IParameterSymbol)
            {
                IOperation? value = assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
                    ? _semanticModel.GetOperation(assignment.Right, _cancellationToken)
                    : null;

                if (target is ILocalSymbol local)
                {
                    RecordLocalWrite(local, value, assignment.SpanStart, region);
                }
                else
                {
                    RecordParameterWrite(
                        (IParameterSymbol)target, value, assignment.SpanStart, region);
                }
            }

            // The left side can itself contain calls with ref/out arguments,
            // for example an indexer argument.
            VisitExpression(assignment.Left, region);
            VisitExpression(assignment.Right, region);
        }

        private void RecordDeconstructionTarget(
            ExpressionSyntax target,
            ExpressionSyntax? valueExpression,
            int position,
            CodeFlowRegion region)
        {
            switch (target)
            {
                case TupleExpressionSyntax tuple:
                {
                    var valueTuple = valueExpression as TupleExpressionSyntax;
                    if (valueTuple?.Arguments.Count != tuple.Arguments.Count)
                    {
                        valueTuple = null;
                    }

                    for (int i = 0; i < tuple.Arguments.Count; i++)
                    {
                        RecordDeconstructionTarget(
                            tuple.Arguments[i].Expression,
                            valueTuple?.Arguments[i].Expression,
                            position,
                            region);
                    }

                    return;
                }

                case DeclarationExpressionSyntax declaration:
                    RecordDesignationWrites(
                        declaration.Designation, valueExpression, position, region);
                    return;

                default:
                {
                    var local = _semanticModel.GetSymbolInfo(
                        target, _cancellationToken).Symbol as ILocalSymbol;
                    if (local is not null)
                    {
                        RecordWrite(
                            local,
                            GetValueOperation(valueExpression),
                            position,
                            region);
                    }

                    return;
                }
            }
        }

        private void RecordDesignationWrites(
            VariableDesignationSyntax designation,
            ExpressionSyntax? valueExpression,
            int position,
            CodeFlowRegion region)
        {
            switch (designation)
            {
                case SingleVariableDesignationSyntax single:
                {
                    var local = _semanticModel.GetDeclaredSymbol(
                        single, _cancellationToken) as ILocalSymbol;
                    if (local is not null)
                    {
                        RecordWrite(
                            local,
                            GetValueOperation(valueExpression),
                            position,
                            region);
                    }

                    return;
                }

                case ParenthesizedVariableDesignationSyntax parenthesized:
                {
                    var valueTuple = valueExpression as TupleExpressionSyntax;
                    if (valueTuple?.Arguments.Count != parenthesized.Variables.Count)
                    {
                        valueTuple = null;
                    }

                    for (int i = 0; i < parenthesized.Variables.Count; i++)
                    {
                        RecordDesignationWrites(
                            parenthesized.Variables[i],
                            valueTuple?.Arguments[i].Expression,
                            position,
                            region);
                    }

                    return;
                }
            }
        }

        private IOperation? GetValueOperation(ExpressionSyntax? expression)
        {
            return expression is null
                ? null
                : _semanticModel.GetOperation(expression, _cancellationToken);
        }

        private void VisitIncrement(ExpressionSyntax operand, int position, CodeFlowRegion region)
        {
            switch (_semanticModel.GetSymbolInfo(operand, _cancellationToken).Symbol)
            {
                case ILocalSymbol local:
                    RecordLocalWrite(local, null, position, region);
                    break;

                case IParameterSymbol parameter:
                    RecordParameterWrite(parameter, null, position, region);
                    break;
            }
        }

        private void VisitInvocation(InvocationExpressionSyntax invocation, CodeFlowRegion region)
        {
            var immediateLambda = GetImmediatelyInvokedAnonymousFunction(invocation);
            if (immediateLambda is not null)
            {
                var lambdaScope = VisitNestedFunction(
                    immediateLambda, region, immediatelyInvoked: true);
                RegisterCall(
                    CallTargetKind.Scope,
                    invocation,
                    region,
                    lambdaScope,
                    null,
                    GetAnonymousFunctionSymbol(immediateLambda),
                    useOrdinalParameterBinding: true);
                VisitArguments(invocation, region, recordByRefWrites: false);
                return;
            }

            VisitExpression(invocation.Expression, region);

            var method = ResolveInvokedMethod(invocation);
            bool callIsAnalyzed = false;
            switch (method?.MethodKind)
            {
                case MethodKind.DelegateInvoke:
                {
                    var delegateScope = TryResolveTrackedDelegate(invocation);
                    if (delegateScope is not null)
                    {
                        var lambda = delegateScope.Declaration as AnonymousFunctionExpressionSyntax;
                        RegisterCall(
                            CallTargetKind.Scope,
                            invocation,
                            region,
                            delegateScope,
                            null,
                            GetAnonymousFunctionSymbol(lambda),
                            useOrdinalParameterBinding: true);
                        callIsAnalyzed = true;
                    }
                    else
                    {
                        RegisterUnknownCall(invocation, region);
                    }

                    break;
                }

                case MethodKind.LocalFunction:
                {
                    var declaration = GetLocalFunctionDeclaration(method);
                    if (declaration is not null && _localFunctions.ContainsKey(method))
                    {
                        RegisterCall(
                            CallTargetKind.LocalFunctionDeclaration,
                            invocation,
                            region,
                            null,
                            declaration,
                            method,
                            useOrdinalParameterBinding: false);
                        callIsAnalyzed = true;
                    }
                    else
                    {
                        RegisterUnknownCall(invocation, region);
                    }

                    break;
                }

                default:
                {
                    if (method is not null
                        && HasRefOrOutArguments(invocation)
                        && CanAnalyzeExternalMethod(method))
                    {
                        RegisterCall(
                            CallTargetKind.ExternalMethod,
                            invocation,
                            region,
                            null,
                            null,
                            method,
                            useOrdinalParameterBinding: false);
                        callIsAnalyzed = true;
                    }
                    else
                    {
                        RegisterUnknownCall(invocation, region);
                    }

                    break;
                }
            }

            VisitArguments(invocation, region, recordByRefWrites: !callIsAnalyzed);
        }

        private void VisitArguments(
            InvocationExpressionSyntax invocation,
            CodeFlowRegion region,
            bool recordByRefWrites)
        {
            foreach (var argument in invocation.ArgumentList.Arguments)
            {
                VisitArgument(argument, region, recordByRefWrites);
            }
        }

        private void RegisterCall(
            CallTargetKind kind,
            InvocationExpressionSyntax invocation,
            CodeFlowRegion region,
            FunctionScope? scope,
            LocalFunctionStatementSyntax? localFunction,
            IMethodSymbol? method,
            bool useOrdinalParameterBinding)
        {
            var bindings = GetArgumentBindings(
                invocation, method, useOrdinalParameterBinding);
            var call = new CallEvent(
                kind,
                scope,
                localFunction,
                method,
                bindings,
                region,
                invocation.Span.End,
                NextSequence());

            _callSites.Add(call);
            _currentScope.Events.Add(call);
        }

        /// <summary>
        /// Records a call whose target cannot be analyzed. A <c>ref</c> or
        /// <c>out</c> argument to such a call may write the local, so the write
        /// is recorded conservatively with an unknown value.
        /// </summary>
        private void RegisterUnknownCall(InvocationExpressionSyntax invocation, CodeFlowRegion region)
        {
            var bindings = GetArgumentBindings(invocation, null, useOrdinalParameterBinding: false);
            if (bindings.Count is 0)
            {
                return;
            }

            int position = invocation.Span.End;
            foreach (var binding in bindings)
            {
                _currentScope.Events.Add(new WriteEvent(
                    binding.Target, null, binding.IsOut, position, NextSequence()));

                if (binding.Target is ILocalSymbol local)
                {
                    _writes.Add(new CodeFlowWrite(local, null, position, region));
                }
            }
        }

        private List<ArgumentBinding> GetArgumentBindings(
            InvocationExpressionSyntax invocation,
            IMethodSymbol? method,
            bool useOrdinalParameterBinding)
        {
            var bindings = new List<ArgumentBinding>();
            var operation = _semanticModel.GetOperation(invocation, _cancellationToken);
            var parametersByArgument = new Dictionary<ArgumentSyntax, IParameterSymbol>();

            if (!useOrdinalParameterBinding && operation is IInvocationOperation invocationOperation)
            {
                foreach (var argumentOperation in invocationOperation.Arguments)
                {
                    if (argumentOperation.Syntax is ArgumentSyntax argumentSyntax
                        && argumentOperation.Parameter is not null)
                    {
                        parametersByArgument[argumentSyntax] = argumentOperation.Parameter;
                    }
                }
            }

            var arguments = invocation.ArgumentList.Arguments;
            for (int i = 0; i < arguments.Count; i++)
            {
                var argument = arguments[i];
                bool isOut = argument.RefOrOutKeyword.IsKind(SyntaxKind.OutKeyword);
                if (!isOut && !argument.RefOrOutKeyword.IsKind(SyntaxKind.RefKeyword))
                {
                    continue;
                }

                var target = GetArgumentTarget(argument);
                if (target is not (ILocalSymbol or IParameterSymbol))
                {
                    continue;
                }

                IParameterSymbol? parameter = null;
                if (!parametersByArgument.TryGetValue(argument, out parameter)
                    && method is not null
                    && i < method.Parameters.Length)
                {
                    parameter = method.Parameters[i];
                }

                bindings.Add(new ArgumentBinding(parameter, target, isOut));
            }

            return bindings;
        }

        private ISymbol? GetArgumentTarget(ArgumentSyntax argument)
        {
            var symbol = _semanticModel.GetSymbolInfo(
                argument.Expression, _cancellationToken).Symbol;
            if (symbol is not null)
            {
                return symbol;
            }

            if (argument.Expression is DeclarationExpressionSyntax
                {
                    Designation: SingleVariableDesignationSyntax designation,
                })
            {
                return _semanticModel.GetDeclaredSymbol(designation, _cancellationToken);
            }

            return null;
        }

        private IMethodSymbol? ResolveInvokedMethod(InvocationExpressionSyntax invocation)
        {
            var info = _semanticModel.GetSymbolInfo(invocation, _cancellationToken);
            if (info.Symbol is IMethodSymbol method)
            {
                return method;
            }

            if (info.CandidateSymbols.Length is 1)
            {
                return info.CandidateSymbols[0] as IMethodSymbol;
            }

            return null;
        }

        private IMethodSymbol? GetAnonymousFunctionSymbol(AnonymousFunctionExpressionSyntax? anonymousFunction)
        {
            if (anonymousFunction is null)
            {
                return null;
            }

            return _semanticModel.GetSymbolInfo(
                anonymousFunction, _cancellationToken).Symbol as IMethodSymbol;
        }

        private FunctionScope? TryResolveTrackedDelegate(InvocationExpressionSyntax invocation)
        {
            var local = GetDelegateLocal(invocation.Expression);
            if (local is null
                || !_delegates.TryGetValue(local, out var tracking)
                || tracking.Lambda is null
                || tracking.EscapePosition is not null)
            {
                return null;
            }

            return _scopesByAnonymousFunction.TryGetValue(tracking.Lambda, out var scope)
                ? scope
                : null;
        }

        private ILocalSymbol? GetDelegateLocal(ExpressionSyntax expression)
        {
            expression = UnwrapParentheses(expression);

            if (expression is IdentifierNameSyntax identifier)
            {
                return _semanticModel.GetSymbolInfo(
                    identifier, _cancellationToken).Symbol as ILocalSymbol;
            }

            if (expression is MemberAccessExpressionSyntax
                {
                    Name.Identifier.ValueText: "Invoke",
                } access)
            {
                return _semanticModel.GetSymbolInfo(
                    access.Expression, _cancellationToken).Symbol as ILocalSymbol;
            }

            return null;
        }

        private LocalFunctionStatementSyntax? GetLocalFunctionDeclaration(IMethodSymbol method)
        {
            foreach (var reference in method.DeclaringSyntaxReferences)
            {
                if (reference.GetSyntax(_cancellationToken) is LocalFunctionStatementSyntax declaration)
                {
                    return declaration;
                }
            }

            return null;
        }

        private bool CanAnalyzeExternalMethod(IMethodSymbol method)
        {
            if (method.MethodKind is not MethodKind.Ordinary
                || !method.IsStatic
                || method.DeclaredAccessibility is not Accessibility.Private)
            {
                return false;
            }

            var reference = method.DeclaringSyntaxReferences.FirstOrDefault();
            return reference is not null
                && reference.GetSyntax(_cancellationToken) is MethodDeclarationSyntax
                && _session.Compilation.ContainsSyntaxTree(reference.SyntaxTree);
        }

        private static bool HasRefOrOutArguments(InvocationExpressionSyntax invocation)
        {
            foreach (var argument in invocation.ArgumentList.Arguments)
            {
                if (argument.RefOrOutKeyword.IsKind(SyntaxKind.RefKeyword)
                    || argument.RefOrOutKeyword.IsKind(SyntaxKind.OutKeyword))
                {
                    return true;
                }
            }

            return false;
        }

        private static AnonymousFunctionExpressionSyntax? GetImmediatelyInvokedAnonymousFunction(
            InvocationExpressionSyntax invocation)
        {
            SyntaxNode node = invocation.Expression;
            while (true)
            {
                switch (node)
                {
                    case ParenthesizedExpressionSyntax parenthesized:
                        node = parenthesized.Expression;
                        continue;

                    case CastExpressionSyntax cast:
                        node = cast.Expression;
                        continue;

                    case AnonymousFunctionExpressionSyntax anonymousFunction:
                        return anonymousFunction;

                    default:
                        return null;
                }
            }
        }

        private FunctionScope VisitNestedFunction(
            SyntaxNode function,
            CodeFlowRegion parent,
            bool immediatelyInvoked = false)
        {
            var region = new CodeFlowRegion(
                CodeFlowRegionKind.NestedFunction, parent, function.Span);
            var scope = new FunctionScope(function, region, _currentScope);
            if (!immediatelyInvoked)
            {
                scope.DeferredPosition = GetDeferredPosition(function);
            }

            _scopes.Add(scope);

            switch (function)
            {
                case LocalFunctionStatementSyntax localFunction:
                    _scopesByDeclaration[localFunction] = scope;
                    break;

                case AnonymousFunctionExpressionSyntax anonymousFunction:
                    _scopesByAnonymousFunction[anonymousFunction] = scope;
                    break;
            }

            var previous = _currentScope;
            _currentScope = scope;
            try
            {
                var body = GetBody(function);
                switch (body)
                {
                    case BlockSyntax block:
                        VisitStatements(block, region);
                        break;

                    case ExpressionSyntax expression:
                        VisitExpression(expression, region);
                        break;
                }
            }
            finally
            {
                _currentScope = previous;
            }

            return scope;
        }

        private int? GetDeferredPosition(SyntaxNode function)
        {
            if (_modeledFunctions.Contains(function))
            {
                return null;
            }

            return _deferredPositions.TryGetValue(function, out int position)
                ? position
                : function.SpanStart;
        }

        private void RecordLocalWrite(
            ILocalSymbol local,
            IOperation? value,
            int position,
            CodeFlowRegion region)
        {
            RecordWrite(local, value, position, region);
        }

        /// <summary>
        /// Records a write, redirecting through a <c>ref</c> local alias when the
        /// written local aliases another local. An ambiguous alias records an
        /// unknown write against every possible target.
        /// </summary>
        private void RecordWrite(
            ILocalSymbol local,
            IOperation? value,
            int position,
            CodeFlowRegion region)
        {
            if (!_refAliases.IsAlias(local))
            {
                RecordWriteCore(local, value, position, region);
                return;
            }

            var roots = _refAliases.GetRoots(local, out var isAmbiguous);
            if (roots.Count is 0)
            {
                RecordWriteCore(local, null, position, region);
                return;
            }

            if (!isAmbiguous && roots.Count is 1)
            {
                RecordWriteCore(roots[0], value, position, region);
                return;
            }

            foreach (var root in roots)
            {
                RecordWriteCore(root, null, position, region);
            }
        }

        private void RecordWriteCore(
            ILocalSymbol local,
            IOperation? value,
            int position,
            CodeFlowRegion region)
        {
            _writes.Add(new CodeFlowWrite(local, value, position, region));

            _currentScope.Events.Add(new WriteEvent(
                local,
                value,
                ReferenceEquals(region, _currentScope.Region),
                position,
                NextSequence()));
        }

        private void RecordParameterWrite(
            IParameterSymbol parameter,
            IOperation? value,
            int position,
            CodeFlowRegion region)
        {
            _currentScope.Events.Add(new WriteEvent(
                parameter,
                value,
                ReferenceEquals(region, _currentScope.Region),
                position,
                NextSequence()));
        }

        private void VisitArgument(
            ArgumentSyntax argument,
            CodeFlowRegion region,
            bool recordByRefWrites = true)
        {
            if (recordByRefWrites
                && (argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword)
                    || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword)))
            {
                RecordByRefArgumentWrite(argument.Expression, region);
            }

            VisitExpression(argument.Expression, region);
        }

        private void RecordByRefArgumentWrite(ExpressionSyntax expression, CodeFlowRegion region)
        {
            switch (expression)
            {
                case DeclarationExpressionSyntax declaration:
                    RecordDesignationWrites(
                        declaration.Designation,
                        null,
                        expression.SpanStart,
                        region);
                    return;

                case TupleExpressionSyntax tuple:
                    foreach (var element in tuple.Arguments)
                    {
                        RecordByRefArgumentWrite(element.Expression, region);
                    }

                    return;

                default:
                {
                    var local = _semanticModel.GetSymbolInfo(
                        expression, _cancellationToken).Symbol as ILocalSymbol;
                    if (local is not null)
                    {
                        // A callee may assign the argument at any point before
                        // it returns, so the resulting value is not statically
                        // known even when the method body is visible.
                        RecordWrite(local, null, expression.SpanStart, region);
                    }

                    return;
                }
            }
        }

        private void VisitChildExpressions(SyntaxNode node, CodeFlowRegion region)
        {
            foreach (var child in node.ChildNodes())
            {
                if (child is AnonymousFunctionExpressionSyntax
                    or LocalFunctionStatementSyntax)
                {
                    continue;
                }

                if (child is ArgumentSyntax argument)
                {
                    VisitArgument(argument, region);
                }
                else if (child is ExpressionSyntax expression)
                {
                    VisitExpression(expression, region);
                }
                else if (child is StatementSyntax statement)
                {
                    VisitStatement(statement, region);
                }
                else
                {
                    VisitChildExpressions(child, region);
                }
            }
        }

        private void FinalizeScopes()
        {
            _recursiveScopes = ComputeRecursiveScopes();

            // A nested function that is not fully covered by modeled call sites
            // may run at an unknown time (an escaped delegate, an untracked
            // delegate, or a never-invoked local function). Its captured writes
            // are represented by one unknown write at the escape/declaration
            // point so accesses after it stay conservative. Deferred functions
            // are materialized deepest-first so a deferred function nested in
            // another deferred function also propagates to the outer scope.
            foreach (var scope in GetDeferredScopesDeepestFirst())
            {
                int position = scope.DeferredPosition!.Value;
                var region = scope.Region.Parent ?? _rootRegion;
                var parent = scope.Parent;
                if (parent is null)
                {
                    continue;
                }

                var targets = new HashSet<ISymbol>(CodeFlowSymbolComparer<ISymbol>.Instance);
                CollectReachableTargets(scope, new HashSet<FunctionScope>(), targets);

                foreach (var target in targets)
                {
                    if (target is ILocalSymbol local)
                    {
                        if (IsDeclaredWithin(scope.Declaration, local))
                        {
                            continue;
                        }

                        _writes.Add(new CodeFlowWrite(local, null, position, region)
                        {
                            DeferredFunctionRegion = scope.Region,
                        });
                        parent.Events.Add(new WriteEvent(local, null, false, position, NextSequence()));
                    }
                    else if (target is IParameterSymbol parameter
                        && !IsDeclaredWithin(scope.Declaration, parameter))
                    {
                        parent.Events.Add(new WriteEvent(parameter, null, false, position, NextSequence()));
                    }
                }
            }

            foreach (var call in _callSites)
            {
                SynthesizeCallWrites(call);
            }
        }

        private List<FunctionScope> GetDeferredScopesDeepestFirst()
        {
            var deferred = new List<FunctionScope>();
            foreach (var scope in _scopes)
            {
                if (!scope.IsRoot && scope.DeferredPosition is not null)
                {
                    deferred.Add(scope);
                }
            }

            deferred.Sort(static (left, right) => Depth(right).CompareTo(Depth(left)));
            return deferred;

            static int Depth(FunctionScope scope)
            {
                int depth = 0;
                for (var current = scope.Parent; current is not null; current = current.Parent)
                {
                    depth++;
                }

                return depth;
            }
        }

        /// <summary>
        /// Adds the callee's captured writes and ref/out parameter writes to the
        /// caller at the call's source position. This is how a modeled call
        /// dominates later accesses in the caller.
        /// </summary>
        private void SynthesizeCallWrites(CallEvent call)
        {
            var effects = ResolveEffects(call);
            if (effects is null)
            {
                foreach (var binding in call.Bindings)
                {
                    if (binding.Target is ILocalSymbol local)
                    {
                        _writes.Add(new CodeFlowWrite(local, null, call.Position, call.Region));
                    }
                }

                return;
            }

            foreach (var pair in effects.CapturedWrites)
            {
                if (pair.Key is ILocalSymbol local)
                {
                    _writes.Add(new CodeFlowWrite(local, pair.Value, call.Position, call.Region));
                }
            }

            foreach (var binding in call.Bindings)
            {
                if (binding.Target is not ILocalSymbol local)
                {
                    continue;
                }

                if (binding.Parameter is not null
                    && effects.ParameterWrites.TryGetValue(binding.Parameter, out var value))
                {
                    _writes.Add(new CodeFlowWrite(local, value, call.Position, call.Region));
                }
                else if (binding.IsOut)
                {
                    // An out argument is assigned by a normally returning call
                    // even when the analyzed body does not show the write.
                    _writes.Add(new CodeFlowWrite(local, null, call.Position, call.Region));
                }

                // A ref argument to a callee that provably never writes the
                // parameter leaves the previous exact value intact.
            }
        }

        private FunctionEffects? ResolveEffects(CallEvent call)
        {
            return call.Kind switch
            {
                CallTargetKind.Scope => GetEffects(call.Scope!),
                CallTargetKind.LocalFunctionDeclaration => ResolveScope(call) is { } scope
                    ? GetEffects(scope)
                    : null,
                CallTargetKind.ExternalMethod => GetExternalMethodEffects(call.Method!),
                _ => null,
            };
        }

        private FunctionScope? ResolveScope(CallEvent call)
        {
            if (call.Kind is CallTargetKind.Scope)
            {
                return call.Scope;
            }

            if (call.Kind is not CallTargetKind.LocalFunctionDeclaration
                || call.LocalFunction is null)
            {
                return null;
            }

            if (_scopesByDeclaration.TryGetValue(call.LocalFunction, out var scope))
            {
                return scope;
            }

            foreach (var candidate in _scopes)
            {
                if (candidate.Declaration is LocalFunctionStatementSyntax localFunction
                    && localFunction.SyntaxTree == call.LocalFunction.SyntaxTree
                    && localFunction.Span == call.LocalFunction.Span)
                {
                    return candidate;
                }
            }

            return null;
        }

        private FunctionEffects GetEffects(FunctionScope scope)
        {
            if (scope.Effects is not null)
            {
                return scope.Effects;
            }

            FunctionEffects effects;
            if (_recursiveScopes.Contains(scope))
            {
                effects = CreateRecursiveEffects(scope);
            }
            else
            {
                var accumulator = new EffectAccumulator();
                foreach (var flowEvent in scope.Events
                    .OrderBy(static flowEvent => flowEvent.Position)
                    .ThenBy(static flowEvent => flowEvent.Sequence))
                {
                    switch (flowEvent)
                    {
                        case WriteEvent write:
                            accumulator.ApplyWrite(write.Target, write.Value, write.Guaranteed);
                            break;

                        case CallEvent call:
                            ApplyCall(accumulator, call);
                            break;
                    }
                }

                effects = accumulator.ToFunctionEffects(scope);
            }

            scope.Effects = effects;
            return effects;
        }

        private void ApplyCall(EffectAccumulator accumulator, CallEvent call)
        {
            var effects = ResolveEffects(call);
            if (effects is null)
            {
                ApplyUnknownBindings(accumulator, call.Bindings);
                return;
            }

            foreach (var pair in effects.CapturedWrites)
            {
                accumulator.ApplyWrite(pair.Key, pair.Value, guaranteed: true);
            }

            foreach (var binding in call.Bindings)
            {
                if (binding.Parameter is not null
                    && effects.ParameterWrites.TryGetValue(binding.Parameter, out var value))
                {
                    accumulator.ApplyWrite(binding.Target, value, guaranteed: true);
                }
                else if (binding.IsOut)
                {
                    accumulator.ApplyWrite(binding.Target, null, guaranteed: true);
                }
            }
        }

        private static void ApplyUnknownBindings(
            EffectAccumulator accumulator,
            IReadOnlyList<ArgumentBinding> bindings)
        {
            foreach (var binding in bindings)
            {
                accumulator.ApplyWrite(
                    binding.Target, null, guaranteed: binding.IsOut);
            }
        }

        private FunctionEffects CreateRecursiveEffects(FunctionScope scope)
        {
            var targets = new HashSet<ISymbol>(CodeFlowSymbolComparer<ISymbol>.Instance);
            CollectReachableTargets(scope, new HashSet<FunctionScope>(), targets);

            var effects = new FunctionEffects();
            foreach (var target in targets)
            {
                AddEffect(scope, effects, target, null);
            }

            return effects;
        }

        private void CollectReachableTargets(
            FunctionScope scope,
            HashSet<FunctionScope> visited,
            HashSet<ISymbol> targets)
        {
            if (!visited.Add(scope))
            {
                return;
            }

            foreach (var flowEvent in scope.Events)
            {
                switch (flowEvent)
                {
                    case WriteEvent write:
                        targets.Add(write.Target);
                        break;

                    case CallEvent call:
                        foreach (var binding in call.Bindings)
                        {
                            targets.Add(binding.Target);
                        }

                        if (ResolveScope(call) is { } callee)
                        {
                            CollectReachableTargets(callee, visited, targets);
                        }

                        break;
                }
            }
        }

        private HashSet<FunctionScope> ComputeRecursiveScopes()
        {
            var recursive = new HashSet<FunctionScope>();
            foreach (var scope in _scopes)
            {
                if (CanReach(scope, scope, new HashSet<FunctionScope>()))
                {
                    recursive.Add(scope);
                }
            }

            return recursive;
        }

        private bool CanReach(
            FunctionScope current,
            FunctionScope target,
            HashSet<FunctionScope> visited)
        {
            foreach (var callee in GetCallees(current))
            {
                if (ReferenceEquals(callee, target))
                {
                    return true;
                }

                if (visited.Add(callee) && CanReach(callee, target, visited))
                {
                    return true;
                }
            }

            return false;
        }

        private IEnumerable<FunctionScope> GetCallees(FunctionScope scope)
        {
            foreach (var flowEvent in scope.Events)
            {
                if (flowEvent is CallEvent call && ResolveScope(call) is { } callee)
                {
                    yield return callee;
                }
            }
        }

        private FunctionEffects? GetExternalMethodEffects(IMethodSymbol method)
        {
            if (_session.ExternalMethodEffects.TryGetValue(method, out var cached))
            {
                return cached;
            }

            if (!_session.MethodsInProgress.Add(method))
            {
                // Recursive analysis: the caller treats the ref/out arguments
                // as possibly written.
                return null;
            }

            FunctionEffects? effects;
            try
            {
                effects = AnalyzeExternalMethod(method);
            }
            finally
            {
                _session.MethodsInProgress.Remove(method);
            }

            _session.ExternalMethodEffects[method] = effects;
            return effects;
        }

        private FunctionEffects? AnalyzeExternalMethod(IMethodSymbol method)
        {
            if (!CanAnalyzeExternalMethod(method))
            {
                return null;
            }

            var reference = method.DeclaringSyntaxReferences.First();
            var declaration = (MethodDeclarationSyntax)reference.GetSyntax(_cancellationToken);
            var model = _session.Compilation.GetSemanticModel(reference.SyntaxTree);

            var builder = new Builder(model, _session, _cancellationToken);
            builder.Build(declaration);
            return builder.GetRootEffects();
        }

        private int NextSequence() => _sequence++;

        private void PrepareNestedFunctionTracking(SyntaxNode declaration)
        {
            var delegateAssignments = new Dictionary<ILocalSymbol, DelegateAssignmentInfo>(
                CodeFlowSymbolComparer<ILocalSymbol>.Instance);
            var localFunctionDeclarations = new List<LocalFunctionStatementSyntax>();

            foreach (var node in declaration.DescendantNodesAndSelf())
            {
                switch (node)
                {
                    case VariableDeclaratorSyntax { Initializer: { } initializer } variable:
                    {
                        if (_semanticModel.GetDeclaredSymbol(variable, _cancellationToken)
                            is not ILocalSymbol local)
                        {
                            break;
                        }

                        var lambda = TryGetAnonymousFunction(initializer.Value);
                        if (lambda is not null)
                        {
                            AddDelegateAssignment(delegateAssignments, local, lambda);
                        }
                        else if (!IsNullOrDefault(initializer.Value))
                        {
                            MarkUnknownDelegateAssignment(delegateAssignments, local);
                        }

                        break;
                    }

                    case AssignmentExpressionSyntax assignment
                        when assignment.IsKind(SyntaxKind.SimpleAssignmentExpression):
                    {
                        if (_semanticModel.GetSymbolInfo(assignment.Left, _cancellationToken).Symbol
                            is not ILocalSymbol local)
                        {
                            break;
                        }

                        var lambda = TryGetAnonymousFunction(assignment.Right);
                        if (lambda is not null)
                        {
                            AddDelegateAssignment(delegateAssignments, local, lambda);
                        }
                        else if (!IsNullOrDefault(assignment.Right))
                        {
                            MarkUnknownDelegateAssignment(delegateAssignments, local);
                        }

                        break;
                    }

                    case LocalFunctionStatementSyntax localFunction:
                        localFunctionDeclarations.Add(localFunction);
                        break;
                }
            }

            foreach (var pair in delegateAssignments)
            {
                if (pair.Value.Lambdas.Count is 0)
                {
                    continue;
                }

                var tracking = new DelegateTracking(pair.Key);
                if (pair.Value.Lambdas.Count is 1 && !pair.Value.HasUnknownAssignment)
                {
                    tracking.Lambda = pair.Value.Lambdas[0];
                }

                _delegates.Add(pair.Key, tracking);
            }

            foreach (var localFunction in localFunctionDeclarations)
            {
                var symbol = _semanticModel.GetDeclaredSymbol(
                    localFunction, _cancellationToken) as IMethodSymbol;
                if (symbol is not null)
                {
                    _localFunctions[symbol] = new LocalFunctionTracking(symbol, localFunction);
                }
            }

            ScanNestedFunctionReferences(declaration);
            ClassifyNestedFunctions();
        }

        private void ScanNestedFunctionReferences(SyntaxNode declaration)
        {
            var candidateNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var local in _delegates.Keys)
            {
                candidateNames.Add(local.Name);
            }

            foreach (var localFunction in _localFunctions.Values)
            {
                candidateNames.Add(localFunction.Symbol.Name);
            }

            if (candidateNames.Count is 0)
            {
                return;
            }

            foreach (var name in declaration.DescendantNodes().OfType<SimpleNameSyntax>())
            {
                if (!candidateNames.Contains(name.Identifier.ValueText))
                {
                    continue;
                }

                var symbol = _semanticModel.GetSymbolInfo(name, _cancellationToken).Symbol;
                if (symbol is ILocalSymbol local
                    && _delegates.TryGetValue(local, out var delegateTracking))
                {
                    if (IsDirectInvocationTarget(name))
                    {
                        delegateTracking.InvocationCount++;
                    }
                    else if (!IsSimpleAssignmentTarget(name))
                    {
                        delegateTracking.EscapePosition ??= name.SpanStart;
                    }
                }
                else if (symbol is IMethodSymbol method
                    && _localFunctions.TryGetValue(method, out var functionTracking))
                {
                    if (IsDirectInvocationTarget(name))
                    {
                        functionTracking.InvocationCount++;
                    }
                    else
                    {
                        functionTracking.EscapePosition ??= name.SpanStart;
                    }
                }
            }
        }

        private void ClassifyNestedFunctions()
        {
            foreach (var tracking in _delegates.Values)
            {
                if (tracking.Lambda is null)
                {
                    continue;
                }

                if (tracking.EscapePosition is null && tracking.InvocationCount > 0)
                {
                    _modeledFunctions.Add(tracking.Lambda);
                }
                else
                {
                    _deferredPositions[tracking.Lambda] = tracking.EscapePosition
                        ?? tracking.Lambda.SpanStart;
                }
            }

            foreach (var tracking in _localFunctions.Values)
            {
                if (tracking.EscapePosition is null && tracking.InvocationCount > 0)
                {
                    _modeledFunctions.Add(tracking.Declaration);
                }
                else
                {
                    _deferredPositions[tracking.Declaration] = tracking.EscapePosition
                        ?? tracking.Declaration.SpanStart;
                }
            }
        }

        private static void AddDelegateAssignment(
            Dictionary<ILocalSymbol, DelegateAssignmentInfo> assignments,
            ILocalSymbol local,
            AnonymousFunctionExpressionSyntax lambda)
        {
            if (!assignments.TryGetValue(local, out var info))
            {
                info = new DelegateAssignmentInfo();
                assignments.Add(local, info);
            }

            info.Lambdas.Add(lambda);
        }

        private static void MarkUnknownDelegateAssignment(
            Dictionary<ILocalSymbol, DelegateAssignmentInfo> assignments,
            ILocalSymbol local)
        {
            if (!assignments.TryGetValue(local, out var info))
            {
                info = new DelegateAssignmentInfo();
                assignments.Add(local, info);
            }

            info.HasUnknownAssignment = true;
        }

        private static bool IsDirectInvocationTarget(SimpleNameSyntax name)
        {
            if (name.Parent is InvocationExpressionSyntax invocation
                && invocation.Expression == name)
            {
                return true;
            }

            return name.Parent is MemberAccessExpressionSyntax
                {
                    Name.Identifier.ValueText: "Invoke",
                } access
                && access.Expression == name
                && access.Parent is InvocationExpressionSyntax memberInvocation
                && memberInvocation.Expression == access;
        }

        private static bool IsSimpleAssignmentTarget(SimpleNameSyntax name)
        {
            return name.Parent is AssignmentExpressionSyntax assignment
                && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
                && assignment.Left == name;
        }

        private static AnonymousFunctionExpressionSyntax? TryGetAnonymousFunction(
            ExpressionSyntax expression)
        {
            while (true)
            {
                switch (expression)
                {
                    case ParenthesizedExpressionSyntax parenthesized:
                        expression = parenthesized.Expression;
                        continue;

                    case CastExpressionSyntax cast:
                        expression = cast.Expression;
                        continue;

                    case AnonymousFunctionExpressionSyntax anonymousFunction:
                        return anonymousFunction;

                    default:
                        return null;
                }
            }
        }

        private static bool IsNullOrDefault(ExpressionSyntax expression)
        {
            expression = UnwrapParentheses(expression);
            return expression switch
            {
                LiteralExpressionSyntax literal
                    when literal.IsKind(SyntaxKind.NullLiteralExpression)
                        || literal.IsKind(SyntaxKind.DefaultLiteralExpression) => true,
                DefaultExpressionSyntax => true,
                PostfixUnaryExpressionSyntax suppression
                    when suppression.IsKind(SyntaxKind.SuppressNullableWarningExpression)
                        => IsNullOrDefault(suppression.Operand),
                _ => false,
            };
        }
    }

    private static ExpressionSyntax UnwrapParentheses(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression;
    }
}

/// <summary>
/// Compares symbols with Roslyn's <see cref="SymbolEqualityComparer"/> for use in
/// generic collections.
/// </summary>
internal sealed class CodeFlowSymbolComparer<T> : IEqualityComparer<T>
    where T : ISymbol
{
    public static readonly CodeFlowSymbolComparer<T> Instance = new();

    private CodeFlowSymbolComparer()
    {
    }

    public bool Equals(T? x, T? y)
    {
        return SymbolEqualityComparer.Default.Equals(x, y);
    }

    public int GetHashCode(T obj)
    {
        return SymbolEqualityComparer.Default.GetHashCode(obj);
    }
}

