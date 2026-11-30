using Riok.Mapperly.Diagnostics;

namespace Riok.Mapperly.Tests.Mapping;

public class UseStaticMapperTest
{
    [Fact]
    public void UseStaticGenericMapperStaticMethod()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public class OtherMapper { public static BExternal ToBExternal(AExternal source) => new BExternal(); }

            [Mapper]
            [UseStaticMapper<OtherMapper>]
            public partial class Mapper
            {
                private partial B Map(A source);
            }
            """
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
    public void UseStaticTypeOfMapperStaticMethod()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public class OtherMapper { public static BExternal ToBExternal(AExternal source) => new BExternal(); }

            [Mapper]
            [UseStaticMapper(typeof(OtherMapper))]
            public partial class Mapper
            {
                private partial B Map(A source);
            }
            """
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
    public void UseStaticTypeOfMapperStaticInterfaceMethod()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public interface IOtherMapper { static BExternal ToBExternal(AExternal source) => new BExternal(); }
            public class OtherMapper : IOtherMapper;

            [Mapper]
            [UseStaticMapper(typeof(OtherMapper))]
            public partial class Mapper
            {
                private partial B Map(A source);
            }
            """
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(global::IOtherMapper.ToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void UseStaticGenericMapperStaticMethodInStaticMapper()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public static class OtherMapper { public static BExternal ToBExternal(AExternal source) => new BExternal(); }

            [Mapper]
            [UseStaticMapper(typeof(OtherMapper))]
            public partial class Mapper
            {
                private partial B Map(A source);
            }
            """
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
    public Task ReferenceHandling()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            using Riok.Mapperly.Abstractions.ReferenceHandling;

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public class OtherMapper { public static BExternal ToBExternal(AExternal source, [ReferenceHandler] IReferenceHandler refHandler) => new BExternal(); }

            [Mapper(UseReferenceHandling = true)]
            [UseStaticMapper<OtherMapper>]
            public partial class Mapper
            {
                private partial B Map(A source, [ReferenceHandler] IReferenceHandler refHandler);
            }
            """
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ReferenceHandlingEnabledNoParameter()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            using Riok.Mapperly.Abstractions.ReferenceHandling;

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public class OtherMapper { public static BExternal ToBExternal(AExternal source) => new BExternal(); }

            [Mapper(UseReferenceHandling = true)]
            [UseStaticMapper<OtherMapper>]
            public partial class Mapper
            {
                private partial B Map(A source, [ReferenceHandler] IReferenceHandler refHandler);
            }
            """
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void IgnoreInstanceMethod()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            using Riok.Mapperly.Abstractions.ReferenceHandling;

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public class OtherMapper { public BExternal ToBExternal(AExternal source) => new BExternal(); }

            [Mapper]
            [UseStaticMapper<OtherMapper>]
            public partial class Mapper
            {
                private partial B Map(A source);
            }
            """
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
    public void IgnorePrivateMethod()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            using Riok.Mapperly.Abstractions.ReferenceHandling;

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public class OtherMapper { private BExternal ToBExternal(AExternal source) => new BExternal(); }

            [Mapper]
            [UseStaticMapper<OtherMapper>]
            public partial class Mapper
            {
                private partial B Map(A source);
            }
            """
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
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            using Riok.Mapperly.Abstractions.ReferenceHandling;

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            [Mapper]
            partial class OtherMapper { public partial BExternal ToBExternal(AExternal source); }

            [Mapper]
            [UseStaticMapper<OtherMapper>]
            public partial class Mapper
            {
                private partial B Map(A source);
            }
            """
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
    public void IgnoreInvalidSignature()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            using Riok.Mapperly.Abstractions.ReferenceHandling;

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public class OtherMapper { public void NotAMappingMethod(AExternal source) {} }

            [Mapper]
            [UseStaticMapper<OtherMapper>]
            public partial class Mapper
            {
                private partial B Map(A source);
            }
            """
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
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public class OtherMapper { public static BExternal ToBExternal(AExternal source) => new BExternal(); }

