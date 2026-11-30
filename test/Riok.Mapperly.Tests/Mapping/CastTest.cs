using Riok.Mapperly.Abstractions;
using Riok.Mapperly.Diagnostics;

namespace Riok.Mapperly.Tests.Mapping;

public class CastTest
{
    [Theory]
    [InlineData("decimal", "float")]
    [InlineData("int", "byte")]
    [InlineData("long", "int")]
    public void NumericExplicitCast(string from, string to)
    {
        var source = TestSourceBuilder.Mapping(from, to, TestSourceBuilderOptions.AllConversionsWithDeepCloning);
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody($"return ({to})source;");
    }

    [Theory]
    [InlineData("sbyte", "int")]
    [InlineData("byte", "int")]
    [InlineData("ushort", "int")]
    [InlineData("short", "int")]
    [InlineData("uint", "long")]
    [InlineData("int", "long")]
    [InlineData("ulong", "float")]
    [InlineData("long", "float")]
    [InlineData("float", "double")]
    [InlineData("char", "int")]
    public void NumericImplicitCast(string from, string to)
    {
        var source = TestSourceBuilder.Mapping(from, to, TestSourceBuilderOptions.WithDeepCloning);
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody($"return ({to})source;");
    }

    [Fact]
    public void OperatorExplicitClassWithImmutableTarget()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "string",
            TestSourceBuilderOptions.AllConversions,
            "class A { public static explicit operator string(A a) => \"A\"; }"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (string)source;");
    }

    [Fact]
    public void OperatorExplicitClassWithImmutableTargetDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "string",
            TestSourceBuilderOptions.AllConversionsWithDeepCloning,
            "class A { public static explicit operator string(A a) => \"A\"; }"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (string)source;");
    }

    [Fact]
    public void OperatorExplicitStructWithImmutableTarget()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "string",
            TestSourceBuilderOptions.AllConversions,
            "struct A { public static explicit operator string(A a) => \"A\"; }"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (string)source;");
    }

    [Fact]
    public void OperatorExplicitStructWithImmutableTargetDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "string",
            TestSourceBuilderOptions.AllConversionsWithDeepCloning,
            "struct A { public static explicit operator string(A a) => \"A\"; }"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (string)source;");
    }

    [Fact]
    public void OperatorExplicitClassWithImmutableSource()
    {
        var source = TestSourceBuilder.Mapping(
            "string",
            "A",
            TestSourceBuilderOptions.AllConversions,
            "class A { public static explicit operator A(string s) => new(); }"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::A)source;");
    }

    [Fact]
    public void OperatorExplicitClassWithImmutableSourceDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "string",
            "A",
            TestSourceBuilderOptions.AllConversionsWithDeepCloning,
            "class A { public static explicit operator A(string s) => new(); }"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::A)source;");
    }

    [Fact]
    public void OperatorExplicitStructWithImmutableSource()
    {
        var source = TestSourceBuilder.Mapping(
            "string",
            "A",
            TestSourceBuilderOptions.AllConversions,
            "struct A { public static explicit operator A(string s) => new(); }"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::A)source;");
    }

    [Fact]
    public void OperatorExplicitStructWithImmutableSourceDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "string",
            "A",
            TestSourceBuilderOptions.AllConversionsWithDeepCloning,
            "struct A { public static explicit operator A(string s) => new(); }"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::A)source;");
    }

    [Fact]
    public void OperatorExplicitClassWithClassTarget()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public static explicit operator B(A a) => new(); }",
            "class B {}"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::B)source;");
    }

    [Fact]
    public void OperatorExplicitClassWithClassTargetDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversionsWithDeepCloning,
            "class A { public static explicit operator B(A a) => new(); }",
            "class B {}"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                return target;
                """
            );
    }

    [Fact]
    public void OperatorExplicitStructWithMutableStructTarget()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "struct A { public static explicit operator B(A a) => new(); }",
            "struct B {}"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::B)source;");
    }

    [Fact]
    public void OperatorExplicitStructWithMutableStructTargetDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversionsWithDeepCloning,
            """
            struct A
            {
                public string Value { get; set; }
                public static explicit operator B(A a) => new();
            }
            """,
            "struct B { public string Value { get; set; } }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                target.Value = source.Value;
                return target;
                """
            );
    }

    [Fact]
    public void OperatorExplicitStructWithUnmanagedStructTargetDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversionsWithDeepCloning,
            "struct A { public static explicit operator B(A a) => new(); }",
            "struct B {}"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::B)source;");
    }

    [Fact]
    public void OperatorImplicitClassWithImmutableTarget()
    {
        var source = TestSourceBuilder.Mapping("A", "string", "class A { public static implicit operator string(A a) => \"A\"; }");
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (string)source;");
    }

    [Fact]
    public void OperatorImplicitClassWithImmutableTargetDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "string",
            TestSourceBuilderOptions.WithDeepCloning,
            "class A { public static implicit operator string(A a) => \"A\"; }"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (string)source;");
    }

    [Fact]
    public void OperatorImplicitStructWithImmutableTarget()
    {
        var source = TestSourceBuilder.Mapping("A", "string", "struct A { public static implicit operator string(A a) => \"A\"; }");
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (string)source;");
    }

    [Fact]
    public void OperatorImplicitStructWithImmutableTargetDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "string",
            TestSourceBuilderOptions.WithDeepCloning,
            "struct A { public static implicit operator string(A a) => \"A\"; }"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (string)source;");
    }

    [Fact]
    public void OperatorImplicitClassWithImmutableSource()
    {
        var source = TestSourceBuilder.Mapping("string", "A", "class A { public static implicit operator A(string s) => new(); }");
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::A)source;");
    }

    [Fact]
    public void OperatorImplicitClassWithImmutableSourceDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "string",
            "A",
            TestSourceBuilderOptions.WithDeepCloning,
            "class A { public static implicit operator A(string s) => new(); }"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::A)source;");
    }

    [Fact]
    public void OperatorImplicitStructWithImmutableSource()
    {
        var source = TestSourceBuilder.Mapping("string", "A", "struct A { public static implicit operator A(string s) => new(); }");
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::A)source;");
    }

    [Fact]
    public void OperatorImplicitStructWithImmutableSourceDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "string",
            "A",
            TestSourceBuilderOptions.WithDeepCloning,
            "struct A { public static implicit operator A(string s) => new(); }"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::A)source;");
    }

    [Fact]
    public void OperatorImplicitClassWithClassTarget()
    {
        var source = TestSourceBuilder.Mapping("A", "B", "class A { public static implicit operator B(A a) => new(); }", "class B {}");
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::B)source;");
    }

    [Fact]
    public void OperatorImplicitClassWithClassTargetDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.WithDeepCloning,
            "class A { public static implicit operator B(A a) => new(); }",
            "class B {}"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                return target;
                """
            );
    }

    [Fact]
    public void OperatorImplicitStructWithMutableStructTarget()
    {
        var source = TestSourceBuilder.Mapping("A", "B", "struct A { public static implicit operator B(A a) => new(); }", "struct B {}");
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::B)source;");
    }

    [Fact]
    public void OperatorImplicitStructWithMutableStructTargetDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.WithDeepCloning,
            """
            struct A
            {
                public string Value { get; set; }
                public static implicit operator B(A a) => new();
            }
            """,
            "struct B { public string Value { get; set; } }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                target.Value = source.Value;
                return target;
                """
            );
    }

    [Fact]
    public void OperatorImplicitStructWithUnmanagedStructTargetDeepCloning()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.WithDeepCloning,
            "struct A { public static implicit operator B(A a) => new(); }",
            "struct B {}"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (global::B)source;");
    }

    [Fact]
    public void ImplicitCastMappingDisabledShouldDiagnostic()
    {
        var source = TestSourceBuilder.Mapping(
            "byte",
            "int",
            TestSourceBuilderOptions.WithDisabledMappingConversion(MappingConversionType.ImplicitCast)
        );
        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(DiagnosticDescriptors.CouldNotCreateMapping)
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public void ExplicitCastMappingDisabledShouldDiagnostic()
    {
        var source = TestSourceBuilder.Mapping(
            "int",
            "byte",
            TestSourceBuilderOptions.WithDisabledMappingConversion(MappingConversionType.ExplicitCast)
        );
        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(DiagnosticDescriptors.CouldNotCreateMapping)
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public void ExplicitCastMappingDisabledByDefaultShouldDiagnostic()
    {
        var source = TestSourceBuilder.Mapping("int", "byte");
        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(DiagnosticDescriptors.CouldNotCreateMapping)
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public void FromObjectExplicitCastShouldBeIgnoredAndDiagnostic()
    {
        var source = TestSourceBuilder.Mapping("object", "byte");
        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(DiagnosticDescriptors.CouldNotCreateMapping)
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public void NullableSourceWithMultipleUserDefinedEqualityOperatorsShouldCastNullLiteral()
    {
        // https://github.com/riok/mapperly/issues/2316
        // the null check needs an explicit cast of the null literal,
        // otherwise the user defined equality operators lead to an ambiguous operator resolution (CS9342).
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string? PromoCode { get; set; } }",
            """
            class Code
            {
                public string Value { get; set; } = string.Empty;
                public static bool operator ==(Code? a, Code? b) => Equals(a, b);
                public static bool operator !=(Code? a, Code? b) => !Equals(a, b);
                public static bool operator ==(Code? a, string? b) => a?.Value == b;
                public static bool operator !=(Code? a, string? b) => a?.Value != b;
                public static explicit operator string(Code c) => c.Value;
                public override bool Equals(object? o) => o is Code c && c.Value == Value;
                public override int GetHashCode() => Value.GetHashCode();
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                if (source.PromoCode != (global::Code?)null)
                {
                    target.PromoCode = (string)source.PromoCode;
                }
                else
                {
                    target.PromoCode = null;
                }
                return target;
                """
            );
    }

    [Fact]
    public Task NullableSourceWithMultipleUserDefinedEqualityOperatorsShouldCastNullLiteralInProjection()
    {
        // https://github.com/riok/mapperly/issues/2316
        // the cast also needs to be emitted for queryable projection expressions.
        var source = TestSourceBuilder.Mapping(
            "System.Linq.IQueryable<A>",
            "System.Linq.IQueryable<B>",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string? PromoCode { get; set; } }",
            """
            class Code
            {
                public string Value { get; set; } = string.Empty;
                public static bool operator ==(Code? a, Code? b) => Equals(a, b);
                public static bool operator !=(Code? a, Code? b) => !Equals(a, b);
                public static bool operator ==(Code? a, string? b) => a?.Value == b;
                public static bool operator !=(Code? a, string? b) => a?.Value != b;
                public static explicit operator string(Code c) => c.Value;
                public override bool Equals(object? o) => o is Code c && c.Value == Value;
                public override int GetHashCode() => Value.GetHashCode();
            }
            """
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void NullableSourceWithInheritedEqualityOperatorsShouldCastNullLiteral()
    {
        // https://github.com/riok/mapperly/issues/2316
        // the ambiguous equality operators may be declared on a base type.
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string? PromoCode { get; set; } }",
            """
            abstract class ValueObject
            {
                public static bool operator ==(ValueObject? a, ValueObject? b) => Equals(a, b);
                public static bool operator !=(ValueObject? a, ValueObject? b) => !Equals(a, b);
                public static bool operator ==(ValueObject? a, string? b) => a?.ToString() == b;
                public static bool operator !=(ValueObject? a, string? b) => a?.ToString() != b;
                public override bool Equals(object? o) => ReferenceEquals(this, o);
                public override int GetHashCode() => 0;
            }
            """,
            """
            class Code : ValueObject
            {
                public string Value { get; set; } = string.Empty;
                public static explicit operator string(Code c) => c.Value;
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                if (source.PromoCode != (global::Code?)null)
                {
                    target.PromoCode = (string)source.PromoCode;
                }
                else
                {
                    target.PromoCode = null;
                }
                return target;
                """
            );
    }

    [Fact]
    public void NullableMemberWithNullAcceptingOperatorShouldNotGuard()
    {
        // https://github.com/riok/mapperly/issues/2317
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string? PromoCode { get; set; } }",
            """
            class Code
            {
                public string Value { get; set; } = string.Empty;
                public static explicit operator string?(Code? c) => c?.Value;
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                target.PromoCode = (string?)source.PromoCode;
                return target;
                """
            );
    }

    [Fact]
    public void NullableMemberWithNonNullOperatorShouldStillGuard()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string? PromoCode { get; set; } }",
            """
            class Code
            {
                public string Value { get; set; } = string.Empty;
                public static explicit operator string(Code c) => c.Value;
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                if (source.PromoCode != null)
                {
                    target.PromoCode = (string)source.PromoCode;
                }
                else
                {
                    target.PromoCode = null;
                }
                return target;
                """
            );
    }

    [Fact]
    public void NullableMemberWithDisallowNullOperatorShouldStillGuard()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string? PromoCode { get; set; } }",
            """
            class Code
            {
                public string Value { get; set; } = string.Empty;
                public static explicit operator string?([System.Diagnostics.CodeAnalysis.DisallowNull] Code? c) => c?.Value;
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                if (source.PromoCode != null)
                {
                    target.PromoCode = (string?)source.PromoCode;
                }
                else
                {
                    target.PromoCode = null;
                }
                return target;
                """
            );
    }

    [Fact]
    public void NonNullableSourceToNullableTargetWithNullableReturningOperatorShouldCastToNullable()
    {
        var source = TestSourceBuilder.Mapping(
            "Code",
            "string?",
            TestSourceBuilderOptions.AllConversions,
            """
            class Code
            {
                public string? Value { get; set; }
                public static explicit operator string?(Code c) => c.Value;
            }
            """
        );

        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (string?)source;");
    }

    [Fact]
    public void NullableMemberWithDisallowNullImplicitOperatorShouldStillGuard()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string? PromoCode { get; set; } }",
            """
            class Code
            {
                public string Value { get; set; } = string.Empty;
                public static implicit operator string?([System.Diagnostics.CodeAnalysis.DisallowNull] Code? c) => c?.Value;
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                if (source.PromoCode != null)
                {
                    target.PromoCode = (string?)source.PromoCode;
                }
                else
                {
                    target.PromoCode = null;
                }
                return target;
                """
            );
    }

    [Fact]
    public void NullableMemberWithAllowNullOperatorShouldNotGuard()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string? PromoCode { get; set; } }",
            """
            class Code
            {
                public string Value { get; set; } = string.Empty;
                public static explicit operator string?([System.Diagnostics.CodeAnalysis.AllowNull] Code c) => c?.Value;
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                target.PromoCode = (string?)source.PromoCode;
                return target;
                """
            );
    }

    [Fact]
    public void NullableValueTypeMemberWithNullAcceptingOperatorShouldNotGuard()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string? PromoCode { get; set; } }",
            """
            struct Code
            {
                public string Value { get; set; }
                public static explicit operator string?(Code? c) => c?.Value;
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                target.PromoCode = (string?)source.PromoCode;
                return target;
                """
            );
    }

    [Fact]
    public void NullableSourceWithNullAcceptingOperatorTopLevelShouldNotGuard()
    {
        var source = TestSourceBuilder.Mapping(
            "Code?",
            "string?",
            TestSourceBuilderOptions.AllConversions,
            """
            class Code
            {
                public string Value { get; set; } = string.Empty;
                public static explicit operator string?(Code? c) => c?.Value;
            }
            """
        );

        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (string?)source;");
    }

    [Fact]
    public void NullableSourceWithHigherPriorityMappingAndNullAcceptingOperatorShouldNotUseCast()
    {
        // A null-accepting conversion operator must not override a higher-priority conversion (Parse)
        // for a nullable source. https://github.com/riok/mapperly/issues/2317
        var source = TestSourceBuilder.Mapping(
            "string?",
            "Target",
            TestSourceBuilderOptions.AllConversions,
            """
            class Target
            {
                public static Target Parse(string s) => new();
                public static explicit operator Target(string? s) => new();
            }
            """
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveSingleMethodBody(
                "return source == null ? throw new global::System.ArgumentNullException(nameof(source)) : global::Target.Parse(source);"
            );
    }

    [Fact]
    public Task NullableNestedMemberWithNullAcceptingOperatorShouldNotGuard()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapProperty("Nested.Code", "Code")]
            private partial B Map(A source);
            """,
            TestSourceBuilderOptions.AllConversions,
            "class A { public Nested? Nested { get; set; } }",
            "class B { public string? Code { get; set; } }",
            "class Nested { public Code? Code { get; set; } }",
            """
            class Code
            {
                public string Value { get; set; } = string.Empty;
                public static explicit operator string?(Code? c) => c?.Value;
            }
            """
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void NullableMemberWithNullAcceptingImplicitOperatorShouldNotGuard()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string? PromoCode { get; set; } }",
            """
            class Code
            {
                public string Value { get; set; } = string.Empty;
                public static implicit operator string?(Code? c) => c?.Value;
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                target.PromoCode = (string?)source.PromoCode;
                return target;
                """
            );
    }

    [Fact]
    public void NullableMemberToNonNullableTargetWithNullableReturningNullAcceptingOperatorShouldStillGuard()
    {
        // https://github.com/riok/mapperly/issues/2317
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string PromoCode { get; set; } }",
            """
            class Code
            {
                public string Value { get; set; } = string.Empty;
                public static explicit operator string?(Code? c) => c?.Value;
            }
            """
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.NullableSourceValueToNonNullableTargetValue,
                "Mapping the nullable source property PromoCode of A to the target property PromoCode of B which is not nullable"
            )
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                if (source.PromoCode != null)
                {
                    target.PromoCode = (string?)source.PromoCode;
                }
                return target;
                """
            );
    }

    [Theory]
    [InlineData("implicit")]
    [InlineData("explicit")]
    public void NullableMemberToNonNullableTargetWithNonNullReturningNullAcceptingOperatorShouldNotGuard(string conversion)
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string PromoCode { get; set; } }",
            $$"""
            class Code
            {
                public string Value { get; set; } = string.Empty;
                public static {{conversion}} operator string(Code? c) => c?.Value ?? string.Empty;
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                target.PromoCode = (string)source.PromoCode;
                return target;
                """
            );
    }

    [Fact]
    public void NullableSourceWithNotNullReturningOperatorShouldUseOperatorForNull()
    {
        var source = TestSourceBuilder.Mapping(
            "Code?",
            "string",
            TestSourceBuilderOptions.AllConversions,
            """
            class Code
            {
                [return: System.Diagnostics.CodeAnalysis.NotNull]
                public static explicit operator string?(Code? c) => c is null ? "missing" : "found";
            }
            """
        );

        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return (string)source;");
    }

    [Fact]
    public void NullableValueTypeMemberWithNonNullOperatorShouldStillGuard()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.AllConversions,
            "class A { public Code? PromoCode { get; set; } }",
            "class B { public string? PromoCode { get; set; } }",
            """
            struct Code
            {
                public string Value { get; set; }
                public static explicit operator string(Code c) => c.Value;
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                if (source.PromoCode != null)
                {
                    target.PromoCode = (string)source.PromoCode.Value;
                }
                else
                {
                    target.PromoCode = null;
                }
                return target;
                """
            );
    }
}
