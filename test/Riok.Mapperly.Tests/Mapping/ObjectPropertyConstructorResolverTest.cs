using Riok.Mapperly.Diagnostics;

namespace Riok.Mapperly.Tests.Mapping;

public class ObjectPropertyConstructorResolverTest
{
    [Fact]
    public void ClassToClassWithOneMatchingCtor()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public class B { public B(string stringValue) {} { public int IntValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.StringValue);
                target.IntValue = source.IntValue;
                return target;
                """
            );
    }

    [Fact]
    public Task ClassToClassWithOneMatchingCtorAndUnmatchedSourcePropertyShouldDiagnostic()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public class B { public B(string stringValue) {} { }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void ClassToClassWithOneMatchingCtorWithMatchedOptional()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public class B { public B(string stringValue, int intValue = 10) {} }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.StringValue, source.IntValue);
                return target;
                """
            );
    }

    [Fact]
    public void ClassToClassWithOneMatchingCtorWithUnmatchedOptional()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public class B { public B(string stringValue, int intValue2 = 10) {} public int IntValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.StringValue);
                target.IntValue = source.IntValue;
                return target;
                """
            );
    }

    [Fact]
    public void ClassToClassWithOneMatchingCtorWithMatchedAndUnmatchedOptionals()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } public int IntValue3 { get; set; } }",
            "public class B { public B(string stringValue, int intValue2 = 10, int intValue = 20) {} public int IntValue3 { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.StringValue, intValue: source.IntValue);
                target.IntValue3 = source.IntValue3;
                return target;
                """
            );
    }

    [Fact]
    public void ClassToClassMultipleCtorsShouldChooseSingleMatching()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public class B { public B(string x) { } public B(string stringValue, int intvalue) { } public B(string stringValue) { } { public int IntValue { get; set; } "
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.StringValue, source.IntValue);
                return target;
                """
            );
    }

    [Fact]
    public Task ClassToClassPrivateCtorShouldDiagnostic()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public class B { private B(){} }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ClassToClassUnmatchedCtorShouldDiagnostic()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public class B { public B(string StringValue9){} public int IntValue { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ClassToClassUnmatchedAttributedCtorShouldDiagnosticAndUseAlternative()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public class B { [MapperConstructor] public B(string StringValue9){} public B(string StringValue) {} public int IntValue { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void ClassToClassMultipleCtorsShouldUseAttributed()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public class B { public B(int x) { } [MapperConstructor] public B(string stringValue) { } public B() { } public string StringValue { get; set; } public int IntValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.StringValue);
                target.IntValue = source.IntValue;
                return target;
                """
            );
    }

    [Fact]
    public void ClassToClassMultipleCtorsShouldPreferParameterless()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public class B { public B(string x) { } public B(string stringValue, int intvalue) { } public B() { } { public string StringValue { get; set; } public int IntValue { get; set; } "
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                target.StringValue = source.StringValue;
                target.IntValue = source.IntValue;
                return target;
                """
            );
    }

    [Fact]
    public void ClassToClassMultipleCtorsShouldPreferNonObsolete()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public class B { [Obsolete] public B(string stringValue, int intValue) { } public B(string stringValue) { } { public string StringValue { get; set; } public int IntValue { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.StringValue);
                target.IntValue = source.IntValue;
                return target;
                """
            );
    }

    [Fact]
    public void ClassToClassMultipleCtorsShouldPreferObsoleteWithMapperCtorAttribute()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "class B { [Obsolete, MapperConstructor] public B(string StringValue) { } public B(string stringValue, int intvalue) { } { public string StringValue { get; set; } public int IntValue { get; set; } "
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.StringValue);
                target.IntValue = source.IntValue;
                return target;
                """
            );
    }

    [Fact]
    public void ClassToClassMultipleCtorsPreferParameterizedConstructorsOptionShouldPreferMultipleCtors()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.PreferParameterizedConstructors,
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public class B { public B(string stringValue, int intvalue) { } public B( int intvalue) { } public B() { } { public string StringValue { get; set; } public int IntValue { get; set; } "
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.StringValue, source.IntValue);
                return target;
                """
            );
    }

    [Fact]
    public void RecordToRecord()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public record A(string StringValue) { public int IntValue { get; set; } }",
            "public record B(string StringValue) { public int IntValue { get; set; } "
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.StringValue);
                target.IntValue = source.IntValue;
                return target;
                """
            );
    }

    [Fact]
    public void ClassToRecord()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A { public string StringValue { get; set; } public int IntValue { get; set; } }",
            "public record B(string StringValue) { public int IntValue { get; set; } "
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.StringValue);
                target.IntValue = source.IntValue;
                return target;
                """
            );
    }

    [Fact]
    public void RecordToFlattenedRecord()
    {
        var source = TestSourceBuilder.Mapping("A", "B", "record A(C Nested);", "record B(string NestedValue);", "record C(string Value);");

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.Nested.Value);
                return target;
                """
            );
    }

    [Fact]
    public void RecordToFlattenedRecordNullablePath()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public record A(C? Nested);",
            "public record B(string NestedValue);",
            "public record C(string Value);"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.NullableSourceValueToNonNullableTargetValue,
                "Mapping the nullable source property Nested.Value of A to the target property NestedValue of B which is not nullable"
            )
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody(
                """
                var target = new global::B(
                    source.Nested?.Value ?? throw new global::System.ArgumentNullException(nameof(source.Nested.Value))
                );
                return target;
                """
            );
    }

    [Fact]
    public void RecordToFlattenedRecordNullablePathWithCustomMapping()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "private partial B Map(A source);" + "string StrConversion(string? s) => s ?? \"\";",
            "public record A(C? Nested);",
            "public record B(string NestedValue);",
            "public record C(string Value);"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(StrConversion(source.Nested?.Value));
                return target;
                """
            );
    }

    [Fact]
    public void RecordToRecordShouldNotDelegateToInexactUserMapping()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public static partial TargetWrapper MapToTargetWrapper(SourceWrapper source);

            private static Target[] CustomMapToTargetArray(ICollection<Source> sources) =>
                sources.Select(s => new Target(s.Value)).ToArray();
            """,
            TestSourceBuilderOptions.Default with
            {
                Static = true,
            },
            "public record Source(string Value);",
            "public record SourceWrapper(ICollection<Source> Values);",
            "public record Target(string Value);",
            "public record TargetWrapper(IEnumerable<Target> Values);"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMethodBody(
                "MapToTargetWrapper",
                """
                var target = new global::TargetWrapper(MapToTargetArray(source.Values));
                return target;
                """
            );
    }

    [Fact]
    public void RecordToFlattenedRecordNullablePathNoThrow()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            TestSourceBuilderOptions.Default with
            {
                ThrowOnMappingNullMismatch = false,
            },
            "public record A(C? Nested);",
            "public record B(string NestedValue);",
            "public record C(string Value);"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.NullableSourceValueToNonNullableTargetValue,
                "Mapping the nullable source property Nested.Value of A to the target property NestedValue of B which is not nullable"
            )
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.Nested?.Value ?? "");
                return target;
                """
            );
    }

    [Fact]
    public void RecordToRecordNonNullableToNullablePrimitive()
    {
        var source = TestSourceBuilder.Mapping("A", "B", "record A(int Value);", "record B(int? Value);");

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.Value);
                return target;
                """
            );
    }

    [Fact]
    public void RecordToRecordNullableToNonNullablePrimitive()
    {
        var source = TestSourceBuilder.Mapping("A", "B", "record A(int? Value);", "record B(int Value);");

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.NullableSourceValueToNonNullableTargetValue,
                "Mapping the nullable source property Value of A to the target property Value of B which is not nullable"
            )
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody(
                """
                var target = new global::B(
                    source.Value ?? throw new global::System.ArgumentNullException(nameof(source.Value))
                );
                return target;
                """
            );
    }

    [Fact]
    public void RecordToRecordNonDirectAssignmentNullHandling()
    {
        var source = TestSourceBuilder.Mapping("A", "B", "record A(int? Value);", "record B(double Value);");

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.NullableSourceValueToNonNullableTargetValue,
                "Mapping the nullable source property Value of A to the target property Value of B which is not nullable"
            )
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody(
                """
                var target = new global::B(
                    source.Value != null ? (double)source.Value.Value : throw new global::System.ArgumentNullException(nameof(source.Value.Value))
                );
                return target;
                """
            );
    }

    [Fact]
    public void RecordToRecordFlattenedNonDirectAssignmentNullHandling()
    {
        var source = TestSourceBuilder.Mapping("A", "B", "record A(C? Nested);", "record B(double NestedValue);", "record C(int Value);");

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.NullableSourceValueToNonNullableTargetValue,
                "Mapping the nullable source property Nested.Value of A to the target property NestedValue of B which is not nullable"
            )
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody(
                """
                var target = new global::B(
                    source.Nested != null ? (double)source.Nested.Value : throw new global::System.ArgumentNullException(nameof(source.Nested.Value))
                );
                return target;
                """
            );
    }

    [Fact]
    public void CanResolveToRecordConstructorWithMapPropertyAttribute()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "[MapProperty(nameof(A.Id), nameof(B.Id2))] private partial B ToRecord(A a);",
            "public class A { public string? Id { get; set; } public bool F { get; set; } }",
            "public record B(string? Id2, bool F);"
        );

        var result = TestHelper.GenerateMapper(source);
        result
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(a.Id, a.F);
                return target;
                """
            );
    }

    [Fact]
    public void CanResolveToClassConstructorWithMapPropertyAttribute()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "[MapProperty(nameof(A.Id), \"id2\")] private partial B ToRecord(A a);",
            "public class A { public string? Id { get; set; } public bool F { get; set; } }",
            "public class B { public B(string? id2, bool f) { Id2 = id2; F = f; } public string? Id2 { get; set; } public bool F { get; set; } }"
        );

        var result = TestHelper.GenerateMapper(source);
        result
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(a.Id, a.F);
                return target;
                """
            );
    }

    [Fact]
    public void CanResolveToClassPrimaryConstructor()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public class A(string? id, bool value) { public string? Id => id; public bool Value => value; }",
            "public class B(string? id, bool value) {}"
        );

        var result = TestHelper.GenerateMapper(source);
        result
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.Id, source.Value);
                return target;
                """
            );
    }

    [Fact]
    public void RecordToRecordNullableToNullableEnum()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public record A(C? EnumValue);",
            "public record B(D? EnumValue);",
            "public enum C { Value1, Value2 }",
            "public enum D { Value1, Value2 }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(
                    source.EnumValue != null ? (global::D)source.EnumValue.Value : default(global::D?)
                );
                return target;
                """
            );
    }

    [Fact]
    public void RecordToRecordNullableToNullableStruct()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "public record A(C? StructValue);",
            "public record B(D? StructValue);",
            "public struct C { public int Value { get; set; } }",
            "public struct D { public int Value { get; set; } }"
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(
                    source.StructValue != null ? MapToD(source.StructValue.Value) : default(global::D?)
                );
                return target;
                """
            );
    }

    [Fact]
    public void ClassConstructorParameterWithStringFormat()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapProperty("Value", "value", StringFormat = "C")]
            private partial B Map(A source);",
            """,
            "public class A { public int Value { get; set; } }",
            "public class B { public B(string value) {} }"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B(source.Value.ToString("C"));
                return target;
                """
            );
    }

    [Fact]
    public Task MapConstructorAndMapPropertyWithPathShouldMapPath()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapProperty("Value1", "ValueC.Value3")]
            private partial B Map(A source);
            """,
            "public class A { public int Value1 { get; set; } public C ValueC { get; set; } }",
            "public class B(int value1, C valueC) { public int Value1 { get; set; } public C ValueC { get; set; } }",
            "public class C { public int Value2 { get; set; } public int Value3 { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }
}
