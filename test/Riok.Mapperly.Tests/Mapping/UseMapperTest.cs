using Riok.Mapperly.Diagnostics;

namespace Riok.Mapperly.Tests.Mapping;

public class UseMapperTest
{
    [Fact]
    public void UseMapper()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();
            private partial B Map(A source);
            """,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { public BExternal ToBExternal(AExternal source) => new BExternal(); }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(_otherMapper.ToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void UseMapperWithStaticInterfaceMethod()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();
            private partial B Map(A source);
            """,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "interface IOtherMapper { static BExternal ToBExternal(AExternal source) => new BExternal(); }",
            "class OtherMapper : IOtherMapper;"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(global::IOtherMapper.ToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void UsePropertyMapper()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private OtherMapper otherMapper { get; } = new();
            private partial B Map(A source);
            """,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { public BExternal ToBExternal(AExternal source) => new BExternal(); }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(otherMapper.ToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void StaticMethod()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();
            private partial B Map(A source);
            """,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { public static BExternal ToBExternal(AExternal source) => new BExternal(); }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(global::OtherMapper.ToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void StaticExistingTargetMethod()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();
            private partial void Map(A source, B target);
            """,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { public static void ToBExternal(AExternal source, BExternal target) { } }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                global::OtherMapper.ToBExternal(source.Value, target.Value);
                """
            );
    }

    [Fact]
    public Task ReferenceHandling()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();
            private partial B Map(A source, [ReferenceHandler] IReferenceHandler refHandler);
            """,
            TestSourceBuilderOptions.WithReferenceHandling,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { public BExternal ToBExternal(AExternal source, [ReferenceHandler] IReferenceHandler refHandler) => new BExternal(); }"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ReferenceHandlingEnabledNoParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();
            private partial B Map(A source, [ReferenceHandler] IReferenceHandler refHandler);
            """,
            TestSourceBuilderOptions.WithReferenceHandling,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { public BExternal ToBExternal(AExternal source) => new BExternal(); }"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void IgnorePrivateMethod()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();
            private partial B Map(A source);
            """,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { private BExternal ToBExternal(AExternal source) => new BExternal(); }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(MapToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void UseGeneratedMapper()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();
            private partial B Map(A source);
            """,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "[Mapper] partial class OtherMapper { public partial BExternal ToBExternal(AExternal source); }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(_otherMapper.ToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void IgnoreInvalidSignature()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();
            private partial B Map(A source);
            """,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { public void NotAMappingMethod(AExternal source) {} }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(MapToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void PreferInternalMapping()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();
            private partial B Map(A source);
            private partial BExternal MapInternal(AExternal source);
            """,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { public BExternal ToBExternal(AExternal source) => new BExternal(); }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(MapInternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void PreferInternalImplementedMapping()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();
            private partial B Map(A source);
            private BExternal MapInternal(AExternal source) => new BExternal();
            """,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { public BExternal ToBExternal(AExternal source) => new BExternal(); }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(MapInternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void NullableFieldShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper? _otherMapper;
            private partial B Map(A source);
            """,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { public BExternal ToBExternal(AExternal source) => new BExternal(); }"
        );
        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.ExternalMapperMemberCannotBeNullable,
                "The used mapper member Mapper._otherMapper cannot be nullable"
            )
            .HaveAssertedAllDiagnostics()
            .HaveMapMethodBody(
                """
                var target = new global::B(MapToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void DisabledNullableShouldWork()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper;
            private partial B Map(A source);
            """,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { public BExternal ToBExternal(AExternal source) => new BExternal(); }"
        );
        TestHelper
            .GenerateMapper(source, TestHelperOptions.DisabledNullable)
            .Should()
            .HaveMapMethodBody(
                """
                if (source == null)
                    return default;
                var target = new global::B(_otherMapper.ToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void UseMapperWithDisabledAutoUserMappingsExplicitlyMarkedMethod()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper;
            private partial B Map(A source);
            """,
            TestSourceBuilderOptions.WithDisabledAutoUserMappings,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { [UserMapping(Default = true)] public BExternal ToBExternal(AExternal source) => new BExternal(); }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(_otherMapper.ToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void UseMapperWithDisabledAutoUserMappingsExplicitlyMarkedButIgnored()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper;
            private partial B Map(A source);
            """,
            TestSourceBuilderOptions.WithDisabledAutoUserMappings,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { [UserMapping(Ignore = true)] public BExternal ToBExternal(AExternal source) => new BExternal(); }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(MapToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void UseMapperWithExplicitlyIgnoredMappingMethod()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper;
            private partial B Map(A source);
            """,
            TestSourceBuilderOptions.WithDisabledAutoUserMappings,
            "record A(AExternal Value);",
            "record B(BExternal Value);",
            "record AExternal();",
            "record BExternal();",
            "class OtherMapper { [UserMapping(Ignore = true)] public BExternal ToBExternal(AExternal source) => new BExternal(); }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(MapToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void ExternalMappingDoesNotAffectOnUseMapper()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();

            private readonly ExternalMapper _externalMapper = new();

            private partial B Map(A source);

            [MapProperty("Value", "Value", Use = nameof(@_externalMapper.ExplicitMap)]
            private partial B MapOther(A source);
            """,
            "record A(int Value);",
            "record B(int Value);",
            "class OtherMapper { public int AutoMap(int source) => source + 1; }",
            "class ExternalMapper { public int ExplicitMap(int source) => source + 2; }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(_otherMapper.AutoMap(source.Value));
                return target;
                """
            )
            .HaveMethodBody(
                "MapOther",
                """
                var target = new global::B(_externalMapper.ExplicitMap(source.Value));
                return target;
                """
            );
    }

    [Theory]
    [InlineData("private readonly OtherMapper _other = new();")]
    [InlineData("private OtherMapper _other { get; } = new();")]
    public void ProjectionWithQualifiedUseMapperNoExpressionInliningShouldInvoke(string mapperMember)
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            $"""
            [UseMapper(NoExpressionInlining = true)]
            {mapperMember}
            private partial System.Linq.IQueryable<B> Map(System.Linq.IQueryable<A> q);

            [MapProperty("Value", "Value", Use = nameof(@_other.MapEnum))]
            private partial B MapObject(A source);
            """,
            "class A { public C Value { get; set; } }",
            "class B { public D Value { get; set; } }",
            "enum C { Value1 = 1, Value2 = 2 }",
            "enum D { Value1 = 10, Value2 = 20 }",
            """
            [Mapper]
            partial class OtherMapper
            {
                [MapEnum(EnumMappingStrategy.ByName)]
                public partial D MapEnum(C source);
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                #nullable disable warnings
                        return global::System.Linq.Queryable.Select(
                            q,
                            x => new global::B()
                            {
                                Value = _other.MapEnum(x.Value),
                            }
                        );
                #nullable enable warnings
                """
            );
    }

    [Fact]
    public void ProjectionWithUseMapperNoExpressionInliningShouldInvoke()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper(NoExpressionInlining = true)]
            private readonly OtherMapper _other = new();
            private partial System.Linq.IQueryable<B> Map(System.Linq.IQueryable<A> q);
            """,
            "class A { public string Value { get; set; } }",
            "class B { public string Value { get; set; } }",
            "class OtherMapper { public string MapValue(string value) => value.ToUpper(); }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                #nullable disable warnings
                        return global::System.Linq.Queryable.Select(
                            q,
                            x => new global::B()
                            {
                                Value = _other.MapValue(x.Value),
                            }
                        );
                #nullable enable warnings
                """
            );
    }
}
