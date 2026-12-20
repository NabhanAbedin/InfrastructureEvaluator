namespace InfrastructureEvaluator.Models;

public record Observation(ObservationType observationType, string service, string message, string evidence, Severity severity);