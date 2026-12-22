using InfrastructureEvaluator.Parsing;

namespace InfrastructureEvaluator.Tests.Parsing;

public class ParserTests
{
    [Fact]
    public void Parse_ShortFormDependsOn_ReadsServiceNames()
    {
        var yaml = """
            services:
              test-db-1:
                image: db:1.0
              test-service-1:
                image: app:1.0
                depends_on:
                  - test-db-1
            """;

        var file = ParseYaml(yaml);

        var service = file.ServiceSettingsMap["test-service-1"];
        Assert.Equal(new List<string> { "test-db-1" }, service.DependedOnServices);
    }

    [Fact]
    public void Parse_LongFormDependsOn_ReadsServiceNamesAndDropsConditions()
    {
        var yaml = """
            services:
              test-db-1:
                image: db:1.0
              test-cache-1:
                image: cache:1.0
              test-service-1:
                image: app:1.0
                depends_on:
                  test-db-1:
                    condition: service_healthy
                  test-cache-1:
                    condition: service_started
            """;

        var file = ParseYaml(yaml);

        var service = file.ServiceSettingsMap["test-service-1"];
        Assert.Equal(new List<string> { "test-db-1", "test-cache-1" }, service.DependedOnServices);
    }

    [Fact]
    public void Parse_NoDependsOn_GivesEmptyList()
    {
        var yaml = """
            services:
              test-db-1:
                image: db:1.0
            """;

        var file = ParseYaml(yaml);

        var service = file.ServiceSettingsMap["test-db-1"];
        Assert.NotNull(service.DependedOnServices);
        Assert.Empty(service.DependedOnServices);
    }

    [Fact]
    public void Parse_MultipleServices_AddsEachServiceByName()
    {
        var yaml = """
            services:
              test-db-1:
                image: db:1.0
              test-service-1:
                image: app:1.0
            """;

        var file = ParseYaml(yaml);

        Assert.Equal(2, file.ServiceSettingsMap.Count);
        Assert.Contains("test-db-1", file.ServiceSettingsMap.Keys);
        Assert.Contains("test-service-1", file.ServiceSettingsMap.Keys);
        Assert.Equal("db:1.0", file.ServiceSettingsMap["test-db-1"].ImageName);
    }

    [Fact]
    public void Parse_UnsupportedKeys_AreIgnored()
    {
        var yaml = """
            services:
              test-db-1:
                image: db:1.0
                environment:
                  - SETTING=value
                healthcheck:
                  test: ["CMD", "true"]
            volumes:
              test-data:
            """;

        var file = ParseYaml(yaml);

        Assert.Single(file.ServiceSettingsMap);
        Assert.Equal("db:1.0", file.ServiceSettingsMap["test-db-1"].ImageName);
    }

    [Fact]
    public void Parse_ServiceWithoutImage_HasNullImage()
    {
        var yaml = """
            services:
              test-service-1:
                build: ./app
            """;

        var file = ParseYaml(yaml);

        Assert.Null(file.ServiceSettingsMap["test-service-1"].ImageName);
    }

    [Fact]
    public void Parse_DependsOnIsSingleString_Throws()
    {
        var yaml = """
            services:
              test-service-1:
                image: app:1.0
                depends_on: test-db-1
            """;

        Assert.Throws<InvalidOperationException>(() => ParseYaml(yaml));
    }

    [Fact]
    public void Parse_DependsOnListItemIsNotAName_Throws()
    {
        var yaml = """
            services:
              test-service-1:
                image: app:1.0
                depends_on:
                  - test-db-1
                  - nested: value
            """;

        Assert.Throws<InvalidOperationException>(() => ParseYaml(yaml));
    }

    // Writes the YAML to a temporary file, parses it, and deletes the file.
    // Once Parser has a method that takes YAML text, call it here instead.
    private static InfraFile ParseYaml(string yaml)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, yaml);
            return Parser.parse(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
