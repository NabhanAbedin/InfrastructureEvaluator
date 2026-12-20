using System.Runtime.CompilerServices;
using InfrastructureEvaluator.Parsing;

namespace InfrastructureEvaluator.Graph;

public class Builder
{
    public static InfrastructureGraph build(InfraFile file)
    {
        var graph = new InfrastructureGraph();
        buildNodes(graph, file);
        linkNodes(graph, file);
        
        return graph;
    }

    private static void buildNodes(InfrastructureGraph infrastructureGraph, InfraFile file)
    {
        foreach (var serviceSetting in file.ServiceSettingsMap)
        {
            infrastructureGraph.addToService(serviceSetting.Key);
        }
    }

    private static void linkNodes(InfrastructureGraph infrastructureGraph, InfraFile file)
    {
        foreach (var serviceSetting in file.ServiceSettingsMap)
        {
            foreach (var dependedOnService in serviceSetting.Value.DependedOnServices)
            {
                var res = infrastructureGraph.linkNode(serviceSetting.Key, dependedOnService);
                if (!res) infrastructureGraph.markUnresolved(serviceSetting.Key, dependedOnService);
            }
        }
    }
}