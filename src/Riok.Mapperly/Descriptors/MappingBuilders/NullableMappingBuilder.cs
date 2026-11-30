using Riok.Mapperly.Descriptors.Mappings;
using Riok.Mapperly.Descriptors.Mappings.ExistingTarget;
using Riok.Mapperly.Diagnostics;
using Riok.Mapperly.Helpers;

namespace Riok.Mapperly.Descriptors.MappingBuilders;

public static class NullableMappingBuilder
{
    public static INewInstanceMapping? TryBuildMapping(MappingBuilderContext ctx)
    {
        if (!TryBuildNonNullableMappingKey(ctx, out var mappingKey, out var reportNullMismatch))
            return null;

        var delegateMapping = ctx.BuildMapping(mappingKey, MappingBuildingOptions.KeepUserSymbol | MappingBuildingOptions.EmbeddedMapping);
        if (delegateMapping == null)
            return null;

        // Honor a null-accepting user-defined conversion operator: when the selected conversion is a
        // cast and the operator accepts null directly, rebuild it against the nullable source so no
        // null guard is wrapped around it. Only applies when a cast is what the pipeline selected
        // anyway, so higher-priority structural mappings (ctor/parse/enumerable/...) keep precedence.
        if (
            delegateMapping is CastMapping
            && ctx.Source.IsNullable()
            && ctx.SymbolAccessor.HasNullAcceptingUserDefinedConversion(ctx.Source, ctx.Target)
            && (ImplicitCastMappingBuilder.TryBuildMapping(ctx) ?? ExplicitCastMappingBuilder.TryBuildMapping(ctx)) is { } castMapping
        )
        {
            return castMapping;
        }

        if (delegateMapping is ToStringMapping toStringMapping && ctx.Target.IsNullable())
        {
            delegateMapping = toStringMapping.WithoutNullFallback();
        }

        if (reportNullMismatch)
        {
            ctx.ReportDiagnostic(DiagnosticDescriptors.NullableSourceTypeToNonNullableTargetType, ctx.Source, ctx.Target);
        }

        return BuildNullDelegateMapping(ctx, delegateMapping);
    }

    public static IExistingTargetMapping? TryBuildExistingTargetMapping(MappingBuilderContext ctx)
    {
        if (!TryBuildNonNullableMappingKey(ctx, out var mappingKey, out var reportNullMismatch))
            return null;

        if (reportNullMismatch)
        {
            ctx.ReportDiagnostic(DiagnosticDescriptors.NullableSourceTypeToNonNullableTargetType, ctx.Source, ctx.Target);
        }

        var delegateMapping = ctx.FindOrBuildExistingTargetMapping(mappingKey);
        return delegateMapping == null ? null : new NullDelegateExistingTargetMapping(ctx.Source, ctx.Target, delegateMapping);
    }

    private static bool TryBuildNonNullableMappingKey(MappingBuilderContext ctx, out TypeMappingKey mappingKey, out bool reportNullMismatch)
    {
        var sourceIsNullable = ctx.Source.TryGetNonNullable(out var sourceNonNullable);
        var targetIsNullable = ctx.Target.TryGetNonNullable(out var targetNonNullable);
        if (!sourceIsNullable && !targetIsNullable)
        {
            mappingKey = default;
            reportNullMismatch = false;
            return false;
        }

        mappingKey = new TypeMappingKey(sourceNonNullable ?? ctx.Source, targetNonNullable ?? ctx.Target);

        // skip the diagnostic when null handling is ignored as the null guard is intentionally omitted.
        reportNullMismatch = sourceIsNullable && !targetIsNullable && !ctx.IgnoreQueryableProjectionNullHandling;
        return true;
    }

    private static INewInstanceMapping BuildNullDelegateMapping(MappingBuilderContext ctx, INewInstanceMapping mapping)
    {
        // when null handling is ignored, skip the null guard entirely and map the
        // source directly (still overwriting the nullable types and unwrapping nullable value types).
        if (ctx.IgnoreQueryableProjectionNullHandling)
            return new NullBypassDelegateMapping(ctx.Source, ctx.Target, mapping);

        var nullFallback = ctx.GetNullFallbackValue();

        return mapping switch
        {
            NewInstanceMethodMapping methodMapping => new NullDelegateMethodMapping(
                ctx.Source,
                ctx.Target,
                methodMapping,
                nullFallback,
                ctx.Configuration.SupportedFeatures.NullableAttributes
            ),
            _ => new NullDelegateMapping(ctx.Source, ctx.Target, mapping, nullFallback),
        };
    }
}
