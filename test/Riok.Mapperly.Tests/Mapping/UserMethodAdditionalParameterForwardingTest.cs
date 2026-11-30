using Riok.Mapperly.Diagnostics;

namespace Riok.Mapperly.Tests.Mapping;

public class UserMethodAdditionalParameterForwardingTest
{
    [Fact]
    public void MapValueUseMethodWithAdditionalParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapValue("IntValue", Use = nameof(GetValue))]
            private partial B Map(A src, int ctx);
            private int GetValue(int ctx) => ctx * 2;
            """,
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } public int IntValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.StringValue = src.StringValue;
                target.IntValue = GetValue(ctx);
                return target;
                """
            );
    }

    [Fact]
    public void MapValueUseMethodWithMultipleAdditionalParameters()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapValue("IntValue", Use = nameof(Combine))]
            private partial B Map(A src, int first, int second);
            private int Combine(int first, int second) => first + second;
            """,
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } public int IntValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.StringValue = src.StringValue;
                target.IntValue = Combine(first, second);
                return target;
                """
            );
    }

    [Fact]
    public void MapValueUseMethodWithZeroParamsWorks()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapValue("IntValue", Use = nameof(GetDefault))]
            private partial B Map(A src);
            private int GetDefault() => 42;
            """,
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } public int IntValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.StringValue = src.StringValue;
                target.IntValue = GetDefault();
                return target;
                """
            );
    }

    [Fact]
    public void NestedMappingWithAdditionalParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial B Map(A src, int ctx);
            private partial BNested MapNested(ANested src, int ctx);
            """,
            """
            class A { public ANested Nested { get; set; } }
            class B { public BNested Nested { get; set; } }
            class ANested { public int ValueA { get; set; } }
            class BNested { public int ValueA { get; set; } public int Ctx { get; set; } }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.Nested = MapNested(src.Nested, ctx);
                return target;
                """
            );
    }

    [Fact]
    public void NestedMappingWithUserImplementedMethodAndAdditionalParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial B Map(A src, int ctx);
            private BNested MapNested(ANested src, int ctx) => new BNested { ValueA = src.ValueA, Ctx = ctx };
            """,
            """
            class A { public ANested Nested { get; set; } }
            class B { public BNested Nested { get; set; } }
            class ANested { public int ValueA { get; set; } }
            class BNested { public int ValueA { get; set; } public int Ctx { get; set; } }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.Nested = MapNested(src.Nested, ctx);
                return target;
                """
            );
    }

    [Fact]
    public void NestedMappingFallsBackToParameterlessWhenNoMatchingUserMethod()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial B Map(A src, int ctx);
            """,
            """
            class A { public ANested Nested { get; set; } }
            class B { public BNested Nested { get; set; } }
            class ANested { public int ValueA { get; set; } }
            class BNested { public int ValueA { get; set; } }
            """
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.Nested = MapToBNested(src.Nested);
                return target;
                """
            )
            .HaveDiagnostic(DiagnosticDescriptors.AdditionalParameterNotMapped)
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public void ParameterUsedByBothPropertyAndNestedMapping()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapValue("CtxValue", Use = nameof(GetCtx))]
            private partial B Map(A src, int ctx);
            private int GetCtx(int ctx) => ctx;
            private partial BNested MapNested(ANested src, int ctx);
            """,
            """
            class A { public ANested Nested { get; set; } }
            class B { public BNested Nested { get; set; } public int CtxValue { get; set; } }
            class ANested { public int ValueA { get; set; } }
            class BNested { public int ValueA { get; set; } public int Ctx { get; set; } }
            """
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.Nested = MapNested(src.Nested, ctx);
                target.CtxValue = GetCtx(ctx);
                return target;
                """
            )
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public void MapValueUseMethodWithUnsatisfiableParametersShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapValue("IntValue", Use = nameof(GetValue))]
            private partial B Map(A src);
            private int GetValue(int ctx) => ctx * 2;
            """,
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } public int IntValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.MapValueMethodParametersUnsatisfied,
                "The method GetValue referenced by MapValue has parameters that cannot be matched from the mapping's additional parameters"
            )
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public void MapPropertyUseWithAdditionalParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapProperty(nameof(A.Value), nameof(B.Result), Use = nameof(Transform))]
            private partial B Map(A src, int multiplier);
            private partial int Transform(int value, int multiplier);
            """,
            "class A { public int Value { get; set; } }",
            "class B { public int Result { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.Result = Transform(src.Value, multiplier);
                return target;
                """
            );
    }

    [Fact]
    public void MapPropertyUseWithMultipleAdditionalParameters()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapProperty(nameof(A.Value), nameof(B.Result), Use = nameof(Transform))]
            private partial B Map(A src, int multiplier, int offset);
            private partial int Transform(int value, int multiplier, int offset);
            """,
            "class A { public int Value { get; set; } }",
            "class B { public int Result { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.Result = Transform(src.Value, multiplier, offset);
                return target;
                """
            );
    }

    [Fact]
    public void MapPropertyUseWithUnsatisfiableParametersShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapProperty(nameof(A.Value), nameof(B.Result), Use = nameof(Transform))]
            private partial B Map(A src);
            private partial int Transform(int value, int multiplier);
            """,
            "class A { public int Value { get; set; } }",
            "class B { public int Result { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.NamedMappingParametersUnsatisfied,
                "The named mapping Transform has additional parameters that cannot be matched from the caller's scope"
            )
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public void ExistingTargetWithAdditionalParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            partial void Update(A src, [MappingTarget] B target, int ctx);
            """,
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } public int Ctx { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMethodBody(
                "Update",
                """
                target.StringValue = src.StringValue;
                target.Ctx = ctx;
                """
            );
    }

    [Fact]
    public void ExistingTargetWithNestedMappingForwarding()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            partial void Update(A src, [MappingTarget] B target, int ctx);
            private partial BNested MapNested(ANested src, int ctx);
            """,
            """
            class A { public ANested Nested { get; set; } }
            class B { public BNested Nested { get; set; } }
            class ANested { public int ValueA { get; set; } }
            class BNested { public int ValueA { get; set; } public int Ctx { get; set; } }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMethodBody(
                "Update",
                """
                target.Nested = MapNested(src.Nested, ctx);
                """
            );
    }

    [Fact]
    public void ExistingTargetWithMapValueUse()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapValue("IntValue", Use = nameof(GetValue))]
            partial void Update(A src, [MappingTarget] B target, int ctx);
            private int GetValue(int ctx) => ctx * 2;
            """,
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } public int IntValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMethodBody(
                "Update",
                """
                target.StringValue = src.StringValue;
                target.IntValue = GetValue(ctx);
                """
            );
    }

    [Fact]
    public void MultipleUseMethodsConsumingSameParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapValue("IntValue", Use = nameof(GetDouble))]
            [MapValue("OtherValue", Use = nameof(GetTriple))]
            private partial B Map(A src, int ctx);
            private int GetDouble(int ctx) => ctx * 2;
            private int GetTriple(int ctx) => ctx * 3;
            """,
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } public int IntValue { get; set; } public int OtherValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.StringValue = src.StringValue;
                target.IntValue = GetDouble(ctx);
                target.OtherValue = GetTriple(ctx);
                return target;
                """
            );
    }

    [Fact]
    public void ParameterMappedToPropertyAndConsumedByNestedMapping()
    {
        // The parameter 'ctx' is mapped to the target property B.Ctx directly by name,
        // AND also forwarded to a nested mapping method MapNested.
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial B Map(A src, int ctx);
            private partial BNested MapNested(ANested src, int ctx);
            """,
            """
            class A { public ANested Nested { get; set; } }
            class B { public BNested Nested { get; set; } public int Ctx { get; set; } }
            class ANested { public int ValueA { get; set; } }
            class BNested { public int ValueA { get; set; } public int Ctx { get; set; } }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.Nested = MapNested(src.Nested, ctx);
                target.Ctx = ctx;
                return target;
                """
            );
    }

    [Fact]
    public void ReferenceHandlingWithAdditionalParameters()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "private partial B Map(A src, int ctx);",
            TestSourceBuilderOptions.WithReferenceHandling,
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } public int Ctx { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var refHandler = new global::Riok.Mapperly.Abstractions.ReferenceHandling.PreserveReferenceHandler();
                if (refHandler.TryGetReference<global::A, global::B>(src, out var existingTargetReference))
                    return existingTargetReference;
                var target = new global::B();
                refHandler.SetReference<global::A, global::B>(src, target);
                target.StringValue = src.StringValue;
                target.Ctx = ctx;
                return target;
                """
            );
    }

    [Fact]
    public void DeepNestingForwardsParametersThroughMultipleLevels()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial C Map(A src, int ctx);
            private partial CInner MapInner(AInner src, int ctx);
            private partial CDeep MapDeep(ADeep src, int ctx);
            """,
            """
            class A { public AInner Inner { get; set; } }
            class C { public CInner Inner { get; set; } }
            class AInner { public ADeep Deep { get; set; } }
            class CInner { public CDeep Deep { get; set; } public int Ctx { get; set; } }
            class ADeep { public int Value { get; set; } }
            class CDeep { public int Value { get; set; } public int Ctx { get; set; } }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::C();
                target.Inner = MapInner(src.Inner, ctx);
                return target;
                """
            )
            .HaveMethodBody(
                "MapInner",
                """
                var target = new global::CInner();
                target.Deep = MapDeep(src.Deep, ctx);
                target.Ctx = ctx;
                return target;
                """
            )
            .HaveMethodBody(
                "MapDeep",
                """
                var target = new global::CDeep();
                target.Value = src.Value;
                target.Ctx = ctx;
                return target;
                """
            );
    }

    [Fact]
    public void MapPropertyFromSourceUseWithAdditionalParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapPropertyFromSource(nameof(B.IsLiked), Use = nameof(GetIsLiked))]
            private partial B Map(A src, int currentUserId);
            private static bool GetIsLiked(A record, int currentUserId) => record.Likes.Any(l => l.UserId == currentUserId);
            """,
            """
            class A { public List<Like> Likes { get; set; } }
            class B { public bool IsLiked { get; set; } }
            class Like { public int UserId { get; set; } }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.IsLiked = GetIsLiked(src, currentUserId);
                return target;
                """
            );
    }

    [Fact]
    public void MapValueUseMethodWithVerbatimIdentifierParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapValue("IntValue", Use = nameof(GetValue))]
            private partial B Map(A src, int @class);
            private int GetValue(int @class) => @class * 2;
            """,
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } public int IntValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.StringValue = src.StringValue;
                target.IntValue = GetValue(@class);
                return target;
                """
            );
    }

    [Fact]
    public void UnusedParameterWithNoConsumerShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "private partial B Map(A src, int unusedParam);",
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.AdditionalParameterNotMapped,
                "The additional mapping method parameter unusedParam of the method Map is not mapped"
            )
            .HaveAssertedAllDiagnostics()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.StringValue = src.StringValue;
                return target;
                """
            );
    }

    [Fact]
    public void MapPropertyFromSourceUseWithUnsatisfiableParametersShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapPropertyFromSource(nameof(B.IsLiked), Use = nameof(GetIsLiked))]
            private partial B Map(A src);
            private static bool GetIsLiked(A record, int currentUserId) => record.Likes.Any(l => l.UserId == currentUserId);
            """,
            """
            class A { public List<Like> Likes { get; set; } }
            class B { public bool IsLiked { get; set; } }
            class Like { public int UserId { get; set; } }
            """
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(DiagnosticDescriptors.NamedMappingParametersUnsatisfied)
            .HaveDiagnostic(DiagnosticDescriptors.CouldNotMapMember)
            .HaveDiagnostic(DiagnosticDescriptors.SourceMemberNotMapped)
            .HaveDiagnostic(DiagnosticDescriptors.SourceMemberNotFound)
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public void MapValueUseMethodWithPartiallyMatchingParamsShouldDiagnostic()
    {
        // Method has two params (first, second) but scope only has one (first) — should fail
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapValue("IntValue", Use = nameof(Combine))]
            private partial B Map(A src, int first);
            private int Combine(int first, int second) => first + second;
            """,
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } public int IntValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.MapValueMethodParametersUnsatisfied,
                "The method Combine referenced by MapValue has parameters that cannot be matched from the mapping's additional parameters"
            )
            .HaveDiagnostic(
                DiagnosticDescriptors.AdditionalParameterNotMapped,
                "The additional mapping method parameter first of the method Map is not mapped"
            )
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public void NestedMappingWithMultipleAdditionalParameters()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial B Map(A src, int ctx, string label);
            private partial BNested MapNested(ANested src, int ctx, string label);
            """,
            """
            class A { public ANested Nested { get; set; } }
            class B { public BNested Nested { get; set; } }
            class ANested { public int ValueA { get; set; } }
            class BNested { public int ValueA { get; set; } public int Ctx { get; set; } public string Label { get; set; } }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.Nested = MapNested(src.Nested, ctx, label);
                return target;
                """
            );
    }

    [Fact]
    public void ExistingTargetWithMapPropertyUse()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapProperty(nameof(A.Value), nameof(B.Result), Use = nameof(Transform))]
            partial void Update(A src, [MappingTarget] B target, int multiplier);
            private partial int Transform(int value, int multiplier);
            """,
            "class A { public int Value { get; set; } }",
            "class B { public int Result { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMethodBody(
                "Update",
                """
                target.Result = Transform(src.Value, multiplier);
                """
            );
    }

    [Fact]
    public void MultipleUnusedParametersShouldEmitMultipleDiagnostics()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "private partial B Map(A src, int unused1, string unused2);",
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostics(
                DiagnosticDescriptors.AdditionalParameterNotMapped,
                "The additional mapping method parameter unused1 of the method Map is not mapped",
                "The additional mapping method parameter unused2 of the method Map is not mapped"
            )
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public void InitOnlyPropertyMappedFromAdditionalParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "private partial B Map(A src, int ctx);",
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } public int Ctx { get; init; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B()
                {
                    Ctx = ctx,
                };
                target.StringValue = src.StringValue;
                return target;
                """
            );
    }

    [Fact]
    public void ConstructorParameterMappedFromAdditionalParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "private partial B Map(A src, int ctx);",
            "class A { public string StringValue { get; set; } }",
            "class B { public B(int ctx) { Ctx = ctx; } public string StringValue { get; set; } public int Ctx { get; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(ctx);
                target.StringValue = src.StringValue;
                return target;
                """
            );
    }

    [Fact]
    public void CollectionMappingWithUserDefinedElementMapping()
    {
        // The auto-generated collection wrapper does not forward additional params directly.
        // The user-defined MapItem is used as the element mapping within the wrapper.
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial B Map(A src, int ctx);
            private partial BItem MapItem(AItem src, int ctx);
            """,
            """
            class A { public List<AItem> Items { get; set; } }
            class B { public List<BItem> Items { get; set; } }
            class AItem { public int Value { get; set; } }
            class BItem { public int Value { get; set; } public int Ctx { get; set; } }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.Items = MapToListOfBItem(src.Items);
                return target;
                """
            )
            .HaveMethodBody(
                "MapItem",
                """
                var target = new global::BItem();
                target.Value = src.Value;
                target.Ctx = ctx;
                return target;
                """
            );
    }

    [Fact]
    public void CollectionMappingWithUserImplementedElementMapping()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial B Map(A src, int ctx);
            private BItem MapItem(AItem src, int ctx) => new BItem { Value = src.Value, Ctx = ctx };
            """,
            """
            class A { public List<AItem> Items { get; set; } }
            class B { public List<BItem> Items { get; set; } }
            class AItem { public int Value { get; set; } }
            class BItem { public int Value { get; set; } public int Ctx { get; set; } }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.Items = MapToListOfBItem(src.Items);
                return target;
                """
            );
    }

    [Fact]
    public void ExternalMapperMethodWithAdditionalParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [UseMapper]
            private readonly OtherMapper _otherMapper = new();

            [MapProperty(nameof(A.Value), nameof(B.Result), Use = nameof(@_otherMapper.Transform))]
            private partial B Map(A src, int multiplier);
            """,
            "class A { public int Value { get; set; } }",
            "class B { public int Result { get; set; } }",
            "class OtherMapper { public int Transform(int value, int multiplier) => value * multiplier; }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.Result = _otherMapper.Transform(src.Value, multiplier);
                return target;
                """
            );
    }

    [Fact]
    public void ExternalStaticMapperMethodWithAdditionalParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapProperty(nameof(A.Value), nameof(B.Result), Use = nameof(@OtherMapper.Transform))]
            private partial B Map(A src, int multiplier);
            """,
            "class A { public int Value { get; set; } }",
            "class B { public int Result { get; set; } }",
            "static class OtherMapper { public static int Transform(int value, int multiplier) => value * multiplier; }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B();
                target.Result = global::OtherMapper.Transform(src.Value, multiplier);
                return target;
                """
            );
    }

    [Fact]
    public void DuplicateAdditionalParameterNamesCaseInsensitiveShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial B Map(A src, int UserId, int userId);
            """,
            "class A { public string StringValue { get; set; } }",
            "class B { public string StringValue { get; set; } public int UserId { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.DuplicateAdditionalParameterCaseInsensitive,
                "The additional parameters UserId, userId have names that differ only in casing, only the first one is used"
            )
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public Task AdditionalParameterShouldNotLeakIntoNestedAutoGeneratedMapping()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapperIgnoreSource(nameof(A.Id))]
            private partial B Map(A src, int id);
            """,
            """
            class A
            {
                public int Id { get; set; }
                public string Name { get; set; }
                public ANested Nested { get; set; }
            }
            class B
            {
                public int Id { get; set; }
                public string Name { get; set; }
                public BNested Nested { get; set; }
            }
            class ANested
            {
                public int Id { get; set; }
                public string Value { get; set; }
            }
            class BNested
            {
                public int Id { get; set; }
                public string Value { get; set; }
            }
            """
        );

        return TestHelper.VerifyGenerator(source);
    }
}
