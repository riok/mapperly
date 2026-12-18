using Riok.Mapperly.Diagnostics;

namespace Riok.Mapperly.Tests.Mapping;

public class DirectAssignmentMemberConfigurationTest
{
    [Theory]
    [InlineData("[MapperIgnoreSource(nameof(A.Id))]")]
    [InlineData("[MapperIgnoreTarget(nameof(A.Id))]")]
    [InlineData("[MapProperty(nameof(A.Id), nameof(A.Value))]")]
    [InlineData("[MapPropertyFromSource(nameof(A.Id), Use = nameof(GetId))]", "private int GetId(A a) => a.Id;")]
    [InlineData("[MapValue(nameof(A.Id), 10)]")]
    [InlineData("[MapNestedProperties(nameof(A.Nested))]")]
    public void SameTypeWithMemberConfigurationShouldDiagnostic(string attribute, string additionalMembers = "")
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            attribute + " partial A Map(A source); " + additionalMembers,
            "class A { public int Id { get; set; } public int Value { get; set; } public B Nested { get; set; } }",
            "class B { public int Id { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.MemberConfigurationOnDirectAssignmentMapping,
                "The member configuration of the mapping from A to A has no effect, because the source is returned as is instead of being mapped to a new instance"
            )
            .HaveAssertedAllDiagnostics()
            .HaveMethodBody("Map", "return source;");
    }

    [Fact]
    public void ImmutableSameTypeWithMemberConfigurationAndDeepCloningShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "[MapperIgnoreTarget(nameof(S.Id))] partial S Map(S source);",
            TestSourceBuilderOptions.WithDeepCloning,
            "struct S { public int Id { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.MemberConfigurationOnDirectAssignmentMapping,
                "The member configuration of the mapping from S to S has no effect, because the source is returned as is instead of being mapped to a new instance"
            )
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody("return source;");
    }

    [Fact]
    public void SameTypeWithIncludedMemberConfigurationShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapperIgnoreSource(nameof(A.Id))]
            [MapperIgnoreTarget(nameof(A.Id))]
            partial void Update(A source, A target);

            [IncludeMappingConfiguration(nameof(Update))]
            partial A Map(A source);
            """,
            "class A { public int Id { get; set; } public int Value { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.MemberConfigurationOnDirectAssignmentMapping,
                "The member configuration of the mapping from A to A has no effect, because the source is returned as is instead of being mapped to a new instance"
            )
            .HaveAssertedAllDiagnostics()
            .HaveMethodBody("Map", "return source;")
            .HaveMethodBody("Update", "target.Value = source.Value;");
    }

    [Fact]
    public void SameTypeExistingTargetWithMemberConfigurationShouldNotDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "[MapperIgnoreSource(nameof(A.Id))] [MapperIgnoreTarget(nameof(A.Id))] partial void Update(A source, A target);",
            "class A { public int Id { get; set; } public int Value { get; set; } }"
        );

        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("target.Value = source.Value;");
    }

    [Fact]
    public void SameTypeWithMemberConfigurationAndDeepCloningShouldNotDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "[MapperIgnoreSource(nameof(A.Id))] [MapperIgnoreTarget(nameof(A.Id))] partial A Map(A source);",
            TestSourceBuilderOptions.WithDeepCloning,
            "class A { public int Id { get; set; } public int Value { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::A();
                target.Value = source.Value;
                return target;
                """
            );
    }

    [Fact]
    public void SameTypeWithoutMemberConfigurationShouldNotDiagnostic()
    {
        var source = TestSourceBuilder.Mapping("A", "A", "class A { public int Id { get; set; } }");

        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return source;");
    }

    [Fact]
    public void NullableSameTypeWithMemberConfigurationShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "[MapperIgnoreTarget(nameof(A.Id))] partial A? Map(A? source);",
            "class A { public int Id { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.MemberConfigurationOnDirectAssignmentMapping,
                "The member configuration of the mapping from A? to A? has no effect, because the source is returned as is instead of being mapped to a new instance"
            )
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody("return source == null ? default : source;");
    }

    [Fact]
    public void NullableSourceToNonNullableTargetWithMemberConfigurationShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "[MapperIgnoreTarget(nameof(A.Id))] partial A Map(A? source);",
            "class A { public int Id { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(DiagnosticDescriptors.NullableSourceTypeToNonNullableTargetType)
            .HaveDiagnostic(
                DiagnosticDescriptors.MemberConfigurationOnDirectAssignmentMapping,
                "The member configuration of the mapping from A? to A has no effect, because the source is returned as is instead of being mapped to a new instance"
            )
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody("return source ?? throw new global::System.ArgumentNullException(nameof(source));");
    }
}
