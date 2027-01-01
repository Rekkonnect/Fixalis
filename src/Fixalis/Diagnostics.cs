// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using System.Collections.Immutable;

namespace Fixalis;

internal static class DiagnosticsFactory
{
    private static FxlDiagnosticDescriptorStorage Storage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public static Diagnostic CreateFXL0001(Location location, string memberName)
    {
        return Diagnostic.Create(
            Storage[0001]!,
            location,
            memberName);
    }

    public static Diagnostic CreateFXL0002(Location location, string memberName)
    {
        return Diagnostic.Create(
            Storage[0002]!,
            location,
            memberName);
    }

    public static Diagnostic CreateFXL0003(Location location)
    {
        return Diagnostic.Create(
            Storage[0003]!,
            location);
    }

    public static Diagnostic CreateFXL0004(Location location)
    {
        return Diagnostic.Create(
            Storage[0004]!,
            location);
    }

    public static Diagnostic CreateFXL0005(Location location)
    {
        return Diagnostic.Create(
            Storage[0005]!,
            location);
    }

    public static Diagnostic CreateFXL0006(Location location)
    {
        return Diagnostic.Create(
            Storage[0006]!,
            location);
    }

    public static Diagnostic CreateFXL0017(Location location, string attributeName)
    {
        return Diagnostic.Create(
            Storage[0017]!,
            location,
            attributeName);
    }

    public static Diagnostic CreateFXL0018(Location location, string symbolName)
    {
        return Diagnostic.Create(
            Storage[0018]!,
            location,
            symbolName);
    }

    public static Diagnostic CreateFXL0019(Location location, string operatorNote)
    {
        return Diagnostic.Create(
            Storage[0019]!,
            location,
            operatorNote);
    }

    public static Diagnostic CreateFXL0020(Location location)
    {
        return Diagnostic.Create(
            Storage[0020]!,
            location);
    }

    public static Diagnostic CreateFXL0021(Location location)
    {
        return Diagnostic.Create(
            Storage[0021]!,
            location);
    }

    public static Diagnostic CreateFXL0022(Location location, string typeName)
    {
        return Diagnostic.Create(
            Storage[0022]!,
            location,
            typeName);
    }

    public static Diagnostic CreateFXL0023(Location location, string fieldName)
    {
        return Diagnostic.Create(
            Storage[0023]!,
            location,
            fieldName);
    }

    public static Diagnostic CreateFXL0024(Location location)
    {
        return Diagnostic.Create(
            Storage[0024]!,
            location);
    }

    public static Diagnostic CreateFXL0025(Location location)
    {
        return Diagnostic.Create(
            Storage[0025]!,
            location);
    }

    public static Diagnostic CreateFXL0026(Location location, string identifierName)
    {
        return Diagnostic.Create(
            Storage[0026]!,
            location,
            identifierName);
    }

    public static Diagnostic CreateFXL0027(Location location, string aliasName)
    {
        return Diagnostic.Create(
            Storage[0027]!,
            location,
            aliasName);
    }

    public static Diagnostic CreateFXL0028(Location location)
    {
        return Diagnostic.Create(
            Storage[0028]!,
            location);
    }

    public static Diagnostic CreateFXL0029(Location location)
    {
        return Diagnostic.Create(
            Storage[0029]!,
            location);
    }

    public static Diagnostic CreateFXL0030(Location location)
    {
        return Diagnostic.Create(
            Storage[0030]!,
            location);
    }

    public static Diagnostic CreateFXL0031(Location location)
    {
        return Diagnostic.Create(
            Storage[0031]!,
            location);
    }

    public static Diagnostic CreateFXL0033(Location location)
    {
        return Diagnostic.Create(
            Storage[0033]!,
            location);
    }

    public static Diagnostic CreateFXL0034(Location location)
    {
        return Diagnostic.Create(
            Storage[0034]!,
            location);
    }

    public static Diagnostic CreateFXL0035(Location location)
    {
        return Diagnostic.Create(
            Storage[0035]!,
            location);
    }

    public static Diagnostic CreateFXL0036(Location location)
    {
        return Diagnostic.Create(
            Storage[0036]!,
            location);
    }

