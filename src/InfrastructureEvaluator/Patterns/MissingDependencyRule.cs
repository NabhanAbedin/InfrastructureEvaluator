using InfrastructureEvaluator.Models;
using InfrastructureEvaluator.Graph;

namespace InfrastructureEvaluator.Patterns;

public class MissingDependencyRule
{
    public static List<Observation> judge(InfrastructureGraph infrastructureGraph)
    {
        var observationList = new List<Observation>();
        foreach (var unresolved in infrastructureGraph.Unresolved)
        {
            foreach (var unresolvedListValue in unresolved.Value)
            {
                var observation = new Observation(ObservationType.MissingDependency, unresolved.Key,
                    $"{unresolved.Key} is depending on {unresolvedListValue}, however {unresolvedListValue} is not defined in the design.",
                    $"services.{unresolved.Key}.depends_on contains '{unresolvedListValue}'", Severity.High);
            
                observationList.Add(observation);
            }
        }

        return observationList;
    }
}