using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Riok.Mapperly.Helpers;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;
using static Riok.Mapperly.Emit.Syntax.SyntaxFactoryHelper;

namespace Riok.Mapperly.Descriptors.Mappings;

/// <summary>
/// Represents a mapping which works by invoking
/// the Parse static method on the source object.
/// <code>
/// target = TTarget.Parse(source);
/// </code>
/// If the Parse method takes an IFormatProvider that is passed across,
/// respecting the <see cref="Riok.Mapperly.Abstractions.FormatProviderAttribute"/> format provider logic
/// </summary>
public class ParseMethodMapping(
    ITypeSymbol sourceType,
    ITypeSymbol targetType,
    IMethodSymbol method,
    string? formatProviderName,
    bool simpleInvocation
) : NewInstanceMapping(sourceType, targetType)
{
    public override ExpressionSyntax Build(TypeMappingBuildContext ctx)
    {
        ExpressionSyntax? formatProviderArgument =
            formatProviderName != null ? IdentifierName(formatProviderName)
            : simpleInvocation ? null
            : NullLiteral();
        var arguments = new ExpressionSyntax?[] { ctx.Source, formatProviderArgument }
            .WhereNotNull()
            .ToArray();
        return ctx.SyntaxFactory.StaticInvocation(method, arguments);
    }
}