    public static Diagnostic CreateFXL0038(Location location)
    {
        return Diagnostic.Create(
            Storage[0038]!,
            location);
    }

    public static Diagnostic CreateFXL0039(Location location)
    {
        return Diagnostic.Create(
            Storage[0039]!,
            location);
    }

    public static Diagnostic CreateFXL0040(Location location)
    {
        return Diagnostic.Create(
            Storage[0040]!,
            location);
    }

    public static Diagnostic CreateFXL0041(Location location)
    {
        return Diagnostic.Create(
            Storage[0041]!,
            location);
    }

    public static Diagnostic CreateFXL0043(Location location)
    {
        return Diagnostic.Create(
            Storage[0043]!,
            location);
    }

    public static Diagnostic CreateFXL0046(Location location)
    {
        return Diagnostic.Create(
            Storage[0046]!,
            location);
    }

    public static Diagnostic CreateFXL0046(
        Location location,
        ImmutableDictionary<string, string?> properties)
    {
        return Diagnostic.Create(
            Storage[0046]!,
            location,
            properties: properties);
    }

    public static Diagnostic CreateFXL0048(Location location)
    {
        return Diagnostic.Create(
            Storage[0048]!,
            location);
    }

    public static Diagnostic CreateFXL0049(Location location, string parameterName)
    {
        return Diagnostic.Create(
            Storage[0049]!,
            location,
            parameterName);
    }

    public static Diagnostic CreateFXL0050(Location location)
    {
        return Diagnostic.Create(
            Storage[0050]!,
            location);
    }

    public static Diagnostic CreateFXL0051(Location location)
    {
        return Diagnostic.Create(
            Storage[0051]!,
            location);
    }

    public static Diagnostic CreateFXL0052(Location location)
    {
        return Diagnostic.Create(
            Storage[0052]!,
            location);
    }

    public static Diagnostic CreateFXL0053(Location location)
    {
        return Diagnostic.Create(
            Storage[0053]!,
            location);
    }

    public static Diagnostic CreateFXL0054(Location location)
    {
        return Diagnostic.Create(
            Storage[0054]!,
            location);
    }

    public static Diagnostic CreateFXL0055(Location location)
    {
        return Diagnostic.Create(
            Storage[0055]!,
            location);
    }

    public static Diagnostic CreateFXL0056(Location location)
    {
        return Diagnostic.Create(
            Storage[0056]!,
            location);
    }

    public static Diagnostic CreateFXL0057(Location location)
    {
        return Diagnostic.Create(
            Storage[0057]!,
            location);
    }

    public static Diagnostic CreateFXL0058(Location location)
    {
        return Diagnostic.Create(
            Storage[0058]!,
            location);
    }

    public static Diagnostic CreateFXL0059(Location location)
    {
        return Diagnostic.Create(
            Storage[0059]!,
            location);
    }

    public static Diagnostic CreateFXL0060(Location location)
    {
        return Diagnostic.Create(
            Storage[0060]!,
            location);
    }

    public static Diagnostic CreateFXL0061(Location location)
    {
        return Diagnostic.Create(
            Storage[0061]!,
            location);
    }

    public static Diagnostic CreateFXL0062(Location location)
    {
        return Diagnostic.Create(
            Storage[0062]!,
            location);
    }

    public static Diagnostic CreateFXL0063(Location location)
    {
        return Diagnostic.Create(
            Storage[0063]!,
            location);
    }

    public static Diagnostic CreateFXL0064(Location location)
    {
        return Diagnostic.Create(
            Storage[0064]!,
            location);
    }

    public static Diagnostic CreateFXL0065(Location location)
    {
        return Diagnostic.Create(
            Storage[0065]!,
            location);
    }

    public static Diagnostic CreateFXL0068(Location location)
    {
        return Diagnostic.Create(
            Storage[0068]!,
            location);
    }

    public static Diagnostic CreateFXL0069(Location location)
    {
        return Diagnostic.Create(
            Storage[0069]!,
            location);
    }

    public static Diagnostic CreateFXL0070(Location location)
    {
        return Diagnostic.Create(
            Storage[0070]!,
            location);
    }

    public static Diagnostic CreateFXL0071(Location location)
    {
        return Diagnostic.Create(
            Storage[0071]!,
            location);
    }

