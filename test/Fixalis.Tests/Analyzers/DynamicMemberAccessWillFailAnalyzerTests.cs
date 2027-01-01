// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class DynamicMemberAccessWillFailAnalyzerTests
    : BaseDiagnosticTests<DynamicMemberAccessWillFailAnalyzer>
{
    private const string SampleType = """
        public class Sample
        {
            public int Value { get; set; }

            public string Name => "sample";

            public int Add(int left, int right) => left + right;
        }
        """;

    [Test]
    public async Task ExistingMethod_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            using System;

            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value.Add(1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task MissingMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            using System;

            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    {|FXL0029:value.Missing|}();
                }
            }
            """);
    }

    [Test]
    public async Task WrongArity_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            using System;

            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    {|FXL0029:value.Add|}(1);
                }
            }
            """);
    }

    [Test]
    public async Task WrongArgumentType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            using System;

            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    {|FXL0029:value.Add|}("left", "right");
                }
            }
            """);
    }

    [Test]
    public async Task ExistingProperty_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            using System;

            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    _ = value.Value;
                }
            }
            """);
    }

    [Test]
    public async Task MissingProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            using System;

            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    _ = {|FXL0029:value.Missing|};
                }
            }
            """);
    }

    [Test]
    public async Task ReadOnlyPropertyAssignment_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            using System;

            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    {|FXL0029:value.Name|} = "changed";
                }
            }
            """);
    }

    [Test]
    public async Task WritablePropertyAssignment_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            using System;

            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value.Value = 3;
                }
            }
            """);
    }

    [Test]
    public async Task ExternallyImplementedDynamicObject_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Dynamic;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    dynamic value = new ExpandoObject();
                    value.Anything = 1;
                    _ = value.Anything;
                }
            }
            """);
    }

    [Test]
    public async Task UnknownReceiverOutsideTry_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    {|FXL0029:value.Missing|}();
                }
            }
            """);
    }

    [Test]
    public async Task UnknownReceiverInsideTry_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    try
                    {
                        value.Missing();
                    }
                    catch
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task UnknownReceiverInTryCatchBlock_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    try
                    {
                    }
                    catch
                    {
                        {|FXL0029:value.Missing|}();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task UnconditionalReassignedLocal_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Sample
            {
            }

            public class Other
            {
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value = new Other();
                    {|FXL0029:value.Missing|}();
                }
            }
            """);
    }

    [Test]
    public async Task ConditionallyReassignedLocal_ReportsConservativeDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Sample
            {
            }

            public class Other
            {
            }

            public class Program
            {
                public void Run(bool condition)
                {
                    dynamic value = new Sample();
                    if (condition)
                    {
                        value = new Other();
                    }

                    {|FXL0029:value.Missing|}();
                }
            }
            """);
    }

    [Test]
    public async Task ConditionallyReassignedLocalInsideTry_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Sample
            {
            }

            public class Other
            {
            }

            public class Program
            {
                public void Run(bool condition)
                {
                    dynamic value = new Sample();
                    try
                    {
                        if (condition)
                        {
                            value = new Other();
                        }

                        value.Missing();
                    }
                    catch
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task SealedStringMissingMember_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    dynamic value = "text";
                    {|FXL0029:value.Missing|}();
                }
            }
            """);
    }

    [Test]
    public async Task InheritedObjectMethod_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value.ToString();
                }
            }
            """);
    }

    [Test]
    public async Task MultipleMissingMembers_ReportsDiagnostics()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    {|FXL0029:value.Missing|}();
                    _ = {|FXL0029:value.OtherMissing|};
                }
            }
            """);
    }

    [Test]
    public async Task WriteOnlyPropertyRead_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    _ = {|FXL0029:value.WriteOnly|};
                }
            }
            """);
    }

    [Test]
    public async Task MethodAccessedAsProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    _ = {|FXL0029:value.Add|};
                }
            }
            """);
    }

    [Test]
    public async Task PublicField_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    _ = value.Field;
                }
            }
            """);
    }

    [Test]
    public async Task WritableFieldAssignment_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value.Field = 3;
                }
            }
            """);
    }

    [Test]
    public async Task PrivateSetterAssignment_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    {|FXL0029:value.PrivateSet|} = 3;
                }
            }
            """);
    }

    [Test]
    public async Task ConstFieldRead_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    _ = {|FXL0029:value.ConstField|};
                }
            }
            """);
    }

    [Test]
    public async Task StaticMethodOnInstance_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    {|FXL0029:value.StaticMethod|}();
                }
            }
            """);
    }

    [Test]
    public async Task ParamsMethod_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value.Sum(1, 2, 3);
                }
            }
            """);
    }

    [Test]
    public async Task OptionalParameter_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value.Optional();
                }
            }
            """);
    }

    [Test]
    public async Task ObjectParameter_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value.ObjectParameter(1);
                }
            }
            """);
    }

    [Test]
    public async Task NullStringArgument_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value.StringParameter(null);
                }
            }
            """);
    }

    [Test]
    public async Task NumericConversion_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value.Widen(1);
                }
            }
            """);
    }

    [Test]
    public async Task ReferenceSubtype_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{ExtendedSampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value.ComparableParameter("text");
                }
            }
            """);
    }

    [Test]
    public async Task DirectObjectCreation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    {|FXL0029:((dynamic)new Sample()).Missing|}();
                }
            }
            """);
    }

    [Test]
    public async Task DynamicLocalWithoutInitializer_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value;
                    value = new Sample();
                    {|FXL0029:value.Missing|}();
                }
            }
            """);
    }

    [Test]
    public async Task ReturnTypeMismatchInInitializer_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    string text = {|FXL0121:value.Add(1, 2)|};
                }
            }
            """);
    }

    [Test]
    public async Task ReturnTypeMismatchInAssignment_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    string text = "first";
                    text = {|FXL0121:value.Add(1, 2)|};
                }
            }
            """);
    }

    [Test]
    public async Task ReturnTypeMismatchInReturnStatement_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public string Run()
                {
                    dynamic value = new Sample();
                    return {|FXL0121:value.Add(1, 2)|};
                }
            }
            """);
    }

    [Test]
    public async Task ReturnTypeMismatchInObjectInitializer_ReportsDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Holder
            {
                public string Text { get; set; }
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    var holder = new Holder
                    {
                        Text = {|FXL0121:value.Add(1, 2)|},
                    };
                }
            }
            """);
    }

    [Test]
    public async Task CompatibleReturnTypeInInitializer_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    int sum = value.Add(1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task CompatibleReturnTypeInReturnStatement_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public int Run()
                {
                    dynamic value = new Sample();
                    return value.Add(1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task DiscardedReturnValue_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    _ = value.Add(1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task ObjectTarget_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    object result = value.Add(1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task DynamicTarget_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    dynamic result = value.Add(1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task DisagreeingOverloadReturnTypes_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Sample
            {
                public int Read(int value) => value;

                public string Read(long value) => value.ToString();
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    string text = value.Read(1);
                }
            }
            """);
    }

    [Test]
    public async Task AsyncMethodReturnValue_NoDiagnostic()
    {
        await TestCodeAsync(
            $$"""
            using System.Threading.Tasks;

            namespace Example;

            {{SampleType}}

            public class Program
            {
                public async Task<int> Run()
                {
                    dynamic value = new Sample();
                    await Task.Yield();
                    return value.Add(1, 2);
                }
            }
            """);
    }

    private const string ExtendedSampleType = """
        public class Sample
        {
            public int Value { get; set; }

            public int WriteOnly
            {
                set { }
            }

            public int PrivateSet { get; private set; }

            public int Field;

            public const int ConstField = 1;

            public int Add(int left, int right) => left + right;

            public static int StaticMethod() => 0;

            public int Sum(params int[] values) => values.Length;

            public int Optional(int value = 0) => value;

            public object ObjectParameter(object value) => value;

            public string StringParameter(string value) => value;

            public long Widen(long value) => value;

            public string ComparableParameter(System.IComparable value) => value.ToString()!;
        }
        """;

    [Test]
    public async Task SameApiSurfaceAfterReassignment_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Sample
            {
                public void Run()
                {
                }
            }

            public class Other
            {
                public void Run()
                {
                }
            }

            public class Program
            {
                public void Process()
                {
                    dynamic value = new Sample();
                    value = new Other();
                    value.Run();
                }
            }
            """);
    }

    [Test]
    public async Task InheritedAndInterfaceContractMembers_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class BaseSample
            {
                public void Run()
                {
                }
            }

            public class Sample : BaseSample
            {
            }

            public interface IOther
            {
                void Run();
            }

            public class Other : IOther
            {
                public void Run()
                {
                }
            }

            public class Program
            {
                public void Process()
                {
                    dynamic value = new Sample();
                    value.Run();
                    value = new Other();
                    value.Run();
                }
            }
            """);
    }

    [Test]
    public async Task InconsistentAccessibilityOnOtherType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Sample
            {
                public void Run()
                {
                }
            }

            public class Other
            {
                private void Run()
                {
                }
            }

            public class Program
            {
                public void Process()
                {
                    dynamic value = new Sample();
                    value = new Other();
                    {|FXL0029:value.Run|}();
                }
            }
            """);
    }

    [Test]
    public async Task StaticMemberOnOtherType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Sample
            {
                public void Run()
                {
                }
            }

            public class Other
            {
                public static void Run()
                {
                }
            }

            public class Program
            {
                public void Process()
                {
                    dynamic value = new Sample();
                    value = new Other();
                    {|FXL0029:value.Run|}();
                }
            }
            """);
    }

    [Test]
    public async Task MissingMember_ReportsFXL0029()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0029", DiagnosticSeverity.Warning).WithLocation(0));

        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    {|#0:value.Missing|}();
                }
            }
            """);
    }

    [Test]
    public async Task ReturnTypeMismatch_ReportsFXL0121()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0121", DiagnosticSeverity.Warning).WithLocation(0));

        await TestCodeAsync(
            $$"""
            namespace Example;

            {{SampleType}}

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    string text = {|#0:value.Add(1, 2)|};
                }
            }
            """);
    }
}
