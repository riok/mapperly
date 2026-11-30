using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using Microsoft.CodeAnalysis;
using Riok.Mapperly.Abstractions;
using Riok.Mapperly.Configuration;
using Riok.Mapperly.Configuration.MethodReferences;
using Riok.Mapperly.Descriptors.Mappings;
using Riok.Mapperly.Descriptors.Mappings.UserMappings;
using Riok.Mapperly.Diagnostics;
using Riok.Mapperly.Helpers;
using Riok.Mapperly.Symbols;

namespace Riok.Mapperly.Descriptors;

public static class UserMethodMappingExtractor
{
    internal static IEnumerable<IUserMapping> ExtractUserMappings(SimpleMappingBuilderContext ctx, ITypeSymbol mapperSymbol)
    {
        // extract user implemented and user defined mappings from mapper
        var methods = mapperSymbol.GetMembers().OfType<IMethodSymbol>().Where(method => IsMappingMethodCandidate(ctx, method));
        foreach (var method in methods)
        {
            var mapping = BuildUserDefinedMapping(ctx, method)
                ?? BuildUserImplementedMapping(
                    ctx,
                    method,
                    receiver: null,
                    allowPartial: false,
                    isStatic: mapperSymbol.IsStatic,
                    isExternal: false,
                    noExpressionInlining: IsNoExpressionInlining(ctx, method)
                );
            if (mapping != null)
                yield return mapping;
        }

        // static mapper cannot have base methods
        if (mapperSymbol.IsStatic)
            yield break;

        // extract user implemented mappings from base methods
        var baseAndInterfaceMethods = mapperSymbol.AllInterfaces.SelectMany(ctx.SymbolAccessor.GetAllMethods);
        if (mapperSymbol.BaseType is { } mapperBaseSymbol)
        {
            baseAndInterfaceMethods = baseAndInterfaceMethods.Concat(ctx.SymbolAccessor.GetAllMethods(mapperBaseSymbol));
        }

        baseAndInterfaceMethods = baseAndInterfaceMethods.Distinct(SymbolTypeEqualityComparer.MethodDefault);

        foreach (
            var mapping in BuildUserImplementedMappings(
                ctx,
                baseAndInterfaceMethods,
                null,
                targetType: null,
                isStatic: false,
                isExternal: true
            )
        )
        {
            yield return mapping;
        }
    }

    internal static IEnumerable<INewInstanceUserMapping> ExtractNamedUserImplementedNewInstanceMappings(
        SimpleMappingBuilderContext ctx,
        ITypeSymbol mapperSymbol,
        string name
    ) => ExtractNamedUserImplementedMappings<INewInstanceUserMapping>(ctx, mapperSymbol, name);

    internal static IEnumerable<IExistingTargetUserMapping> ExtractNamedUserImplementedExistingInstanceMappings(
        SimpleMappingBuilderContext ctx,
        ITypeSymbol mapperSymbol,
        string name
    ) => ExtractNamedUserImplementedMappings<IExistingTargetUserMapping>(ctx, mapperSymbol, name);

    internal static IEnumerable<IUserMapping> ExtractNamedUserImplementedMappings(
        SimpleMappingBuilderContext ctx,
        IMethodReferenceConfiguration? target,
        bool noExpressionInlining
    )
    {
        if (target is null || !target.IsExternal)
        {
            return [];
        }

        var type = target.GetTargetType(ctx);
        if (type is null)
        {
            return [];
        }

        var methods = ctx.SymbolAccessor.GetAllMethods(type).Where(e => ctx.AttributeAccessor.IsMappingNameEqualTo(e, target.Name));
        return BuildUserImplementedMappings(
            ctx,
            methods,
            target.GetTargetName(ctx),
            type,
            type.IsStatic,
            isExternal: true,
            noExpressionInlining: noExpressionInlining,
            isDefault: false,
            requireAttribute: false
        );
    }

    internal static IEnumerable<IUserMapping> ExtractUserImplementedMappings(
        SimpleMappingBuilderContext ctx,
        ITypeSymbol type,
        string? receiver,
        bool isStatic,
        bool isExternal,
        bool noExpressionInlining
    )
    {
        // Ignore the mapper type itself.
        if (SymbolEqualityComparer.Default.Equals(type, ctx.MapperDeclaration.Symbol))
        {
            return [];
        }

        var methods = ctx
            .SymbolAccessor.GetAllMethods(type)
            .Concat(type.AllInterfaces.SelectMany(ctx.SymbolAccessor.GetAllMethods))
            .Distinct(SymbolTypeEqualityComparer.MethodDefault);
        return BuildUserImplementedMappings(ctx, methods, receiver, type, isStatic, isExternal, noExpressionInlining);
    }

