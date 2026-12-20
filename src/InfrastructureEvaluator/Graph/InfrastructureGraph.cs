namespace InfrastructureEvaluator.Graph;

public class InfrastructureGraph
{
    public Dictionary<string, ServiceNode> ServiceMap { get; } = new();
    public Dictionary<string, List<string>> Unresolved { get; } = new();

    public List<ServiceNode> services { get; } = new();


    public void addToService(string name)
    {
        var node = new ServiceNode(name);
        ServiceMap.Add(name, node);
        
        services.Add(node);
    }

    public bool linkNode(string nodeName, string linkName)
    {
        if (!ServiceMap.ContainsKey(linkName)) return false;
        
        ServiceMap[nodeName].DependsOnServices.Add(ServiceMap[linkName]);
        return true;
    }

    public void markUnresolved(string nodeName, string linkName)
    {
        if (!Unresolved.ContainsKey(nodeName)) Unresolved[nodeName] = new List<string>();
        Unresolved[nodeName].Add(linkName);
    }
}