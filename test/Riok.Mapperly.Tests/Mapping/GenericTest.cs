using Riok.Mapperly.Diagnostics;

namespace Riok.Mapperly.Tests.Mapping;

public class GenericTest
{
    [Fact]
    public Task WithGenericSourceAndTarget()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TSource, TTarget>(TSource source);

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task WithGenericSourceAndTargetInNullableDisabledContext()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TSource, TTarget>(TSource source);

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        return TestHelper.VerifyGenerator(source, TestHelperOptions.DisabledNullable);
    }

    [Fact]
    public Task WithNestedGenericSourceAndTarget()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial IEnumerable<TTarget> Map<TSource, TTarget>(IEnumerable<TSource> source);

            private partial IEnumerable<B> MapToB(IEnumerable<A> source);
            private partial List<D> MapToD(IReadOnlyCollection<C> source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task WithQueryableGenericSourceAndTarget()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial IQueryable<TTarget> Map<TSource, TTarget>(IQueryable<TSource> source);

            private partial IQueryable<B> MapToB(IQueryable<A> source);
            private partial IQueryable<D> MapToD(IQueryable<C> source);
            """,
            "record A(string Value);",
            "record B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task WithTypeConstrainedQueryableGenericSourceAndTarget()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TSource, TTarget, TSource2, TTarget2>(TSource source)
                where TSource : IQueryable<TSource2>
                where TTarget : IQueryable<TTarget2>;

            private partial IQueryable<B> MapToB(IQueryable<A> source);
            private partial IQueryable<D> MapToD(IQueryable<C> source);
            """,
            "record A(string Value);",
            "record B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void WithGenericSource()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial object Map<TSource>(TSource source);

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::A x => MapToB(x),
                    global::C x => MapToD(x),
                    null => throw new global::System.ArgumentNullException(nameof(source)),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(object)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints(null);
    }

    [Fact]
    public void WithGenericSourceTypeConstraints()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial object Map<TSource>(TSource source)
                where TSource : A;

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            private partial F MapToF(E source);
            """,
            "record A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);",
            "record E(string Value) : A(Value);",
            "record struct F(string Value) : B(Value);"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::E x => MapToF(x),
                    global::A x => MapToB(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(object)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints("where TSource : global::A");
    }

    [Fact]
    public void WithGenericSourceTypeNotNullConstraint()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial object Map<TSource>(TSource source)
                where TSource : notnull;

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::A x => MapToB(x),
                    global::C x => MapToD(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(object)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints("where TSource : notnull");
    }

    [Fact]
    public void WithGenericSourceTypeValueTypeConstraint()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial object Map<TSource>(TSource source)
                where TSource : struct;

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::A x => MapToB(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(object)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints("where TSource : struct");
    }

    [Fact]
    public void WithGenericSourceTypeUnmanagedConstraint()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial object Map<TSource>(TSource source)
                where TSource : unmanaged;

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::A x => MapToB(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(object)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints("where TSource : unmanaged");
    }

    [Fact]
    public void WithGenericSourceTypeReferenceTypeConstraint()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial object Map<TSource>(TSource source)
                where TSource : class;

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::C x => MapToD(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(object)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints("where TSource : class");
    }

    [Fact]
    public void WithGenericSourceTypeReferenceTypeConstraintInNullableDisabledContext()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial object Map<TSource>(TSource source)
                where TSource : class;

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        TestHelper
            .GenerateMapper(source, TestHelperOptions.DisabledNullable)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::C x => MapToD(x),
                    null => default,
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(object)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints("where TSource : class");
    }

    [Fact]
    public void WithGenericSourceTypeNullableReferenceTypeConstraint()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial object Map<TSource>(TSource source)
                where TSource : class?;

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::C x => MapToD(x),
                    null => throw new global::System.ArgumentNullException(nameof(source)),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(object)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints("where TSource : class?");
    }

    [Fact]
    public void WithGenericSourceAndTargetTypeNullableReferenceTypeConstraint()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TSource, TTarget>(TSource source)
                where TSource : class?
                where TTarget : class?;

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::C x when typeof(TTarget).IsAssignableFrom(typeof(global::D)) => (TTarget)(object)MapToD(x),
                    null => throw new global::System.ArgumentNullException(nameof(source)),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(TTarget)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints("where TSource : class? where TTarget : class?");
    }

    [Fact]
    public void WithGenericSourceAndNullableTargetTypeNullableReferenceTypeConstraint()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget? Map<TSource, TTarget>(TSource source)
                where TSource : class?
                where TTarget : class?;

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::C x when typeof(TTarget).IsAssignableFrom(typeof(global::D)) => (TTarget?)(object)MapToD(x),
                    null => default,
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(TTarget)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints("where TSource : class? where TTarget : class?");
    }

    [Fact]
    public void WithGenericSourceSpecificTarget()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial BaseDto Map<TSource>(TSource source);

            private partial C MapToC(A source);
            private partial D MapToD(B source);
            private partial MyEnum MapToMyEnum(DtoEnum source);
            """,
            "record A(string BaseValue);",
            "record B(string BaseValue);",
            "abstract record BaseDto(string BaseValue);",
            "record C(string BaseValue) : BaseDto(BaseValue);",
            "record D(string BaseValue) : BaseDto(BaseValue);",
            "enum DtoEnum;",
            "enum MyEnum;"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::A x => MapToC(x),
                    global::B x => MapToD(x),
                    null => throw new global::System.ArgumentNullException(nameof(source)),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(global::BaseDto)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints(null);
    }

    [Fact]
    public void WithGenericTarget()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TTarget>(object source);

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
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
            )
            .HaveMapMethodWithGenericConstraints(null);
    }

    [Fact]
    public Task WithGenericTargetMapWithObjectFactory()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TTarget>(object source);

            [ObjectFactory]
            B CreateB(A source) => new B(default!);

            private partial B MapToB(A source);

            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task WithGenericTargetMixedMapping()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TTarget>(object source);

            private partial B MapToBInternal(A source);

            B MapToB(A source) => MapToBInternal(source);

            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task WithGenericTargetMixedMappingWithUserMappingAttribute()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TTarget>(object source);

            private partial B MapToBInternal(A source);

            [UserMapping(Default = true)]
            B MapToB(A source) => MapToBInternal(source);

            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void WithGenericTargetTypeConstraints()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TTarget>(object source)
                where TTarget : D;

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::C x when typeof(TTarget).IsAssignableFrom(typeof(global::D)) => (TTarget)(object)MapToD(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(TTarget)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints("where TTarget : global::D");
    }

    [Fact]
    public void WithGenericTargetSpecificSource()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TTarget>(BaseDto source);

            private partial C MapToC(A source);
            private partial D MapToD(B source);
            private partial MyEnum MapToMyEnum(DtoEnum source);
            """,
            "abstract record BaseDto(string BaseValue);",
            "record A(string BaseValue) : BaseDto(BaseValue);",
            "record B(string BaseValue) : BaseDto(BaseValue);",
            "record C(string BaseValue);",
            "record D(string BaseValue);",
            "enum DtoEnum;",
            "enum MyEnum;"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::A x when typeof(TTarget).IsAssignableFrom(typeof(global::C)) => (TTarget)(object)MapToC(x),
                    global::B x when typeof(TTarget).IsAssignableFrom(typeof(global::D)) => (TTarget)(object)MapToD(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(TTarget)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints(null);
    }

    [Fact]
    public void WithGenericSourceAndTargetTypeConstraints()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TSource, TTarget>(TSource source)
                where TSource : C
                where TTarget : D;

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::C x when typeof(TTarget).IsAssignableFrom(typeof(global::D)) => (TTarget)(object)MapToD(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(TTarget)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints("where TSource : global::C where TTarget : global::D");
    }

    [Fact]
    public void WithUserImplementedMethodsShouldBeIncluded()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapDerivedType<A, B>]
            public partial TTarget Map<TSource, TTarget>(TSource source);

            private partial D MapToD(B source) => new D();
            """,
            "class Base {}",
            "class BaseDto {}",
            "class A : Base {}",
            "class B : BaseDto {}",
            "class C : Base {}",
            "class D : BaseDto {}"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::A x when typeof(TTarget).IsAssignableFrom(typeof(global::B)) => (TTarget)(object)MapToB(x),
                    global::B x when typeof(TTarget).IsAssignableFrom(typeof(global::D)) => (TTarget)(object)MapToD(x),
                    null => throw new global::System.ArgumentNullException(nameof(source)),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {typeof(TTarget)} as there is no known type mapping", nameof(source)),
                };
                """
            )
            .HaveMapMethodWithGenericConstraints(null);
    }

    [Fact]
    public Task WithGenericConstructorConstraint()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TSource, TTarget>(TSource source) where TSource : new() where TTarget : new();

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value) { public A() : this(default!) {} }",
            "record struct B(string Value) { public B() : this(default!) {} }",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task WithGenericSourceAndTargetAndEnabledReferenceHandling()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TSource, TTarget>(TSource source);

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            TestSourceBuilderOptions.WithReferenceHandling,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task WithGenericSourceAndTargetAndEnabledReferenceHandlingAndParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TSource, TTarget>(TSource source, [ReferenceHandler] IReferenceHandler refHandler);

            private partial B MapToB(A source, [ReferenceHandler] IReferenceHandler refHandler);
            private partial D MapToD(C source, [ReferenceHandler] IReferenceHandler refHandler);
            """,
            TestSourceBuilderOptions.WithReferenceHandling,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task WithGenericSourceAndTargetAndUnboundGenericShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TSource, TTarget, TUnknown>(TSource source);

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void AdditionalParameterIsGenericShouldDiagnostic()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial TTarget Map<TSource, TTarget>(TSource source, TSource otherParam);

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "record struct A(string Value);",
            "record struct B(string Value);",
            "record C(string Value1);",
            "record D(string Value1);"
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(DiagnosticDescriptors.UnsupportedMappingMethodSignature, "Map has an unsupported mapping method signature")
            .HaveAssertedAllDiagnostics();
    }

    [Fact]
    public void WithGenericUnconstrainedTypesInNullableDisabledContext()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "private partial B<string> Map(A<string> source);",
            """
            class A<T>
            {
                public T Value { get; set; }
            }
            """,
            """
            class B<T>
            {
                public T Value { get; set; }
            }
            """
        );
        TestHelper
            .GenerateMapper(source, TestHelperOptions.DisabledNullable with { AllowedDiagnosticSeverities = null })
            .Should()
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody(
                """
                if (source == null)
                    return default;
                var target = new global::B<string?>();
                target.Value = source.Value;
                return target;
                """
            );
    }

    [Fact]
    public void WithGenericNotNullConstraintOnSourceOnlyInNullableDisabledContext()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "private partial B<string> Map(A<string> source);",
            """
            class A<T> where T: notnull
            {
                public T Value { get; set; }
            }
            """,
            """
            class B<T>
            {
                public T Value { get; set; }
            }
            """
        );
        TestHelper
            .GenerateMapper(source, TestHelperOptions.DisabledNullable with { AllowedDiagnosticSeverities = null })
            .Should()
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody(
                """
                if (source == null)
                    return default;
                var target = new global::B<string?>();
                target.Value = source.Value;
                return target;
                """
            );
    }

    [Fact]
    public void WithGenericNotNullConstraintOnTargetOnlyInNullableDisabledContext()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "private partial B<string> Map(A<string> source);",
            """
            class A<T>
            {
                public T Value { get; set; }
            }
            """,
            """
            class B<T> where T: notnull
            {
                public T Value { get; set; }
            }
            """
        );
        TestHelper
            .GenerateMapper(source, TestHelperOptions.DisabledNullable with { AllowedDiagnosticSeverities = null })
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.NullableSourceValueToNonNullableTargetValue,
                "Mapping the nullable source property Value of A<string?> to the target property Value of B<string> which is not nullable"
            )
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody(
                """
                if (source == null)
                    return default;
                var target = new global::B<string>();
                if (source.Value != null)
                {
                    target.Value = source.Value;
                }
                return target;
                """
            );
    }

    [Fact]
    public void WithGenericNotNullConstraintOnBothTypesInNullableDisabledContext()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            "private partial B<string> Map(A<string> source);",
            """
            class A<T> where T: notnull
            {
                public T Value { get; set; }
            }
            """,
            """
            class B<T> where T: notnull
            {
                public T Value { get; set; }
            }
            """
        );
        TestHelper
            .GenerateMapper(source, TestHelperOptions.DisabledNullable with { AllowedDiagnosticSeverities = null })
            .Should()
            .HaveAssertedAllDiagnostics()
            .HaveSingleMethodBody(
                """
                if (source == null)
                    return default;
                var target = new global::B<string>();
                target.Value = source.Value;
                return target;
                """
            );
    }

    [Fact]
    public Task ExistingTargetWithGenericSourceAndTarget()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial void Map<TSource, TTarget>(TSource source, TTarget target);

            private partial void MapAToB(A source, B target);
            private partial void MapCToD(C source, D target);
            """,
            "class A { public string Value { get; set; } }",
            "class B { public string Value { get; set; } }",
            "class C { public string Value1 { get; set; } }",
            "class D { public string Value1 { get; set; } }"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ExistingTargetWithGenericSource()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial void Map<TSource>(TSource source, object target);

            private partial void MapAToB(A source, B target);
            private partial void MapCToD(C source, D target);
            """,
            "class A { public string Value { get; set; } }",
            "class B { public string Value { get; set; } }",
            "class C { public string Value1 { get; set; } }",
            "class D { public string Value1 { get; set; } }"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ExistingTargetWithGenericTarget()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial void Map<TTarget>(object source, TTarget target);

            private partial void MapAToB(A source, B target);
            private partial void MapCToD(C source, D target);
            """,
            "class A { public string Value { get; set; } }",
            "class B { public string Value { get; set; } }",
            "class C { public string Value1 { get; set; } }",
            "class D { public string Value1 { get; set; } }"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ExistingTargetWithGenericSourceAndTargetTypeConstraints()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial void Map<TSource, TTarget>(TSource source, TTarget target)
                where TSource : class
                where TTarget : class;

            private partial void MapAToB(A source, B target);
            private partial void MapCToD(C source, D target);
            """,
            "class A { public string Value { get; set; } }",
            "class B { public string Value { get; set; } }",
            "class C { public string Value1 { get; set; } }",
            "class D { public string Value1 { get; set; } }"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ExistingTargetWithGenericSourceAndTargetNullableSourceAndTarget()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial void Map<TSource, TTarget>(TSource? source, TTarget? target)
                where TSource : class
                where TTarget : class;

            private partial void MapAToB(A source, B target);
            private partial void MapCToD(C source, D target);
            """,
            "class A { public string Value { get; set; } }",
            "class B { public string Value { get; set; } }",
            "class C { public string Value1 { get; set; } }",
            "class D { public string Value1 { get; set; } }"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void ExistingTargetWithGenericSourceAndTargetNoMappings()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial void Map<TSource, TTarget>(TSource source, TTarget target);
            """,
            "class A { public string Value { get; set; } }",
            "class B { public string Value { get; set; } }"
        );
        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(DiagnosticDescriptors.RuntimeTargetTypeMappingNoContentMappings)
            .HaveAssertedAllDiagnostics();
    }
}