    public static Diagnostic CreateFXL0072(Location location)
    {
        return Diagnostic.Create(
            Storage[0072]!,
            location);
    }

    public static Diagnostic CreateFXL0073(Location location)
    {
        return Diagnostic.Create(
            Storage[0073]!,
            location);
    }

    public static Diagnostic CreateFXL0074(Location location)
    {
        return Diagnostic.Create(
            Storage[0074]!,
            location);
    }

    public static Diagnostic CreateFXL0075(Location location, string handlerName)
    {
        return Diagnostic.Create(
            Storage[0075]!,
            location,
            handlerName);
    }

    public static Diagnostic CreateFXL0076(Location location)
    {
        return Diagnostic.Create(
            Storage[0076]!,
            location);
    }

    public static Diagnostic CreateFXL0077(Location location)
    {
        return Diagnostic.Create(
            Storage[0077]!,
            location);
    }

    public static Diagnostic CreateFXL0078(Location location, string group)
    {
        return Diagnostic.Create(
            Storage[0078]!,
            location,
            group);
    }

    public static Diagnostic CreateFXL0079(Location location)
    {
        return Diagnostic.Create(
            Storage[0079]!,
            location);
    }

    public static Diagnostic CreateFXL0080(Location location)
    {
        return Diagnostic.Create(
            Storage[0080]!,
            location);
    }

    public static Diagnostic CreateFXL0081(Location location, string group)
    {
        return Diagnostic.Create(
            Storage[0081]!,
            location,
            group);
    }

    public static Diagnostic CreateFXL0082(Location location)
    {
        return Diagnostic.Create(
            Storage[0082]!,
            location);
    }

    public static Diagnostic CreateFXL0083(Location location)
    {
        return Diagnostic.Create(
            Storage[0083]!,
            location);
    }

    public static Diagnostic CreateFXL0084(Location location)
    {
        return Diagnostic.Create(
            Storage[0084]!,
            location);
    }

    public static Diagnostic CreateFXL0085(Location location)
    {
        return Diagnostic.Create(
            Storage[0085]!,
            location);
    }

    public static Diagnostic CreateFXL0086(Location location)
    {
        return Diagnostic.Create(
            Storage[0086]!,
            location);
    }

    public static Diagnostic CreateFXL0087(Location location, string attributeName, string memberName)
    {
        return Diagnostic.Create(
            Storage[0087]!,
            location,
            attributeName,
            memberName);
    }

    public static Diagnostic CreateFXL0088(Location location)
    {
        return Diagnostic.Create(
            Storage[0088]!,
            location);
    }

    public static Diagnostic CreateFXL0089(Location location)
    {
        return Diagnostic.Create(
            Storage[0089]!,
            location);
    }

    public static Diagnostic CreateFXL0090(Location location)
    {
        return Diagnostic.Create(
            Storage[0090]!,
            location);
    }

    public static Diagnostic CreateFXL0091(Location location)
    {
        return Diagnostic.Create(
            Storage[0091]!,
            location);
    }

    public static Diagnostic CreateFXL0092(Location location)
    {
        return Diagnostic.Create(
            Storage[0092]!,
            location);
    }

    public static Diagnostic CreateFXL0093(Location location)
    {
        return Diagnostic.Create(
            Storage[0093]!,
            location);
    }

    public static Diagnostic CreateFXL0094(Location location)
    {
        return Diagnostic.Create(
            Storage[0094]!,
            location);
    }

    public static Diagnostic CreateFXL0095(
        Location location,
        string namespaceName,
        int importingFiles,
        int projectFiles)
    {
        return Diagnostic.Create(
            Storage[0095]!,
            location,
            properties: ImmutableDictionary<string, string?>.Empty.Add(
                CommonUsingAnalyzer.NamespacePropertyName, namespaceName),
            namespaceName,
            importingFiles,
            projectFiles);
    }

    public static Diagnostic CreateFXL0096(Location location, string parameterName, string unusedParameterName)
    {
        return Diagnostic.Create(
            Storage[0096]!,
            location,
            parameterName,
            unusedParameterName);
    }

    public static Diagnostic CreateFXL0097(Location location, string parameterName)
    {
        return Diagnostic.Create(
            Storage[0097]!,
            location,
            parameterName);
    }

