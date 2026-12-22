using System.Data;
using InfrastructureEvaluator.Parsing;
using InfrastructureEvaluator.Graph;
using InfrastructureEvaluator.Models;
using InfrastructureEvaluator.Patterns;

namespace InfrastructureEvaluator.Tests.Patterns;

public class MissingDependencyRuleTest
{
    [Fact]
    public void Judge_OneMissingDependency_ReturnsOneObservation()
    {
        var file = new InfraFile();
        file.FileName = "test.yaml";
        
        var serviceOne = new ServiceSettings();
        serviceOne.ImageName = "test-service-1";
        serviceOne.DependedOnServices.Add("test-db-1");
        
        
        file.ServiceSettingsMap.Add("test-service-1", serviceOne);
        
        var graph = Builder.build(file);
        
        var observations = MissingDependencyRule.judge(graph);
        var observation = Assert.Single(observations);
        
        Assert.Equal(ObservationType.MissingDependency, observation.observationType);
        Assert.Equal("test-service-1", observation.service);
        Assert.Equal(Severity.High, observation.severity);
        Assert.Contains("test-db-1", observation.evidence);

    }

    [Fact]
    public void Judge_NoMissingDependencies_ReturnsNoObservations()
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
        
        var observations = MissingDependencyRule.judge(graph);
        Assert.Equal(0,observations.Count);
        
    }

    [Fact]
    public void Judge_MissingDependenciesAcrossServices_ReturnsOneObservationPerMissingName()
    {
        var file = new InfraFile();
        file.FileName = "test.yaml";
        
        var serviceOne = new ServiceSettings();
        serviceOne.ImageName = "test-service-1";
        serviceOne.DependedOnServices.Add("test-db-1");
        serviceOne.DependedOnServices.Add("test-cache-1");
        
        
        var serviceTwo = new ServiceSettings();
        serviceTwo.ImageName = "test-service-2";
        serviceTwo.DependedOnServices.Add("test-cache-1");
        
        
        file.ServiceSettingsMap.Add("test-service-1", serviceOne);
        file.ServiceSettingsMap.Add("test-service-2", serviceTwo);
        
        var graph = Builder.build(file);
        var observations = MissingDependencyRule.judge(graph);
        
        Assert.Collection(observations,
            first =>
            {
                Assert.Equal(ObservationType.MissingDependency, first.observationType);
                Assert.Equal("test-service-1", first.service);
                Assert.Equal(Severity.High, first.severity);
                Assert.Contains("test-db-1", first.evidence);
            },
            second =>
            {
                Assert.Equal(ObservationType.MissingDependency, second.observationType);
                Assert.Equal("test-service-1", second.service);
                Assert.Equal(Severity.High, second.severity);
                Assert.Contains("test-cache-1", second.evidence);
            },
            third =>
            {
                Assert.Equal(ObservationType.MissingDependency, third.observationType);
                Assert.Equal("test-service-2", third.service);
                Assert.Equal(Severity.High, third.severity);
                Assert.Contains("test-cache-1", third.evidence);
            }
            );
    }
}