            [Mapper]
            [UseStaticMapper<OtherMapper>]
            public partial class Mapper
            {
                private partial B Map(A source);

                private partial BExternal MapInternal(AExternal source);
            }
            """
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
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public class OtherMapper { public static BExternal ToBExternal(AExternal source) => new BExternal(); }

            [Mapper]
            [UseStaticMapper<OtherMapper>]
            public partial class Mapper
            {
                private partial B Map(A source);

                private BExternal MapInternal(AExternal source) = new BExternal();
            }
            """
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

    private MapperGenerationResultAssertions ExecuteStaticGenericMapperStaticMethodFromAnotherAssemblyCompilation(
        bool asCompilationReference,
        bool noExpressionInlining = false
    )
    {
        var testDependencySource = TestSourceBuilder.SyntaxTree(
            """
            using System;
            using Riok.Mapperly.Abstractions;

            namespace Riok.Mapperly.TestDependency.Mapper
            {
                [Mapper]
                public static partial class DateTimeMapper
                {
                    public static DateTimeOffset MapToDateTimeOffset(DateTime dateTime) => new(dateTime, TimeSpan.Zero);
                }
            }
            """
        );

        using var testDependencyAssembly = TestHelper.BuildAssembly(
            "Riok.Mapperly.TestDependency",
            asCompilationReference,
            testDependencySource
        );

        var source = TestSourceBuilder.CSharp(
            $$"""
            using System;
            using System.Linq;
            using Riok.Mapperly.Abstractions;
            using Riok.Mapperly.TestDependency.Mapper;

            [Mapper]
            [UseStaticMapper(typeof(DateTimeMapper){{(noExpressionInlining ? ", NoExpressionInlining = true" : "")}})]
            public static partial class Mapper
            {
                public static partial IQueryable<Target> ProjectToTarget(IQueryable<Source> source);

                public static partial Target MapToTarget(Source source);

                public class Source
                {
                    public DateTime DateTime { get; set; }
                }

                public class Target
                {
                    public DateTimeOffset DateTime { get; set; }
                }
            }
            """
        );

        return TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics, additionalAssemblies: [testDependencyAssembly])
            .Should();
    }

    /// <summary>
    /// This tests a situation when your IDE runs the source generator (references are other syntax trees)
    /// </summary>
    [Fact]
    public void UseStaticGenericMapperStaticMethodFromAnotherAssemblyAsReference()
    {
        var result = ExecuteStaticGenericMapperStaticMethodFromAnotherAssemblyCompilation(asCompilationReference: true);

        result
            .HaveDiagnostic(DiagnosticDescriptors.QueryableProjectionMappingCannotInline)
            .HaveMethodBody(
                "ProjectToTarget",
                """
                #nullable disable warnings
                        return global::System.Linq.Queryable.Select(
                            source,
                            x => new global::Mapper.Target()
                            {
                                DateTime = global::Riok.Mapperly.TestDependency.Mapper.DateTimeMapper.MapToDateTimeOffset(x.DateTime),
                            }
                        );
                #nullable enable warnings
                """
            );
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UseStaticGenericMapperStaticMethodFromAnotherAssemblyWithNoExpressionInlining(bool asCompilationReference)
    {
        var result = ExecuteStaticGenericMapperStaticMethodFromAnotherAssemblyCompilation(
            asCompilationReference,
            noExpressionInlining: true
        );

        result
            .HaveAssertedAllDiagnostics()
            .HaveMethodBody(
                "ProjectToTarget",
                """
                #nullable disable warnings
                        return global::System.Linq.Queryable.Select(
                            source,
                            x => new global::Mapper.Target()
                            {
                                DateTime = global::Riok.Mapperly.TestDependency.Mapper.DateTimeMapper.MapToDateTimeOffset(x.DateTime),
                            }
                        );
                #nullable enable warnings
                """
            );
    }

    /// <summary>
    /// This tests a situation when compiler produces final assembly (references are compiled assemblies)
    /// </summary>
    [Fact]
    public void UseStaticGenericMapperStaticMethodFromAnotherAssemblyAsCompiledAssembly()
    {
        var result = ExecuteStaticGenericMapperStaticMethodFromAnotherAssemblyCompilation(asCompilationReference: false);

        result
            .HaveDiagnostic(DiagnosticDescriptors.QueryableProjectionMappingCannotInline)
            .HaveMethodBody(
                "ProjectToTarget",
                """
                #nullable disable warnings
                        return global::System.Linq.Queryable.Select(
                            source,
                            x => new global::Mapper.Target()
                            {
                                DateTime = global::Riok.Mapperly.TestDependency.Mapper.DateTimeMapper.MapToDateTimeOffset(x.DateTime),
                            }
                        );
                #nullable enable warnings
                """
            );
    }

    [Fact]
    public void ExternalMappingDoesNotAffectOnUseStaticMapper()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            using Riok.Mapperly.Abstractions.ReferenceHandling;

            public record A(int Value);
            public record B(int Value);

            public class OtherMapper { public static int AutoMap(int source) => source + 1; }
            public class ExternalMapper { public static int ExplicitMap(int source) => source + 2; }

            [Mapper]
            [UseStaticMapper<OtherMapper>]
            public partial class Mapper
            {
                private partial B Map(A source);

                [MapProperty("Value", "Value", Use = nameof(@ExternalMapper.ExplicitMap)]
                private partial B MapOther(A source);
            }
            """
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(global::OtherMapper.AutoMap(source.Value));
                return target;
                """
            )
            .HaveMethodBody(
                "MapOther",
                """
                var target = new global::B(global::ExternalMapper.ExplicitMap(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public void ProjectionWithAssemblyLevelUseStaticMapperNoExpressionInliningShouldInvoke()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            using System.Linq;

            [assembly: UseStaticMapper(typeof(OtherMapper), NoExpressionInlining = true)]

            public class A { public AExternal Value { get; set; } }
            public class B { public string Value { get; set; } }
            public class AExternal { public string Name { get; set; } }

            public static class OtherMapper
            {
                public static string ToName(AExternal s) => s.Name;
            }

            // non-public included members remap the assembly-level static mappers to a new compilation
            [Mapper(IncludedMembers = MemberVisibility.All)]
            public static partial class Mapper
            {
                public static partial IQueryable<B> Map(IQueryable<A> q);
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
                                Value = global::OtherMapper.ToName(x.Value),
                            }
                        );
                #nullable enable warnings
                """
            );
    }

    [Fact]
    public void AssemblyLevelUseStaticGenericMapperStaticMethod()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            [assembly: UseStaticMapper<OtherMapper>]

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public class OtherMapper { public static BExternal ToBExternal(AExternal source) => new BExternal(); }

            [Mapper]
            public partial class Mapper
            {
                private partial B Map(A source);
            }
            """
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
    public void AssemblyLevelUseStaticMapperStaticMethod()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            [assembly: UseStaticMapper(typeof(OtherMapper))]

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            public class OtherMapper { public static BExternal ToBExternal(AExternal source) => new BExternal(); }

            [Mapper]
            public partial class Mapper
            {
                private partial B Map(A source);
            }
            """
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
    public void CombineAssemblyLevelUseStaticMappers()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            [assembly: UseStaticMapper(typeof(OtherMapper))]
            [assembly: UseStaticMapper<AnotherMapper>]

            public record A(int Value1, long Value2);
            public record B(string Value1, string Value2);

            public class OtherMapper { public static string IntToString(int source) => source.ToString(); }
            public class AnotherMapper { public static string LongToString(long source) => source.ToString(); }

            [Mapper]
            public partial class Mapper
            {
                private partial B Map(A source);
            }
            """
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(
                    global::OtherMapper.IntToString(source.Value1),
                    global::AnotherMapper.LongToString(source.Value2)
                );
                return target;
                """
            );
    }

    [Fact]
    public void SelfReferencingUseStaticMapperStaticMethodNotCauseDiagnostic()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            [assembly: UseStaticMapper(typeof(Mapper))]

            public record A(AExternal Value);
            public record B(BExternal Value);
            public record AExternal();
            public record BExternal();

            [Mapper]
            public partial class Mapper
            {
                private partial B Map(A source);

                public static BExternal ToBExternal(AExternal source) => new BExternal();
            }
            """
        );
        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::B(ToBExternal(source.Value));
                return target;
                """
            );
    }

    [Fact]
    public Task ProjectionWithUseStaticMapperShouldInlineGenerator()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            using System.Linq;

            public class Maker
            {
                public int Id { get; set; }
                public string Name { get; set; }
            }

            public class Car
            {
                public int Id { get; set; }
                public string Name { get; set; } = null!;
                public Maker Make { get; set; } = null!;
            }

            public record MakerDto
            {
                public int Id { get; init; }
                public string MakerName { get; init; } = null!;
            }

            public record CarDto
            {
                public int Id { get; init; }
                public string CarName { get; init; } = null!;
                public MakerDto Maker { get; init; } = null!;
            }

            [Mapper]
            public static partial class OtherMapper
            {
                public static partial IQueryable<MakerDto> ProjectToMakerDto(this IQueryable<Maker> query);

                [MapperRequiredMapping(RequiredMappingStrategy.Target)]
                [MapProperty(nameof(Maker.Name), nameof(MakerDto.MakerName))]
                public static partial MakerDto ToMakerDto(this Maker maker);
            }

            [Mapper]
            [UseStaticMapper(typeof(OtherMapper))]
            public static partial class Mapper
            {
                public static partial IQueryable<CarDto> ProjectToCarDto(this IQueryable<Car> query);

                [MapperRequiredMapping(RequiredMappingStrategy.Target)]
                [MapProperty(nameof(Car.Name), nameof(CarDto.CarName))]
                [MapProperty(nameof(Car.Make), nameof(CarDto.Maker))]
                public static partial CarDto MapToCarDto(this Car car);
            }
            """
        );

        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public void ProjectionWithUseStaticMapperShouldReportDiagnosticWhenInliningFails()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            using System.Linq;

            public class Maker
            {
                public int Id { get; set; }
                public string Name { get; set; }
            }

            public class Car
            {
                public int Id { get; set; }
                public string Name { get; set; } = null!;
                public Maker Make { get; set; } = null!;
            }

            public record MakerDto
            {
                public int Id { get; init; }
                public string MakerName { get; init; } = null!;
            }

            public record CarDto
            {
                public int Id { get; init; }
                public string CarName { get; init; } = null!;
                public MakerDto Maker { get; init; } = null!;
            }

            [Mapper]
            public static partial class OtherMapper
            {
                public static MakerDto ToMakerDto(Maker maker)
                {
                    var id = maker.Id;
                    return new MakerDto { Id = id, MakerName = maker.Name };
                }
            }

            [Mapper]
            [UseStaticMapper(typeof(OtherMapper))]
            public static partial class Mapper
            {
                public static partial IQueryable<CarDto> ProjectToCarDto(this IQueryable<Car> query);

                [MapperRequiredMapping(RequiredMappingStrategy.Target)]
                [MapProperty(nameof(Car.Name), nameof(CarDto.CarName))]
                [MapProperty(nameof(Car.Make), nameof(CarDto.Maker))]
                public static partial CarDto MapToCarDto(this Car car);
            }
            """
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(DiagnosticDescriptors.QueryableProjectionMappingCannotInline);
    }

    [Theory]
    [InlineData("[UseStaticMapper(typeof(EnumMapper), NoExpressionInlining = true)]")]
    [InlineData("[UseStaticMapper<EnumMapper>(NoExpressionInlining = true)]")]
    public void ProjectionWithUseStaticMapperNoExpressionInliningShouldInvoke(string useStaticMapperAttribute)
    {
        var source = TestSourceBuilder.CSharp(
            $$"""
            using Riok.Mapperly.Abstractions;
            using System.Linq;

            public class A { public C Status { get; set; } }
            public class B { public D Status { get; set; } }
            public enum C { Value1, Value2 }
            public enum D { Value1, Value2 }

            [Mapper(EnumMappingStrategy = EnumMappingStrategy.ByName)]
            public static partial class EnumMapper
            {
                public static partial D MapToStatus(C s);
            }

            [Mapper]
            {{useStaticMapperAttribute}}
            public static partial class Mapper
            {
                public static partial IQueryable<B> Map(IQueryable<A> q);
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
                                Status = global::EnumMapper.MapToStatus(x.Status),
                            }
                        );
                #nullable enable warnings
                """
            );
    }

    [Theory]
    [InlineData("[UseStaticMapper(typeof(EnumMapper), NoExpressionInlining = true)]", "")]
    [InlineData("[UseStaticMapper<EnumMapper>(NoExpressionInlining = true)]", "")]
    [InlineData("", "[assembly: UseStaticMapper(typeof(EnumMapper), NoExpressionInlining = true)]")]
    [InlineData("", "[assembly: UseStaticMapper<EnumMapper>(NoExpressionInlining = true)]")]
    public void ProjectionWithQualifiedUseStaticMapperNoExpressionInliningShouldInvoke(string mapperAttribute, string assemblyAttribute)
    {
        var source = TestSourceBuilder.CSharp(
            $$"""
            using Riok.Mapperly.Abstractions;
            using System.Linq;

            {{assemblyAttribute}}

            public class A { public C Value { get; set; } }
            public class B { public D Value { get; set; } }
            public enum C { Value1 = 1, Value2 = 2 }
            public enum D { Value1 = 10, Value2 = 20 }

            [Mapper]
            public static partial class EnumMapper
            {
                [MapEnum(EnumMappingStrategy.ByName)]
                public static partial D MapEnum(C source);
            }

            [Mapper]
            {{mapperAttribute}}
            public static partial class Mapper
            {
                public static partial IQueryable<B> Map(IQueryable<A> q);

                [MapProperty("Value", "Value", Use = nameof(@EnumMapper.MapEnum))]
                public static partial B MapObject(A source);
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
                                Value = global::EnumMapper.MapEnum(x.Value),
                            }
                        );
                #nullable enable warnings
                """
            );
    }

    [Fact]
    public void ProjectionWithUseStaticMapperEnumByNameWithoutNoExpressionInliningShouldDiagnostic()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            using System.Linq;

            public class A { public C Status { get; set; } }
            public class B { public D Status { get; set; } }
            public enum C { Value1, Value2 }
            public enum D { Value1, Value2 }

            [Mapper]
            public static partial class EnumMapper
            {
                [MapEnum(EnumMappingStrategy.ByName)]
                public static partial D MapToStatus(C s);
            }

            [Mapper]
            [UseStaticMapper(typeof(EnumMapper))]
            public static partial class Mapper
            {
                public static partial IQueryable<B> Map(IQueryable<A> q);
            }
            """
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowDiagnostics)
            .Should()
            .HaveDiagnostic(
                DiagnosticDescriptors.EnumMappingNotSupportedInProjectionMappings,
                "The enum mapping strategy ByName, ByValueCheckDefined, explicit enum mappings and ignored enum values cannot be used in projection mappings to map from C to D, use [MapperNoExpressionInlining], MapperAttribute.NoExpressionInlining or UseStaticMapper/UseMapper(NoExpressionInlining = true) to invoke a mapping method instead"
            )
            .HaveDiagnostic(DiagnosticDescriptors.QueryableProjectionMappingCannotInline)
            .HaveAssertedAllDiagnostics()
            .HaveMapMethodBody(
                """
                #nullable disable warnings
                        return global::System.Linq.Queryable.Select(
                            q,
                            x => new global::B()
                            {
                                Status = global::EnumMapper.MapToStatus(x.Status),
                            }
                        );
                #nullable enable warnings
                """
            );
    }

    [Fact]
    public void ProjectionWithUseStaticMapperShouldIgnoreNoExpressionInliningOfReferencedMapper()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;
            using System.Linq;

            public class A { public AExternal Value { get; set; } }
            public class B { public string Value { get; set; } }
            public class AExternal { public string Name { get; set; } }

            [Mapper(NoExpressionInlining = true)]
            public static partial class OtherMapper
            {
                [MapperNoExpressionInlining]
                public static string ToName(AExternal s) => s.Name;
            }

            [Mapper]
            [UseStaticMapper(typeof(OtherMapper))]
            public static partial class Mapper
            {
                public static partial IQueryable<B> Map(IQueryable<A> q);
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
                                Value = x.Value.Name,
                            }
                        );
                #nullable enable warnings
                """
            );
    }

    [Fact]
    public void NullableStructParentShouldUseGenericNullableConverter()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;

            public record Source(SourceItem? Item);
            public record struct SourceItem(int FirstInt, int SecondInt, long LongValue);
            public record Target(int FirstInt, int SecondInt, long LongValue);

            [Mapper(ThrowOnPropertyMappingNullMismatch = true, ThrowOnMappingNullMismatch = true)]
            [UseStaticMapper(typeof(WhenNull))]
            partial class Mapper
            {
                [MapProperty("Item.FirstInt", "FirstInt")]
                [MapProperty("Item.SecondInt", "SecondInt")]
                [MapProperty("Item.LongValue", "LongValue")]
                public partial Target Map(Source source);
            }

            public static class WhenNull
            {
                public static T Convert<T>(T? value) where T : struct => value ?? default;
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::Target(
                    global::WhenNull.Convert<int>(source.Item?.FirstInt),
                    global::WhenNull.Convert<int>(source.Item?.SecondInt),
                    global::WhenNull.Convert<long>(source.Item?.LongValue)
                );
                return target;
                """
            );
    }

    [Fact]
    public void NullableParentProjectionShouldKeepNullHandling()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using System.Linq;
            using Riok.Mapperly.Abstractions;

            public record A(C? Item);
            public record C(int Value);
            public record B(int ItemValue);

            [Mapper(QueryableProjectionNullHandling = QueryableProjectionNullHandling.NullSafe)]
            [UseStaticMapper(typeof(WhenNull))]
            partial class Mapper
            {
                public partial IQueryable<B> Map(IQueryable<A> source);
            }

            public static class WhenNull
            {
                public static int Convert(int? value) => value ?? -1;
            }
            """
        );

        TestHelper
            .GenerateMapper(source, TestHelperOptions.AllowInfoDiagnostics)
            .Should()
            .HaveDiagnostic(DiagnosticDescriptors.NullableSourceValueToNonNullableTargetValue)
            .HaveAssertedAllDiagnostics()
            .HaveMapMethodBody(
                """
                #nullable disable warnings
                        return global::System.Linq.Queryable.Select(source, x => new global::B(x.Item != null ? x.Item.Value : default));
                #nullable enable warnings
                """
            );
    }

    [Fact]
    public void NullableParentShouldUseNullableConverterForPropertiesWithNoNullAssignment()
    {
        var source = TestSourceBuilder.CSharp(
            """
            using Riok.Mapperly.Abstractions;

            public record SourceItem(int? SourceNumber, int SourceId);
            public record Source(SourceItem? Item);
            public class Target
            {
                public int TargetNumber { get; set; }
                public int TargetId { get; set; }
            }

            [Mapper(AllowNullPropertyAssignment = false, ThrowOnPropertyMappingNullMismatch = true)]
            [UseStaticMapper<WhenNull>]
            partial class Mapper
            {
                [MapProperty("Item.SourceNumber", "TargetNumber")]
                [MapProperty("Item.SourceId", "TargetId")]
                public partial Target Map(Source source);
            }

            public class WhenNull
            {
                public static int Convert(int? value) => value ?? 0;
            }
            """
        );

        TestHelper
            .GenerateMapper(source)
            .Should()
            .HaveMapMethodBody(
                """
                var target = new global::Target();
                target.TargetNumber = global::WhenNull.Convert(source.Item?.SourceNumber);
                target.TargetId = global::WhenNull.Convert(source.Item?.SourceId);
                return target;
                """
            );
    }
}