    public static Diagnostic CreateFXL0098(Location location, int lines, int threshold)
    {
        return Diagnostic.Create(
            Storage[0098]!,
            location,
            lines,
            threshold);
    }

    public static Diagnostic CreateFXL0099(Location location, int lines, int threshold)
    {
        return Diagnostic.Create(
            Storage[0099]!,
            location,
            lines,
            threshold);
    }

    public static Diagnostic CreateFXL0100(Location location, string parameterName, string localFunctionName)
    {
        return Diagnostic.Create(
            Storage[0100]!,
            location,
            parameterName,
            localFunctionName);
    }

    public static Diagnostic CreateFXL0101(
        Location location,
        string parameterName,
        string localFunctionName,
        string capturedName)
    {
        return Diagnostic.Create(
            Storage[0101]!,
            location,
            parameterName,
            localFunctionName,
            capturedName);
    }

    public static Diagnostic CreateFXL0104(Location location, string fieldName, string typeName)
    {
        return Diagnostic.Create(
            Storage[0104]!,
            location,
            fieldName,
            typeName);
    }

    public static Diagnostic CreateFXL0105(Location location)
    {
        return Diagnostic.Create(
            Storage[0105]!,
            location);
    }

    public static Diagnostic CreateFXL0106(Location location, string callName)
    {
        return Diagnostic.Create(
            Storage[0106]!,
            location,
            callName);
    }

    public static Diagnostic CreateFXL0107(Location location, string localName)
    {
        return Diagnostic.Create(
            Storage[0107]!,
            location,
            localName);
    }

    public static Diagnostic CreateFXL0108(Location location, string memberName)
    {
        return Diagnostic.Create(
            Storage[0108]!,
            location,
            memberName);
    }

    public static Diagnostic CreateFXL0109(
        Location location,
        string attributeName,
        string methodName)
    {
        return Diagnostic.Create(
            Storage[0109]!,
            location,
            attributeName,
            methodName);
    }

    public static Diagnostic CreateFXL0110(Location location, string attributeName)
    {
        return Diagnostic.Create(
            Storage[0110]!,
            location,
            attributeName);
    }

    public static Diagnostic CreateFXL0111(Location location)
    {
        return Diagnostic.Create(
            Storage[0111]!,
            location);
    }

    public static Diagnostic CreateFXL0112(Location location)
    {
        return Diagnostic.Create(
            Storage[0112]!,
            location);
    }

    public static Diagnostic CreateFXL0113(Location location)
    {
        return Diagnostic.Create(
            Storage[0113]!,
            location);
    }

    public static Diagnostic CreateFXL0114(Location location, string handlerName)
    {
        return Diagnostic.Create(
            Storage[0114]!,
            location,
            handlerName);
    }

    public static Diagnostic CreateFXL0115(Location location, string handlerName)
    {
        return Diagnostic.Create(
            Storage[0115]!,
            location,
            handlerName);
    }

    public static Diagnostic CreateFXL0116(Location location)
    {
        return Diagnostic.Create(
            Storage[0116]!,
            location);
    }

    public static Diagnostic CreateFXL0117(Location location)
    {
        return Diagnostic.Create(
            Storage[0117]!,
            location);
    }

    public static Diagnostic CreateFXL0118(Location location, string elementType)
    {
        return Diagnostic.Create(
            Storage[0118]!,
            location,
            elementType);
    }

    public static Diagnostic CreateFXL0119(Location location)
    {
        return Diagnostic.Create(
            Storage[0119]!,
            location);
    }

    public static Diagnostic CreateFXL0120(Location location)
    {
        return Diagnostic.Create(
            Storage[0120]!,
            location);
    }

    public static Diagnostic CreateFXL0121(Location location)
    {
        return Diagnostic.Create(
            Storage[0121]!,
            location);
    }

    public static Diagnostic CreateFXL0102(Location location, string localFunctionName)
    {
        return Diagnostic.Create(
            Storage[0102]!,
            location,
            localFunctionName);
    }

    public static Diagnostic CreateFXL0103(Location location, string localFunctionName)
    {
        return Diagnostic.Create(
            Storage[0103]!,
            location,
            localFunctionName);
    }
}

