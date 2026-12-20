namespace InfrastructureEvaluator.Graph;

public class ServiceNode
{   
    public string Name { get; set; }
    public List<ServiceNode> DependsOnServices { get; } = new();

    public ServiceNode(string name)
    {
        Name = name;
    }
}