    private static IEnumerable<IUserMapping> BuildUserImplementedMappings(
        SimpleMappingBuilderContext ctx,
        IEnumerable<IMethodSymbol> methods,
        string? receiver,
        ITypeSymbol? targetType,
        bool isStatic,
        bool isExternal,
        bool? noExpressionInlining = null,
        bool? isDefault = null,
        bool requireAttribute = true
    )
    {
        foreach (var method in methods)
        {
            if (!IsMappingMethodCandidate(ctx, method, requireAttribute))
                continue;

            // Static methods on external instance mappers cannot be accessed through an instance receiver (CS0176)
            var methodReceiver =
                method.IsStatic && !isStatic && receiver != null && targetType != null
                    ? targetType.FullyQualifiedIdentifierName()
                    : receiver;

            // Partial method declarations are allowed for base classes,
            // but still treated as user implemented methods,
            // since the user should provide an implementation elsewhere.
            // This is the case if a partial mapper class is extended.
            var mapping = BuildUserImplementedMapping(
                ctx,
                method,
                methodReceiver,
                true,
                isStatic,
                isExternal,
                // imported methods use the flag of the use site, base and interface methods resolve it per method
                noExpressionInlining ?? IsNoExpressionInlining(ctx, method),
                isDefault
            );
            if (mapping != null)
                yield return mapping;
        }
    }

    private static bool IsMappingMethodCandidate(SimpleMappingBuilderContext ctx, IMethodSymbol method, bool requireAttribute = true)
    {
        requireAttribute &= !ctx.Configuration.Mapper.AutoUserMappings;

        // ignore all non-ordinary methods (e.g. ctor, operators, etc.) and methods declared on the object type (e.g. ToString)
        return method.MethodKind == MethodKind.Ordinary
            && ctx.SymbolAccessor.IsDirectlyAccessible(method)
            && !SymbolEqualityComparer.Default.Equals(method.ReceiverType, ctx.Compilation.ObjectType)
            && !ctx.SymbolAccessor.HasAttribute<ObjectFactoryAttribute>(method)
            && (
                !requireAttribute
                || ctx.SymbolAccessor.HasAttribute<UserMappingAttribute>(method)
                || method.IsPartialDefinition && ctx.SymbolAccessor.HasAttribute<MapperAttribute>(method.ContainingType)
            );
    }

    private static IUserMapping? BuildUserImplementedMapping(
        SimpleMappingBuilderContext ctx,
        IMethodSymbol method,
        string? receiver,
        bool allowPartial,
        bool isStatic,
        bool isExternal,
        bool noExpressionInlining,
        bool? isDefault = null
    )
    {
        var userMappingConfig = GetUserMappingConfig(ctx, method, out var hasAttribute);
        // static abstract and static virtual interface members can only be accessed through a type parameter
        var valid =
            (allowPartial || !method.IsPartialDefinition)
            && (!isStatic || method.IsStatic)
            && method is not { IsStatic: true, IsAbstract: true } and not { IsStatic: true, IsVirtual: true };

        if (!valid || !UserMappingMethodParameterExtractor.BuildParameters(ctx, method, out var parameters))
        {
            if (!hasAttribute || userMappingConfig.Ignore == true)
                return null;

            var name = receiver == null ? method.Name : receiver + method.Name;
            ctx.ReportDiagnostic(DiagnosticDescriptors.UnsupportedMappingMethodSignature, method, name);
            return null;
        }

        if (userMappingConfig.Ignore == true)
            return null;

        if (method.ReturnsVoid && parameters.TargetOriginalValueParameter is not null)
        {
            var name = receiver == null ? method.Name : receiver + method.Name;
            ctx.ReportDiagnostic(DiagnosticDescriptors.UnsupportedMappingMethodSignature, method, name);
            return null;
        }

        // Generic user-implemented methods are stored as templates
        // that are matched against concrete type pairs during mapping resolution.
        if (method.IsGenericMethod)
        {
            return BuildGenericUserImplementedMapping(
                ctx,
                method,
                receiver,
                parameters,
                isExternal,
                noExpressionInlining,
                userMappingConfig.Default ?? isDefault
            );
        }

        if (method.ReturnsVoid)
        {
            return new UserImplementedExistingTargetMethodMapping(
                receiver,
                method,
                userMappingConfig.Default ?? isDefault,
                parameters.Source,
                parameters.Target!.Value,
                parameters.Source.Type,
                parameters.Target!.Value.Type,
                parameters.ReferenceHandler,
                isExternal,
                noExpressionInlining
            );
        }

        var (targetType, targetTypeNullability) = BuildTargetType(ctx, method, parameters.Source.Name);
        return new UserImplementedMethodMapping(
            receiver,
            method,
            userMappingConfig.Default ?? isDefault,
            parameters.Source,
            parameters.Source.Type,
            targetType,
            parameters.ReferenceHandler,
            parameters.TargetOriginalValueParameter,
            isExternal,
            targetTypeNullability,
            noExpressionInlining
        );
    }

