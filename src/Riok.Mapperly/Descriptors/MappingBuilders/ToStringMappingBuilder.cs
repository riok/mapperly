using Microsoft.CodeAnalysis;
using Riok.Mapperly.Abstractions;
using Riok.Mapperly.Descriptors.Mappings;
using Riok.Mapperly.Diagnostics;
using Riok.Mapperly.Helpers;

namespace Riok.Mapperly.Descriptors.MappingBuilders;

public static class ToStringMappingBuilder
{
    public static NewInstanceMapping? TryBuildMapping(MappingBuilderContext ctx)
    {
        if (!ctx.IsConversionEnabled(MappingConversionType.ToStringMethod))
            return null;

        if (ctx.Target.SpecialType != SpecialType.System_String)
            return null;

        var (formatProvider, formatProviderIsDefault) = ctx.GetFormatProvider(ctx.MappingKey.Configuration.FormatProviderName);
        var stringFormat = ctx.MappingKey.Configuration.StringFormat;
        if (stringFormat == null && formatProvider == null)
            return BuildToStringMapping(ctx, FindToStringMethod(ctx, ToStringParameters.None));

        return (stringFormat, formatProvider, formatProviderIsDefault) switch
        {
            // ToString(string, IFormatProvider)
            (not null, not null, _) when FindToStringMethod(ctx, ToStringParameters.Both) is { } m => BuildToStringMapping(
                ctx,
                m,
                stringFormat,
                formatProvider.Name
            ),

            // ToString(string)
            (not null, not null, true) when FindToStringMethod(ctx, ToStringParameters.StringFormat) is { } m => BuildToStringMapping(
                ctx,
                m,
                stringFormat
            ),

            // ToString(string)
            (not null, null, _) when FindToStringMethod(ctx, ToStringParameters.StringFormat) is { } m => BuildToStringMapping(
                ctx,
                m,
                stringFormat
            ),

            // ToString(string, null)
            (not null, null, _) when FindToStringMethodWithNullableParameter(ctx, ToStringParameters.FormatProvider) is { } m =>
                BuildToStringMapping(ctx, m, stringFormat, simpleInvocation: false),

            // ToString(IFormatProvider)
            (null, not null, _) when FindToStringMethod(ctx, ToStringParameters.FormatProvider) is { } m => BuildToStringMapping(
                ctx,
                m,
                formatProviderName: formatProvider.Name
            ),

            // ToString(null, IFormatProvider)
            (null, not null, _) when FindToStringMethodWithNullableParameter(ctx, ToStringParameters.StringFormat) is { } m =>
                BuildToStringMapping(ctx, m, formatProviderName: formatProvider.Name, simpleInvocation: false),

            // ToString()
            (null, not null, true) => BuildToStringMapping(ctx, FindToStringMethod(ctx, ToStringParameters.None)),

            _ => ReportDiagnosticAndBuildUnformattedMapping(ctx),
        };
    }

    private static ToStringMapping BuildToStringMapping(
        MappingBuilderContext ctx,
        IMethodSymbol? method,
        string? stringFormat = null,
        string? formatProviderName = null,
        bool simpleInvocation = true
    )
    {
        NullFallbackValue? nullFallback =
            !ctx.Target.IsNullable()
            && !ctx.IgnoreQueryableProjectionNullHandling
            && method != null
            && ctx.SymbolAccessor.MayReturnNull(method, treatUnannotatedAsNullable: false)
                ? ctx.GetNullFallbackValue()
                : null;

        return new ToStringMapping(ctx.Source, ctx.Target, stringFormat, formatProviderName, simpleInvocation, nullFallback);
    }

    private static ToStringMapping ReportDiagnosticAndBuildUnformattedMapping(MappingBuilderContext ctx)
    {
        ctx.ReportDiagnostic(DiagnosticDescriptors.SourceDoesNotImplementToStringWithFormatParameters, ctx.Source);
        return BuildToStringMapping(ctx, FindToStringMethod(ctx, ToStringParameters.None));
    }

    private static IMethodSymbol? FindToStringMethodWithNullableParameter(MappingBuilderContext ctx, ToStringParameters nullableParameters)
    {
        return
            FindToStringMethod(ctx, ToStringParameters.Both) is { } m
            && (!nullableParameters.HasFlag(ToStringParameters.StringFormat) || m.Parameters[0].NullableAnnotation.IsNullable())
            && (!nullableParameters.HasFlag(ToStringParameters.FormatProvider) || m.Parameters[1].NullableAnnotation.IsNullable())
            ? m
            : null;
    }

    private static IMethodSymbol? FindToStringMethod(MappingBuilderContext ctx, ToStringParameters parameters)
    {
        var method = FindToStringMethod(ctx, ctx.Source, parameters);
        if (method != null)
        {
            return method;
        }

        return parameters == ToStringParameters.None ? FindToStringMethod(ctx, ctx.Compilation.ObjectType, parameters) : null;
    }

    private static IMethodSymbol? FindToStringMethod(MappingBuilderContext ctx, ITypeSymbol type, ToStringParameters parameters)
    {
        return ctx.SymbolAccessor.GetAllMethods(type, nameof(ToString)).FirstOrDefault(m => IsToStringMethod(ctx, m, parameters));
    }

    private static bool IsToStringMethod(MappingBuilderContext ctx, IMethodSymbol method, ToStringParameters parameters)
    {
        if (
            method
                is not {
                    MethodKind: MethodKind.Ordinary,
                    IsStatic: false,
                    IsAsync: false,
                    ReturnType.SpecialType: SpecialType.System_String,
                    IsGenericMethod: false,
                }
            || !ctx.SymbolAccessor.IsDirectlyAccessible(method)
        )
        {
            return false;
        }

        return parameters switch
        {
            ToStringParameters.None => method.Parameters.Length == 0,
            ToStringParameters.StringFormat => method.Parameters is [{ Type.SpecialType: SpecialType.System_String }],
            ToStringParameters.FormatProvider => method.Parameters.Length == 1
                && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, ctx.Types.Get<IFormatProvider>()),
            ToStringParameters.Both => method.Parameters is [{ Type.SpecialType: SpecialType.System_String }, _]
                && SymbolEqualityComparer.Default.Equals(method.Parameters[1].Type, ctx.Types.Get<IFormatProvider>()),
            _ => false,
        };
    }

    [Flags]
    private enum ToStringParameters
    {
        None = 0,
        StringFormat = 1 << 0,
        FormatProvider = 1 << 1,
        Both = StringFormat | FormatProvider,
    }
}
