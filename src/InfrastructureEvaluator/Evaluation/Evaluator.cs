using InfrastructureEvaluator.Graph;
using InfrastructureEvaluator.Patterns;
using InfrastructureEvaluator.Parsing;
using InfrastructureEvaluator.Models;

namespace InfrastructureEvaluator.Evaluation;

public class Evaluator
{
    public static List<Observation> Evaluate(string filename)
    {
        var file = Parser.parse(filename);
        var graph = Builder.build(file);
        var observations = MissingDependencyRule.judge(graph);

        return observations;
    }
}