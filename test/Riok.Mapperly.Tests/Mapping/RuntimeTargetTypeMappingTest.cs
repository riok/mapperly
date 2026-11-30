namespace Riok.Mapperly.Tests.Mapping;

public class RuntimeTargetTypeMappingTest
{
    [Fact]
    public Task WithNullableObjectSourceAndTargetTypeShouldIncludeNullables()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial object? Map(object? source, Type targetType);

            private partial B MapToB(A source);
            private partial D? MapToD(C? source);
            private partial int? MapStringToInt(string? source);
            private partial int? MapIntToInt(int source);
            """,
            "public class A { public string Value { get; set; } }",
            "public class B { public string Value { get; set; } }",
            "public class C { public string Value2 { get; set; } }",
            "public class D { public string Value2 { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task WithGenericSourceAndTarget()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial IQueryable<TTarget> Map<TSource, TTarget>(IQueryable<TSource> source);

            private partial IQueryable<B> ProjectToB(IQueryable<A> q);
            private partial IQueryable<D> ProjectToD(IQueryable<C> q);
            """,
            "public class A { public string Value { get; set; } }",
            "public class B { public string Value { get; set; } }",
            "public class C { public string Value2 { get; set; } }",
            "public class D { public string Value2 { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void WithNonNullableReturnTypeShouldOnlyIncludeNonNullableMappings()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial object Map(object source, Type targetType);

            private partial B MapToB(A source);
            private partial D? MapToD(C source);
            private partial int? MapToInt(string? source);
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
                    global::A x when targetType.IsAssignableFrom(typeof(global::B)) => MapToB(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {targetType} as there is no known type mapping", nameof(source)),
                };
                """
            );
    }

    [Fact]
    public void WithSubsetSourceTypeAndObjectTargetTypeShouldWork()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial Base1Target Map(Base1Source source, Type targetType);

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            "public class Base1Source {}",
            "public class Base2Source {}",
            "public class Base1Target {}",
            "public class Base2Target {}",
            "public class A : Base1Source {}",
            "public class B : Base1Target {}",
            "public class C : Base2Source {}",
            "public class D : Base2Target {}"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::A x when targetType.IsAssignableFrom(typeof(global::B)) => MapToB(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {targetType} as there is no known type mapping", nameof(source)),
                };
                """
            );
    }

    [Fact]
    public void WithTypeHierarchyShouldPreferMostSpecificMapping()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial object Map(object source, Type targetType);

            private partial C MapAToC(A source);
            private partial C MapBToC(B source);
            private partial C MapB1ToC(Base1 source);
            private partial C MapB2ToC(Base2 source);
            """,
            "public class Base1 {}",
            "public class Base2 : Base1 {}",
            "public class A : Base2 {}",
            "public class B : Base1 {}",
            "public class C {}"
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                return source switch
                {
                    global::A x when targetType.IsAssignableFrom(typeof(global::C)) => MapAToC(x),
                    global::B x when targetType.IsAssignableFrom(typeof(global::C)) => MapBToC(x),
                    global::Base2 x when targetType.IsAssignableFrom(typeof(global::C)) => MapB2ToC(x),
                    global::Base1 x when targetType.IsAssignableFrom(typeof(global::C)) => MapB1ToC(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {targetType} as there is no known type mapping", nameof(source)),
                };
                """
            );
    }

    [Fact]
    public void WithDerivedTypesShouldUseBaseType()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial object Map(object source, Type targetType);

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
                    global::Base x when typeof(global::BaseDto).IsAssignableFrom(targetType) => MapDerivedTypes(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {targetType} as there is no known type mapping", nameof(source)),
                };
                """
            );
    }

    [Fact]
    public void WithDerivedTypesUsingTypeOfArgumentsShouldUseBaseType()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial object Map(object source, Type targetType);

            [MapDerivedType(typeof(A), typeof(B))]
            [MapDerivedType(typeof(C), typeof(D))]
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
                    global::Base x when typeof(global::BaseDto).IsAssignableFrom(targetType) => MapDerivedTypes(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {targetType} as there is no known type mapping", nameof(source)),
                };
                """
            );
    }

    [Fact]
    public void WithDerivedTypesOnSameMethodAndDuplicatedSourceTypeShouldIncludeAll()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapDerivedType<A, B>]
            [MapDerivedType<A, D>]
            [MapDerivedType<C, B>]
            [MapDerivedType<C, D>]
            public partial object Map(object source, Type targetType);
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
                    global::A x when targetType.IsAssignableFrom(typeof(global::B)) => MapToB(x),
                    global::A x when targetType.IsAssignableFrom(typeof(global::D)) => MapToD(x),
                    global::C x when targetType.IsAssignableFrom(typeof(global::B)) => MapToB1(x),
                    global::C x when targetType.IsAssignableFrom(typeof(global::D)) => MapToD1(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {targetType} as there is no known type mapping", nameof(source)),
                };
                """
            );
    }

    [Fact]
    public void WithUserImplementedMethodsShouldBeIncluded()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapDerivedType<A, B>]
            public partial object Map(object source, Type targetType);

            private partial D MapToD(B source) => new D();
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
                    global::A x when targetType.IsAssignableFrom(typeof(global::B)) => MapToB(x),
                    global::B x when targetType.IsAssignableFrom(typeof(global::D)) => MapToD(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {targetType} as there is no known type mapping", nameof(source)),
                };
                """
            );
    }

    [Fact]
    public void WithGenericUserImplementedMethodShouldBeIgnored()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            [MapDerivedType<A, B>]
            public partial object Map(object source, Type targetType);

            private partial T MapTo<T>(B source) where T : new() => new T();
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
                    global::A x when targetType.IsAssignableFrom(typeof(global::B)) => MapToB(x),
                    _ => throw new global::System.ArgumentException($"Cannot map {source.GetType()} to {targetType} as there is no known type mapping", nameof(source)),
                };
                """
            );
    }

    [Fact]
    public Task WithReferenceHandlingEnabled()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial object Map(object source, Type targetType);

            private partial B MapToB(A source);
            private partial D MapToD(C source);
            """,
            TestSourceBuilderOptions.WithReferenceHandling,
            "public class A { public int IntValue { get; set; } }",
            "public class B { public int IntValue { get; set; } }",
            "public class C { public int IntValue { get; set; } }",
            "public class D { public int IntValue { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task WithReferenceHandlerParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            private partial object Map(object source, Type targetType, [ReferenceHandler] IReferenceHandler refHandler);

            private partial B MapToB(A source, [ReferenceHandler] IReferenceHandler refHandler);
            private partial D MapToD(C source, [ReferenceHandler] IReferenceHandler refHandler);
            """,
            TestSourceBuilderOptions.WithReferenceHandling,
            "public class A { public int IntValue { get; set; } }",
            "public class B { public int IntValue { get; set; } }",
            "public class C { public int IntValue { get; set; } }",
            "public class D { public int IntValue { get; set; } }"
        );

        return TestHelper.VerifyGenerator(source);
    }
}
