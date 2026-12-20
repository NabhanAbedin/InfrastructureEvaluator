namespace InfrastructureEvaluator.Parsing;

public class ServiceSettings
{
    public string ImageName  {get; set;}
    public List<string> DependedOnServices { get; } = new();
}