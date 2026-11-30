using Microsoft.CodeAnalysis.CSharp;
using Riok.Mapperly.Abstractions;
using Riok.Mapperly.Descriptors.Mappings;
using Riok.Mapperly.Helpers;

namespace Riok.Mapperly.Descriptors.MappingBuilders;

public static class ImplicitCastMappingBuilder
{
    public static CastMapping? TryBuildMapping(MappingBuilderContext ctx)
    {
        if (!ctx.IsConversionEnabled(MappingConversionType.ImplicitCast))
            return null;

        if (ctx.Configuration.UseDeepCloning && !ctx.Source.IsImmutable() && !ctx.Target.IsImmutable())
            return null;

        // ClassifyConversion does not check if tuple field member names are the same
        // if tuple check isn't done then (A: int, B: int) -> (B: int, A: int) would be mapped
        // return source; instead of return (B: source.A, A: source.B);
        if (ctx.Target.IsTupleType)
            return null;

        var conversion = ctx.Compilation.ClassifyConversion(ctx.Source, ctx.Target);
        if (!conversion.IsImplicit)
            return null;

        if (
            ctx.Source.IsNullable()
            && !ctx.Target.IsNullable()
            && !ctx.SymbolAccessor.IsNullAcceptingUserDefinedConversion(conversion, ctx.Target)
        )
            return null;

        return new CastMapping(ctx.Source, ctx.Target, castType: ExplicitCastMappingBuilder.GetCastType(ctx, conversion));
    }
}
