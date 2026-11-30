using Riok.Mapperly.Abstractions;
using Riok.Mapperly.Diagnostics;

namespace Riok.Mapperly.Tests.Mapping;

public class ToStringTest
{
    [Fact]
    public void CustomClassToString()
    {
        var source = TestSourceBuilder.Mapping("A", "string", "class A {}");
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """return source.ToString() ?? throw new global::System.NullReferenceException("source.ToString returned null");"""
            );
    }

    [Fact]
    public void CustomClassToStringWithNoThrow()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "string",
            TestSourceBuilderOptions.Default with
            {
                ThrowOnMappingNullMismatch = false,
            },
            "class A {}"
        );
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("""return source.ToString() ?? "";""");
    }

    [Fact]
    public void CustomClassWithNonNullableToStringOverride()
    {
        var source = TestSourceBuilder.Mapping("A", "string", "class A { public override string ToString() => \"a\"; }");
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return source.ToString();");
    }

    [Fact]
    public void CustomClassToNullableString()
    {
        var source = TestSourceBuilder.Mapping("A", "string?", "class A {}");
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return source.ToString();");
    }

    [Fact]
    public void CustomClassPropertyToNullableString()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "B",
            "class A { public C Value { get; set; } }",
            "class B { public string? Value { get; set; } }",
            "class C {}"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """
                var target = new global::B();
                target.Value = source.Value.ToString();
                return target;
                """
            );
    }

    [Fact]
    public void InterfaceToString()
    {
        var source = TestSourceBuilder.Mapping("IA", "string", "interface IA {}");
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """return source.ToString() ?? throw new global::System.NullReferenceException("source.ToString returned null");"""
            );
    }

    [Fact]
    public void CustomStructToString()
    {
        var source = TestSourceBuilder.Mapping("A", "string", "struct A {}");
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """return source.ToString() ?? throw new global::System.NullReferenceException("source.ToString returned null");"""
            );
    }

    [Fact]
    public void BuiltInStructToString()
    {
        var source = TestSourceBuilder.Mapping("DateTime", "string");
        TestHelper.GenerateMapper(source).Should().HaveSingleMethodBody("return source.ToString();");
    }

    [Fact]
    public void ObjectToString()
    {
        var source = TestSourceBuilder.Mapping("object", "string");
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveSingleMethodBody(
                """return source.ToString() ?? throw new global::System.NullReferenceException("source.ToString returned null");"""
            );
    }

    [Fact]
    public void ToStringMappingDisabledShouldDiagnostic()
    {
        var source = TestSourceBuilder.Mapping(
            "A",
            "string",
            TestSourceBuilderOptions.WithDisabledMappingConversion(MappingConversionType.ToStringMethod),
            "class A {}"
        );
        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(DiagnosticDescriptors.CouldNotCreateMapping)
            .HaveAssertedAllDiagnostics();
    }
}
