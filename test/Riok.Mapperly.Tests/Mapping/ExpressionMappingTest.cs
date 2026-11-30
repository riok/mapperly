using Riok.Mapperly.Diagnostics;

namespace Riok.Mapperly.Tests.Mapping;

public class ExpressionMappingTest
{
    [Fact]
    public void TopLevelEnumByNameWithMethodNoExpressionInliningShouldInvoke()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial System.Linq.Expressions.Expression<System.Func<C, D>> Map();

            [MapperNoExpressionInlining]
            [MapEnum(EnumMappingStrategy.ByName)]
            private partial D MapEnum(C source);
            """,
            "public enum C { Value1 = 1, Value2 = 2 }",
            "public enum D { Value1 = 10, Value2 = 20 }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                #nullable disable warnings
                        return x => MapEnum(x);
                #nullable enable warnings
                """
            );
    }

    [Fact]
    public void TopLevelEnumByNameWithMapperNoExpressionInliningShouldInvoke()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial System.Linq.Expressions.Expression<System.Func<C, D>> Map();

            [MapEnum(EnumMappingStrategy.ByName)]
            private partial D MapEnum(C source);
            """,
            TestSourceBuilderOptions.Default with
            {
                NoExpressionInlining = true,
            },
            "public enum C { Value1 = 1, Value2 = 2 }",
            "public enum D { Value1 = 10, Value2 = 20 }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                #nullable disable warnings
                        return x => MapEnum(x);
                #nullable enable warnings
                """
            );
    }

    [Fact]
    public Task ClassToClass()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();
            """,
            "public class A { public string StringValue { get; set; } }",
            "public class B { public string StringValue { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ClassToClassMultipleProperties()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();
            """,
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } public char CharValue { get; set; } }",
            "public class B { public string StringValue { get; set; } public int IntValue { get; set; } public char CharValue { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ClassToClassNested()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();
            """,
            "public class A { public string StringValue { get; set; } public C OtherValue { get; set; } }",
            "public class B { public string StringValue { get; set; } public D OtherValue { get; set; } }",
            "public class C { public int IntValue { get; set; } }",
            "public class D { public int IntValue { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ClassToClassNestedMemberAttribute()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();
            [MapNestedProperties(nameof(A.Value))] private partial B MapToB(A source);
            """,
            "public class A { public C Value { get; set; } }",
            "public class B { public int Id { get; set; } }",
            "public class C { public int Id { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ClassToClassWithConfigs()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();
            [MapProperty("StringValue", "StringValue2")] private partial B MapToB(A source);
            [MapProperty("LongValue", "IntValue")] private partial D MapToD(C source);
            """,
            TestSourceBuilderOptions.AllConversions,
            "public class A { public string StringValue { get; set; } public C NestedValue { get; set; } }",
            "public class B { public string StringValue2 { get; set; } public D NestedValue { get; set; } }",
            "public class C { public long LongValue { get; set; } public E NestedValue { get; set; } }",
            "public class D { public int IntValue { get; set; } public F NestedValue { get; set; } }",
            "public class E { public short ShortValue { get; set; } }",
            "public class F { public short ShortValue { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task RecordToRecordManualFlatteningInsideList()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();

            private partial D Map(C source) => source.Value;
            """,
            "public record A(Guid Id, List<C> Values);",
            "public record B(string Id, List<D> Values);",
            "public record D(int IntValue);",
            "public record C(D Value);"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ReferenceLoopInitProperty()
    {
        // Use non-init property to avoid reference loop errors
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();
            """,
            "public class A { public C? Nested { get; set; } public int IntValue { get; set; } }",
            "public class B { public D? Nested { get; set; } public int IntValue { get; set; } }",
            "public class C { public int Value { get; set; } }",
            "public class D { public int Value { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task NestedWithCtor()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();
            """,
            "public class A { public C? Nested { get; set; } public int IntValue { get; set; } }",
            "public class B { public B(D? nested) {} public int IntValue { get; set; } }",
            "public class C { public int Value { get; set; } }",
            "public class D { public int Value { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task CtorShouldSkipUnmatchedOptionalParameters()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();
            """,
            "public class A { public string StringValue { get; } public int IntValue { get; } }",
            "public class B { public B(string stringValue, int optionalArgument = 10, int intValue = 20) {} public B(string stringValue) {} public int IntValue { set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void WithReferenceHandlingShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.Expressions.Expression<System.Func<long, int>> Map();
            """,
            TestSourceBuilderOptions.AllConversionsWithReferenceHandling
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(DiagnosticDescriptors.QueryableProjectionMappingsDoNotSupportReferenceHandling)
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public async Task TopLevelUserImplemented()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();

            private B MapA(A source) => new B(10) { Value2 = 11, Value3 = "foo bar" };
            """,
            "public class A;",
            "public class B(int value) { public int Value2 { get; set; } public string Value3 { get; set; } }"
        );

        await TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ExpressionWithStringFormat()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();

            [MapProperty("Value", "Value", StringFormat = "C")]
            private partial B MapPrivate(A source);
            """,
            "public class A { public int Value { get; set; } }",
            "public class B { public string Value { get; init; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task StaticMapper()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public static partial System.Linq.Expressions.Expression<System.Func<A, B>> CreateProjection();
            """,
            TestSourceBuilderOptions.Default with
            {
                Static = true,
            },
            "public class A { public string StringValue { get; set; } }",
            "public class B { public string StringValue { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task RecordToRecordDisabledNullableContext()
    {
        // see https://github.com/riok/mapperly/issues/1196
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();
            """,
            "public record A(string Value);",
            "public record B(string Value);"
        );

        return TestHelper.VerifyGenerator(source, TestHelperOptions.DisabledNullable);
    }

    [Fact]
    public Task RecordToRecordMemberMappingDisabledNullableContext()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();

            [MapProperty(nameof(A.Value), nameof(B.OtherValue))]
            private partial B MapPrivate(A source);
            """,
            "public record A(string Value);",
            "public record B(string OtherValue);"
        );

        return TestHelper.VerifyGenerator(source, TestHelperOptions.DisabledNullable);
    }

    [Fact]
    public Task ClassToClassMemberMappingDisabledNullableContext()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.Expressions.Expression<System.Func<A, B>> Map();

            [MapProperty(nameof(A.Value), nameof(B.OtherValue))]
            private partial B MapPrivate(A source);
            """,
            "public class A { public string Value {get; set;} }",
            "public class B { public string OtherValue {get; set;} }"
        );

        return TestHelper.VerifyGenerator(source, TestHelperOptions.DisabledNullable);
    }
}
