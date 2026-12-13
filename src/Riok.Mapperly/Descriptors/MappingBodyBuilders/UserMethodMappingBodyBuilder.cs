using Riok.Mapperly.Configuration;
using Riok.Mapperly.Descriptors.Mappings;
using Riok.Mapperly.Descriptors.Mappings.UserMappings;
using Riok.Mapperly.Diagnostics;

namespace Riok.Mapperly.Descriptors.MappingBodyBuilders;

/// <summary>
/// Mapping body builder for user defined methods.
/// </summary>
public static class UserMethodMappingBodyBuilder
{
    public static void BuildMappingBody(MappingBuilderContext ctx, UserDefinedExistingTargetMethodMapping mapping)
    {
        // UserDefinedExistingTargetMethodMapping handles null already
        var delegateMapping = ctx.BuildExistingTargetMapping(
            new TypeMappingKey(mapping).NonNullable(),
            MappingBuildingOptions.KeepUserSymbol
        );
        if (delegateMapping != null)
        {
            mapping.SetDelegateMapping(delegateMapping);
            return;
        }

        ctx.ReportDiagnostic(DiagnosticDescriptors.CouldNotCreateMapping, mapping.SourceType, mapping.TargetType);
    }

    public static void BuildMappingBody(MappingBuilderContext ctx, UserDefinedNewInstanceMethodMapping mapping)
    {
        var options = MappingBuildingOptions.KeepUserSymbol;

        // the delegate mapping is not embedded
        // and is therefore reusable if there are no additional parameters
        // if embedded, only the original mapping is callable by others
        if (mapping is { InternalReferenceHandlingEnabled: true, AdditionalSourceParameters.Count: 0 })
        {
            options |= MappingBuildingOptions.MarkAsReusable;
        }

        var delegateMapping = ctx.BuildMapping(new TypeMappingKey(mapping), options);
        if (delegateMapping != null)
        {
            if (IsDirectAssignment(delegateMapping) && HasMemberConfigurations(ctx.Configuration.Members))
            {
                ctx.ReportDiagnostic(
                    DiagnosticDescriptors.MemberConfigurationOnDirectAssignmentMapping,
                    mapping.SourceType,
                    mapping.TargetType
                );
            }

            mapping.SetDelegateMapping(delegateMapping);
            return;
        }

        ctx.ReportDiagnostic(DiagnosticDescriptors.CouldNotCreateMapping, mapping.SourceType, mapping.TargetType);
    }

    // a nullable source or target wraps the direct assignment in a null handling mapping
    private static bool IsDirectAssignment(INewInstanceMapping mapping) =>
        mapping is DirectAssignmentMapping or NullDelegateMapping { DelegateMapping: DirectAssignmentMapping };

    // the ignore obsolete and required mapping strategies are not checked,
    // as they can also be configured on the mapper and apply to other mapping types
    private static bool HasMemberConfigurations(MembersMappingConfiguration members) =>
        members.IgnoredSources.Count > 0
        || members.IgnoredTargets.Count > 0
        || members.ValueMappings.Count > 0
        || members.ExplicitMappings.Count > 0
        || members.NestedMappings.Count > 0;
}
