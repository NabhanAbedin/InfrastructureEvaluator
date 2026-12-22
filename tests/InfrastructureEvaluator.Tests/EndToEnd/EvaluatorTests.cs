using InfrastructureEvaluator.Evaluation;
using InfrastructureEvaluator.Models;

namespace InfrastructureEvaluator.Tests.EndToEnd;

public class EvaluatorTests
{
    [Fact]
    public static void Evaluate_TwoTier_ReturnsNoObservations()
    {
        var path = Path.Combine(AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "Examples", "Architecture", "two-tier.yaml");

        var observations = Evaluator.Evaluate(path);
        Assert.Empty(observations);
    }
    
    [Fact]
    public static void Evaluate_TwoTierMissingDatabase_ReturnsOneMissingDependencyObservation()
    {
        var path = Path.Combine(AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "Examples", "Invalid", "two-tier-missing-db.yaml");
        
        var observations = Evaluator.Evaluate(path);
        Assert.Single(observations);
        
        Assert.Equal(ObservationType.MissingDependency, observations[0].observationType);
        Assert.Equal("app-service", observations[0].service);
        Assert.Equal(Severity.High, observations[0].severity);
        Assert.Contains("app-db", observations[0].evidence);
    }

    [Fact]
    public static void Evaluate_TwoTierFull_ReturnsNoObservations()
    {
        var path = Path.Combine(AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "Examples", "Architecture", "two-tier-full.yaml");
        
        var observations = Evaluator.Evaluate(path);
        Assert.Empty(observations);
    }
}