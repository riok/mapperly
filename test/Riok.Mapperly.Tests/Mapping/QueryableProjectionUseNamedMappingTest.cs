namespace Riok.Mapperly.Tests.Mapping;

public class QueryableProjectionUseNamedMappingTest
{
    [Fact]
    public Task ShouldUseReferencedMappingOnSelectedPropertiesWithDisabledAutoUserMappings()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.IQueryable<B> Map(System.Linq.IQueryable<A> source);

            [MapProperty(nameof(A.StringValue1), nameof(B.StringValue1), Use = nameof(ModifyString)]
            [MapProperty(nameof(A.StringValue2), nameof(B.StringValue2), Use = nameof(ModifyString2)]
            private partial B Map(A source);

            private string ModifyString(string source) => source + "-modified";
            private string ModifyString2(string source) => source + "-modified2";

            [UserMapping]
            private string DefaultStringMapping(string source) => source;
            """,
            TestSourceBuilderOptions.WithDisabledAutoUserMappings,
            """
            public class A
            {
                public string StringValue { get; set; }
                public string StringValue1 { get; set; }
                public string StringValue2 { get; set; }
            }
            """,
            """
            public class B
            {
                public string StringValue { get; set; }
                public string StringValue1 { get; set; }
                public string StringValue2 { get; set; }
            }
            """
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ShouldUseReferencedMappingOnSelectedProperties()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.IQueryable<B> Map(System.Linq.IQueryable<A> source);

            [MapProperty(nameof(A.StringValue1), nameof(B.StringValue1), Use = nameof(ModifyString)]
            [MapProperty(nameof(A.StringValue2), nameof(B.StringValue2), Use = nameof(ModifyString2)]
            private partial B Map(A source);

            [UserMapping(Default = true)]
            private string DefaultStringMapping(string source) => source;
            private string ModifyString(string source) => source + "-modified";
            private string ModifyString2(string source) => source + "-modified2";
            """,
            """
            public class A
            {
                public string StringValue { get; set; }
                public string StringValue1 { get; set; }
                public string StringValue2 { get; set; }
            }
            """,
            """
            public class B
            {
                public string StringValue { get; set; }
                public string StringValue1 { get; set; }
                public string StringValue2 { get; set; }
            }
            """
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ShouldUseReferencedUserDefinedMappingOnSelectedProperties()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.IQueryable<B> Map(System.Linq.IQueryable<A> source);

            [MapProperty(nameof(A.Value), nameof(B.Value), Use = nameof(MapToDWithP)]
            [MapProperty(nameof(A.Value2), nameof(B.Value2), Use = nameof(MapToDWithC)]
            public partial B Map(A source);

            [MapProperty(nameof(C.Value), nameof(D.Value), StringFormat = "P")]
            private partial D MapToDWithP(C source);

            [MapProperty(nameof(C.Value), nameof(D.Value), StringFormat = "C")]
            private partial D MapToDWithC(C source);

            [UserMapping(Default = true)]
            [MapProperty(nameof(C.Value), nameof(D.Value), StringFormat = "N")]
            private partial D MapToDDefault(C source);
            """,
            """
            public class A
            {
                public C Value { get; set; }
                public C Value2 { get; set; }
                public C ValueDefault { get; set; }
            }
            """,
            """
            public class B
            {
                public D Value { get; set; }
                public D Value2 { get; set; }
                public D ValueDefault { get; set; }
            }
            """,
            "public record C(int Value);",
            "public record D(string Value);"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ShouldUseReferencedUserDefinedMappingOnSelectedPropertiesWithDisabledAutoUserMappings()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.IQueryable<B> Map(System.Linq.IQueryable<A> source);

            [MapProperty(nameof(A.Value), nameof(B.Value), Use = nameof(MapToDWithP)]
            [MapProperty(nameof(A.Value2), nameof(B.Value2), Use = nameof(MapToDWithC)]
            public partial B Map(A source);

            [MapProperty(nameof(C.Value), nameof(D.Value), StringFormat = "P")]
            private partial D MapToDWithP(C source);

            [MapProperty(nameof(C.Value), nameof(D.Value), StringFormat = "C")]
            private partial D MapToDWithC(C source);

            [UserMapping(Default = true)]
            [MapProperty(nameof(C.Value), nameof(D.Value), StringFormat = "N")]
            private partial D MapToDDefault(C source);
            """,
            TestSourceBuilderOptions.WithDisabledAutoUserMappings,
            """
            public class A
            {
                public C Value { get; set; }
                public C Value2 { get; set; }
                public C ValueDefault { get; set; }
            }
            """,
            """
            public class B
            {
                public D Value { get; set; }
                public D Value2 { get; set; }
                public D ValueDefault { get; set; }
            }
            """,
            "public record C(int Value);",
            "public record D(string Value);"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ShouldUseReferencedMappingWithSupertypeParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.IQueryable<Target> Map(System.Linq.IQueryable<Source> source);

            [MapPropertyFromSource(nameof(Target.Result), Use = nameof(MapResult))]
            private partial Target Map(Source source);

            private int? MapResult(IBase source) => source.Value;
            """,
            TestSourceBuilderOptions.WithDisabledAutoUserMappings,
            "public interface IBase { int? Value { get; } }",
            "public class Source : IBase { public int Id { get; set; } public int? Value { get; set; } }",
            "public class Target { public int Id { get; set; } public int? Result { get; set; } }"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task ShouldUseReferencedMappingWithExplicitlyImplementedSupertypeParameter()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.IQueryable<Target> Map(System.Linq.IQueryable<Source> source);

            [MapPropertyFromSource(nameof(Target.Result), Use = nameof(MapResult))]
            private partial Target Map(Source source);

            private int? MapResult(IBase source) => source.Value;
            """,
            TestSourceBuilderOptions.WithDisabledAutoUserMappings,
            "public interface IBase { int? Value { get; } }",
            // Value is implemented explicitly, so it can only be read through the interface:
            // the inlined upcast must stay parenthesized or the projection won't compile.
            "public class Source : IBase { public int Id { get; set; } int? IBase.Value => Id; }",
            "public class Target { public int Id { get; set; } public int? Result { get; set; } }"
        );
        return TestHelper.VerifyGenerator(source);
    }

    [Fact]
    public Task TwoQueryableMappingsWithNamedUsedMappingsAndAmbiguousName()
    {
        var source = TestSourceBuilder.MapperWithBodyAndTypes(
            """
            public partial System.Linq.IQueryable<B> Map(System.Linq.IQueryable<A> source);
            public partial System.Linq.IQueryable<D> Map(System.Linq.IQueryable<C> source);

            [MapProperty(nameof(A.StringValue1), nameof(B.StringValue1), Use = nameof(ModifyString)]
            [MapProperty(nameof(A.StringValue2), nameof(B.StringValue2), Use = nameof(ModifyString2)]
            private partial B Map(A source);

            [MapProperty(nameof(A.StringValue1), nameof(B.StringValue1), Use = nameof(ModifyString)]
            [MapProperty(nameof(A.StringValue2), nameof(B.StringValue2), Use = nameof(ModifyString2)]
            private partial D Map(C source);

            private string ModifyString(string source) => source + "-modified";
            private int ModifyString(int value) => value + "-modified-ambiguous";
            private string ModifyString2(string source) => source + "-modified2";

            [UserMapping]
            private string DefaultStringMapping(string source) => source;
            """,
            TestSourceBuilderOptions.WithDisabledAutoUserMappings,
            "public record A(string StringValue, string StringValue1, string StringValue2);",
            "public record B(string StringValue, string StringValue1, string StringValue2);",
            "public record C(string StringValue, string StringValue1, string StringValue2);",
            "public record D(string StringValue, string StringValue1, string StringValue2);"
        );
        return TestHelper.VerifyGenerator(source);
    }
}