    private static IUserMapping? BuildGenericUserImplementedMapping(
        SimpleMappingBuilderContext ctx,
        IMethodSymbol method,
        string? receiver,
        MappingMethodParameters parameters,
        bool isExternal,
        bool noExpressionInlining,
        bool? isDefault
    )
    {
        if (method.ReturnsVoid)
        {
            if (parameters.Target is not { } targetParam)
                return null;

            return new GenericUserImplementedExistingTargetMethodMapping(
                receiver,
                method,
                parameters.Source,
                targetParam,
                parameters.ReferenceHandler,
                isExternal,
                noExpressionInlining
            );
        }

        var (targetType, targetTypeNullability) = BuildTargetType(ctx, method, parameters.Source.Name);
        return new GenericUserImplementedNewInstanceMethodMapping(
            receiver,
            method,
            parameters.Source,
            targetType,
            parameters.ReferenceHandler,
            parameters.TargetOriginalValueParameter,
            isExternal,
            targetTypeNullability,
            noExpressionInlining
        );
    }

    private static (ITypeSymbol, UserImplementedMethodMapping.TargetNullability) BuildTargetType(
        SimpleMappingBuilderContext ctx,
        IMethodSymbol method,
        string sourceParameterName
    )
    {
        var effectiveReturnType = ctx.SymbolAccessor.UpgradeReturnNullable(method);
        var targetType = ctx.SymbolAccessor.UpgradeNullable(effectiveReturnType);

        if (!targetType.IsNullable() || ctx.SymbolAccessor.TryHasAttribute<NotNullAttribute>(method.GetReturnTypeAttributes()))
        {
            return (targetType, UserImplementedMethodMapping.TargetNullability.NeverNull);
        }

        var targetNotNullIfSourceNotNull = ctx
            .AttributeAccessor.TryAccess<NotNullIfNotNullAttribute>(method.GetReturnTypeAttributes())
            .Any(attr => string.Equals(attr.ParameterName, sourceParameterName, StringComparison.Ordinal));
        var nullability = targetNotNullIfSourceNotNull
            ? UserImplementedMethodMapping.TargetNullability.NotNullIfSourceNotNull
            : UserImplementedMethodMapping.TargetNullability.Nullable;
        return (targetType, nullability);
    }

