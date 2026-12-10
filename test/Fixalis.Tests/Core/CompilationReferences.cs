// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.VisualBasic;
using RoseLynn;
using System.Reflection;

// Required because TUnit automatically globally imports all enum values of
// HookType, which includes a value named Assembly
using Assembly = System.Reflection.Assembly;

namespace Fixalis.Tests.Core;

public static class CompilationReferences
{
    public static readonly IReadOnlyList<MetadataReference> CurrentNetVersion =
    [
        MetadataReferenceFactory.CreateFromType<object>(),
    ];

    public static readonly IReadOnlyList<MetadataReference> Runnable;

    static CompilationReferences()
    {
        var runnableAssemblies = new AssemblyCollection();

        runnableAssemblies.AddReferences(CurrentNetVersion);
        runnableAssemblies.AddReference(MetadataReferenceFactory.CreateFromType(typeof(Console)));
        runnableAssemblies.AddTransitivelyFromType<GeneratorAttribute>();
        runnableAssemblies.AddTransitivelyFromType<CSharpSyntaxTree>();
        runnableAssemblies.AddTransitivelyFromType<VisualBasicSyntaxTree>();
        var references = runnableAssemblies.CreateReferences();
        Runnable = references.ToArray();
    }

    private sealed class AssemblyCollection
    {
        private readonly HashSet<AssemblyName> _names = new();
        private readonly HashSet<Assembly> _assemblies = new();
        private readonly HashSet<MetadataReference> _references = new();

        public IEnumerable<MetadataReference> CreateReferences()
        {
            return
            [
                .. _assemblies.Select(MetadataReferenceFactory.CreateFromAssembly),
                .. _names.Select(CreateFromName),
                .. _references,
            ];
        }

        private static MetadataReference CreateFromName(AssemblyName name)
        {
            return MetadataReferenceFactory.CreateFromAssembly(Assembly.Load(name));
        }

        public void AddReferences(IEnumerable<MetadataReference> references)
        {
            _references.AddRange(references);
        }

        public void AddReference(MetadataReference reference)
        {
            _references.Add(reference);
        }

        public void AddTransitively(Assembly assembly)
        {
            bool added = _assemblies.Add(assembly);
            if (!added)
                return;

            var references = assembly.GetReferencedAssemblies();

            foreach (var reference in references)
            {
                var referencedAssembly = Assembly.Load(reference);
                if (!_assemblies.Contains(referencedAssembly))
                {
                    AddTransitively(referencedAssembly);
                }
            }
        }

        public void AddTransitivelyFromType<T>()
        {
            AddTransitivelyFromType(typeof(T));
        }

        public void AddTransitivelyFromType(Type type)
        {
            AddTransitively(type.Assembly);
        }
    }
}

