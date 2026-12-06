using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Riok.Mapperly.Configuration;
using Riok.Mapperly.Symbols.Members;

namespace Riok.Mapperly.Descriptors.Mappings.MemberMappings;

[DebuggerDisplay("{DebuggerDisplay}")]
public record MemberMappingInfo(
    SourceMemberPath? SourceMember,
    NonEmptyMemberPath TargetMember,
    MemberValueMappingConfiguration? ValueConfiguration = null,
    MemberMappingConfiguration? Configuration = null
)
{
    public MemberMappingInfo(SourceMemberPath? sourceMember, NonEmptyMemberPath targetMember, MemberMappingConfiguration? configuration)
        : this(sourceMember, targetMember, null, configuration) { }

    public MemberMappingInfo(NonEmptyMemberPath targetMember, MemberValueMappingConfiguration configuration)
        : this(null, targetMember, configuration) { }

    public bool IsSourceNullable => SourceMember?.MemberPath.IsAnyReadNullable() ?? ValueConfiguration?.Value?.ConstantValue.IsNull ?? true;

    /// <summary>
    /// Whether any source path segment is declared in a nullable-oblivious context.
    /// Oblivious members carry no nullability information; Mapperly still guards them defensively,
    /// but must not report RMG089 as if the source were explicitly nullable.
    /// </summary>
    internal bool IsSourceOblivious => SourceMember?.MemberPath.Path.Any(IsReadOblivious) ?? false;

    private static bool IsReadOblivious(IMappableMember member) =>
        member switch
        {
            PropertyMember property => property.Symbol.Type.NullableAnnotation == NullableAnnotation.None
                && !property.Symbol.Type.IsValueType,
            FieldMember field => field.Symbol.Type.NullableAnnotation == NullableAnnotation.None && !field.Symbol.Type.IsValueType,
            ConstructorParameterMember parameter => parameter.Symbol.Type.NullableAnnotation == NullableAnnotation.None
                && !parameter.Symbol.Type.IsValueType,
            _ => false,
        };

    private string DebuggerDisplay =>
        $"{SourceMember?.MemberPath.FullName ?? ValueConfiguration?.DescribeValue()} => {TargetMember.FullName}";

    /// <summary>
    /// Returns <c>true</c> if the <see cref="SourceMember"/> and <see cref="TargetMember"/>
    /// were matched automatically by Mapperly without any additional user configuration.
    /// </summary>
    public bool IsAutoMatch => Configuration == null && ValueConfiguration == null;

    public TypeMappingKey ToTypeMappingKey()
    {
        if (SourceMember == null)
            throw new InvalidOperationException($"{SourceMember} and {TargetMember} need to be set to create a {nameof(TypeMappingKey)}");

        return new TypeMappingKey(
            SourceMember.MemberPath.MemberReadType,
            TargetMember.MemberWriteType,
            Configuration?.ToTypeMappingConfiguration()
        );
    }

    public string DescribeSource()
    {
        return SourceMember?.MemberPath.ToDisplayString(includeMemberType: false) ?? ValueConfiguration?.DescribeValue() ?? string.Empty;
    }
}