    private static IUserMapping? BuildUserDefinedMapping(SimpleMappingBuilderContext ctx, IMethodSymbol methodSymbol)
    {
        if (!methodSymbol.IsPartialDefinition)
            return null;

        if (HasTargetOriginalValueParameter(ctx, methodSymbol))
        {
            ctx.ReportDiagnostic(DiagnosticDescriptors.MappingOriginalValueNotSupportedForGeneratedMethod, methodSymbol, methodSymbol.Name);
            return null;
        }

        if (methodSymbol.IsAsync)
        {
            ctx.ReportDiagnostic(DiagnosticDescriptors.UnsupportedMappingMethodSignature, methodSymbol, methodSymbol.Name);
            return null;
        }

        var noExpressionInlining = IsNoExpressionInlining(ctx, methodSymbol);
        if (TryBuildRuntimeTargetTypeMapping(ctx, methodSymbol, noExpressionInlining) is { } userMapping)
            return userMapping;

        if (TryBuildExpressionMapping(ctx, methodSymbol, noExpressionInlining) is { } expressionMapping)
            return expressionMapping;

        if (!UserMappingMethodParameterExtractor.BuildParameters(ctx, methodSymbol, out var parameters))
        {
            ctx.ReportDiagnostic(DiagnosticDescriptors.UnsupportedMappingMethodSignature, methodSymbol, methodSymbol.Name);
            return null;
        }

        if (parameters.TargetOriginalValueParameter != null)
        {
            ctx.ReportDiagnostic(DiagnosticDescriptors.MappingOriginalValueNotSupportedForGeneratedMethod, methodSymbol, methodSymbol.Name);
            return null;
        }

        if (methodSymbol.IsGenericMethod)
            return BuildGenericTypeMapping(ctx, methodSymbol, parameters, noExpressionInlining);

        if (parameters.Target.HasValue)
        {
            return new UserDefinedExistingTargetMethodMapping(
                methodSymbol,
                parameters.Source,
                parameters.Target.Value,
                parameters.ReferenceHandler,
                ctx.Configuration.Mapper.UseReferenceHandling,
                noExpressionInlining
            )
            {
                AdditionalSourceParameters = parameters.AdditionalParameters,
            };
        }

        var userMappingConfig = GetUserMappingConfig(ctx, methodSymbol, out _);
        if (userMappingConfig.Default == true && parameters.AdditionalParameters.Count > 0)
        {
            ctx.ReportDiagnostic(
                DiagnosticDescriptors.MappingMethodWithAdditionalParametersCannotBeDefaultMapping,
                methodSymbol,
                methodSymbol.Name
            );
        }

        var mapping = new UserDefinedNewInstanceMethodMapping(
            methodSymbol,
            parameters.AdditionalParameters.Count == 0 ? userMappingConfig.Default : false,
            parameters.Source,
            parameters.ReferenceHandler,
            ctx.SymbolAccessor.UpgradeNullable(methodSymbol.ReturnType),
            ctx.Configuration.Mapper.UseReferenceHandling,
            ctx.AttributeAccessor.HasAttribute<MapDerivedTypeAttribute<object, object>>(methodSymbol)
                || ctx.AttributeAccessor.HasAttribute<MapDerivedTypeAttribute>(methodSymbol),
            noExpressionInlining
        )
        {
            AdditionalSourceParameters = parameters.AdditionalParameters,
        };
        return mapping;
    }

    private static IUserMapping BuildGenericTypeMapping(
        SimpleMappingBuilderContext ctx,
        IMethodSymbol methodSymbol,
        MappingMethodParameters parameters,
        bool noExpressionInlining
    )
    {
        if (parameters.Target.HasValue)
        {
            return new UserDefinedExistingTargetGenericTypeMapping(
                methodSymbol,
                parameters.Source,
                parameters.Target.Value,
                parameters.ReferenceHandler,
                ctx.Configuration.Mapper.UseReferenceHandling,
                noExpressionInlining
            );
        }

        var targetType = ctx.SymbolAccessor.UpgradeNullable(methodSymbol.ReturnType);
        return new UserDefinedNewInstanceGenericTypeMapping(
            methodSymbol,
            parameters,
            targetType,
            ctx.Configuration.Mapper.UseReferenceHandling,
            GetTypeSwitchNullArm(targetType, parameters),
            ctx.Compilation.ObjectType.WithNullableAnnotation(NullableAnnotation.NotAnnotated),
            noExpressionInlining
        );
    }

    private static UserDefinedNewInstanceRuntimeTargetTypeParameterMapping? TryBuildRuntimeTargetTypeMapping(
        SimpleMappingBuilderContext ctx,
        IMethodSymbol methodSymbol,
        bool noExpressionInlining
    )
    {
        if (methodSymbol.IsGenericMethod)
            return null;

        if (
            !UserMappingMethodParameterExtractor.BuildRuntimeTargetTypeMappingParameters(ctx, methodSymbol, out var runtimeTargetTypeParams)
        )
        {
            return null;
        }

        var targetType = ctx.SymbolAccessor.UpgradeNullable(methodSymbol.ReturnType);
        return new UserDefinedNewInstanceRuntimeTargetTypeParameterMapping(
            methodSymbol,
            runtimeTargetTypeParams,
            ctx.Configuration.Mapper.UseReferenceHandling,
            targetType,
            GetTypeSwitchNullArm(targetType, runtimeTargetTypeParams),
            ctx.Compilation.ObjectType.WithNullableAnnotation(NullableAnnotation.NotAnnotated),
            noExpressionInlining
        );
    }

