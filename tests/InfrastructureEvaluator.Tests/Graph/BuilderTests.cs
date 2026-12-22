using InfrastructureEvaluator.Parsing;
using InfrastructureEvaluator.Graph;
using Xunit;

namespace InfrastructureEvaluator.Tests.Graph;

public class BuilderTests
{
    [Fact]
    public void Build_DependencyIsDefined_LinksServiceToDependency()
    {
        var file = new InfraFile();
        file.FileName = "test.yaml";
        
        var serviceOne = new ServiceSettings();
        serviceOne.ImageName = "test-service-1";
        serviceOne.DependedOnServices.Add("test-db-1");
        
        var serviceTwo = new ServiceSettings();
        serviceTwo.ImageName = "test-db-1";
        
        file.ServiceSettingsMap.Add("test-service-1", serviceOne);
        file.ServiceSettingsMap.Add("test-db-1", serviceTwo);

        var graph = Builder.build(file);
        
        Assert.Equal(2, graph.services.Count);
        
        ServiceNode serviceOneNode = Assert.Contains("test-service-1", graph.ServiceMap);
        ServiceNode serviceTwoNode = Assert.Contains("test-db-1", graph.ServiceMap);

        ServiceNode serviceTwoLink = Assert.Single(serviceOneNode.DependsOnServices);
        Assert.Same(serviceTwoNode, serviceTwoLink);
        
        Assert.Empty(serviceTwoNode.DependsOnServices);
        
        Assert.Empty(graph.Unresolved);
    }

    [Fact]
    public void Build_DependencyIsMissing_RecordsItAsUnresolved()
    {
        var file = new InfraFile();
        file.FileName = "test.yaml";
        
        var serviceOne = new ServiceSettings();
        serviceOne.ImageName = "test-service-1";
        serviceOne.DependedOnServices.Add("test-db-1");
        
        
        file.ServiceSettingsMap.Add("test-service-1", serviceOne);
        
        var graph = Builder.build(file);
        
        Assert.Equal(1, graph.services.Count);
        Assert.Contains("test-service-1", graph.ServiceMap);
        
        var unresolved = Assert.Contains("test-service-1", graph.Unresolved);
        Assert.Contains("test-db-1", unresolved);
        
        Assert.Single(graph.Unresolved);
    }

    [Fact]
    public void Build_DependencyAddedBeforeService_StillLinksThem()
    {
        var file = new InfraFile();
        file.FileName = "test.yaml";
        
        var serviceTwo = new ServiceSettings();
        serviceTwo.ImageName = "test-db-1";
        
        var serviceOne = new ServiceSettings();
        serviceOne.ImageName = "test-service-1";
        serviceOne.DependedOnServices.Add("test-db-1");
        
        file.ServiceSettingsMap.Add("test-db-1", serviceTwo);
        file.ServiceSettingsMap.Add("test-service-1", serviceOne);

        var graph = Builder.build(file);
        
        Assert.Equal(2, graph.services.Count);
        
        ServiceNode serviceOneNode = Assert.Contains("test-service-1", graph.ServiceMap);
        ServiceNode serviceTwoNode = Assert.Contains("test-db-1", graph.ServiceMap);

        ServiceNode serviceTwoLink = Assert.Single(serviceOneNode.DependsOnServices);
        Assert.Same(serviceTwoNode, serviceTwoLink);
        
        Assert.Empty(serviceTwoNode.DependsOnServices);
        
        Assert.Empty(graph.Unresolved);
    }

    [Fact]
    public void Build_TwoDependenciesMissing_RecordsBothUnderOneService()
    {
        var file = new InfraFile();
        file.FileName = "test.yaml";
        
        var serviceOne = new ServiceSettings();
        serviceOne.ImageName = "test-service-1";
        serviceOne.DependedOnServices.Add("test-db-1");
        serviceOne.DependedOnServices.Add("test-cache-1");
        
        
        file.ServiceSettingsMap.Add("test-service-1", serviceOne);
        
        var graph = Builder.build(file);
        
        Assert.Equal(1, graph.services.Count);
        Assert.Contains("test-service-1", graph.ServiceMap);
        
        var unresolved = Assert.Contains("test-service-1", graph.Unresolved);
        Assert.Contains("test-db-1", unresolved);
        Assert.Contains("test-cache-1", unresolved);
        
        Assert.Single(graph.Unresolved);
        Assert.Equal(2, unresolved.Count);
    }
}