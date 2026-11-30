using Riok.Mapperly.Diagnostics;

namespace Riok.Mapperly.Tests.Mapping;

public class GenericDerivedTypeTest
{
    [Fact]
    public void GenericWithDerivedTypes()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial TTarget Map<TTarget>(object? source);

            [MapDerivedType<A, B>]
            [MapDerivedType<C, D>]
            private partial BaseDto MapDerivedTypes(Base source);
            """,
            "public class Base {}",
            "public class BaseDto {}",
            "public class A : Base {}",
            "public class B : BaseDto {}",
            "public class C : Base {}",
            "public class D : BaseDto {}"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::Base x when typeof(global::BaseDto).IsAssignableFrom(typeof(TTarget)) => (TTarget)(object)MapDerivedTypes(x),
                    null => throw new global::System.ArgumentNullException(nameof(source)),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(TTarget)} as there is no known type mapping", nameof(source)),
                };
                """
            );
    }

    [Fact]
    public void GenericWithDerivedTypesOnSameMethod()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapDerivedType<A, B>]
            [MapDerivedType<C, D>]
            public partial TTarget Map<TTarget>(object source);
            """,
            "public class A {}",
            "public class B {}",
            "public class C {}",
            "public class D {}"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::A x when typeof(TTarget).IsAssignableFrom(typeof(global::B)) => (TTarget)(object)MapToB(x),
                    global::C x when typeof(TTarget).IsAssignableFrom(typeof(global::D)) => (TTarget)(object)MapToD(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(TTarget)} as there is no known type mapping", nameof(source)),
                };
                """
            );
    }

    [Fact]
    public void GenericWithDerivedTypesInvalidConstraint()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapDerivedType<A, B>]
            [MapDerivedType<C, D>]
            public partial TTarget Map<TTarget>(object source)
                where TTarget : B;
            """,
            "public class A {}",
            "public class B {}",
            "public class C {}",
            "public class D {}"
        );
        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.DerivedTargetTypeIsNotAssignableToReturnType,
                "Derived target type D is not assignable to return type TTarget"
            )
            .HaveAssertedAllDiagnostics()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::A x when typeof(TTarget).IsAssignableFrom(typeof(global::B)) => (TTarget)(object)MapToB(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(TTarget)} as there is no known type mapping", nameof(source)),
                };
                """
            );
    }
}