    private static UserDefinedExpressionMethodMapping? TryBuildExpressionMapping(
        SimpleMappingBuilderContext ctx,
        IMethodSymbol methodSymbol,
        bool noExpressionInlining
    )
    {
        if (methodSymbol.IsGenericMethod)
            return null;

        // Only handle parameterless methods - Expression<Func<TSource, TTarget>> mappings
        // are meant to be used like IQueryable projections where the source type comes from
        // the Expression's type arguments, not from method parameters
        if (methodSymbol.Parameters.Length > 0)
            return null;

        // Check if return type is Expression<Func<TSource, TTarget>>
        var returnType = methodSymbol.ReturnType;
        if (!returnType.ExtendsOrImplementsGeneric(ctx.Types.Get(typeof(Expression<>)), out var expressionType))
            return null;

        // Get the Func<TSource, TTarget> type argument
        if (expressionType.TypeArguments[0] is not INamedTypeSymbol funcType)
            return null;

        if (!funcType.ExtendsOrImplementsGeneric(ctx.Types.Get(typeof(Func<,>)), out var funcTypeArgs))
            return null;

        // Extract source and target types from the Func<TSource, TTarget> type arguments.
        // Unlike method parameters, type arguments do not go through SymbolAccessor.WrapMethodParameter,
        // so we need to upgrade nullability explicitly.
        var sourceType = ctx.SymbolAccessor.UpgradeNullable(funcTypeArgs.TypeArguments[0]);
        var targetType = ctx.SymbolAccessor.UpgradeNullable(funcTypeArgs.TypeArguments[1]);

        return new UserDefinedExpressionMethodMapping(
            methodSymbol,
            sourceType,
            targetType,
            ctx.SymbolAccessor.UpgradeNullable(returnType),
            noExpressionInlining
        );
    }

    private static bool HasTargetOriginalValueParameter(SimpleMappingBuilderContext ctx, IMethodSymbol method) =>
        method.Parameters.Any(p => ctx.SymbolAccessor.HasAttribute<MappingTargetOriginalValueAttribute>(p));

    private static NullFallbackValue? GetTypeSwitchNullArm(ITypeSymbol targetType, MappingMethodParameters parameters)
    {
        // target is always the return type for runtime target mappings
        Debug.Assert(parameters.Target == null);
        var sourceType = parameters.Source.Type;

        // A generic return type parameter can only accept a null/default return without a warning
        // when the return type itself is annotated as nullable (e.g. TTarget?),
        // not merely when its constraint allows nullable type arguments (e.g. where TTarget : class?).
        // For the source type parameter, we assume nullable by default unless constrained non-null.
        var targetCanBeNull = targetType is ITypeParameterSymbol tpsTarget
            ? tpsTarget.NullableAnnotation == NullableAnnotation.Annotated
            : targetType.IsNullable();
        var sourceCanBeNull = sourceType is ITypeParameterSymbol tpsSource ? tpsSource.IsNullable() ?? true : sourceType.IsNullable();
        return !sourceCanBeNull ? null
            : targetCanBeNull ? NullFallbackValue.Default
            : NullFallbackValue.ThrowArgumentNullException;
    }

    private static UserMappingConfiguration GetUserMappingConfig(
        SimpleMappingBuilderContext ctx,
        IMethodSymbol method,
        out bool hasAttribute
    )
    {
        var userMappingAttr = ctx.AttributeAccessor.AccessFirstOrDefault<UserMappingAttribute, UserMappingConfiguration>(method);
        hasAttribute = userMappingAttr != null;
        return userMappingAttr ?? new UserMappingConfiguration();
    }

    /// <summary>
    /// Whether a mapping method owned by the mapper is excluded from expression inlining.
    /// Not applied to imported methods, these are controlled by the use site.
    /// </summary>
    private static bool IsNoExpressionInlining(SimpleMappingBuilderContext ctx, IMethodSymbol method) =>
        ctx.Configuration.Mapper.NoExpressionInlining || ctx.SymbolAccessor.HasAttribute<MapperNoExpressionInliningAttribute>(method);

    private static IEnumerable<T> ExtractNamedUserImplementedMappings<T>(
        SimpleMappingBuilderContext ctx,
        ITypeSymbol mapperSymbol,
        string name
    )
    {
        return ctx
            .SymbolAccessor.GetAllDirectlyAccessibleMethods(mapperSymbol)
            .Where(m => ctx.AttributeAccessor.IsMappingNameEqualTo(m, name) && IsMappingMethodCandidate(ctx, m, requireAttribute: false))
            .Select(m =>
                BuildUserImplementedMapping(
                    ctx,
                    m,
                    null,
                    allowPartial: true,
                    isStatic: mapperSymbol.IsStatic,
                    isExternal: false,
                    noExpressionInlining: IsNoExpressionInlining(ctx, m)
                )
            )
            .OfType<T>();
    }
}
