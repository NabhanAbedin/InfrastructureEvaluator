using InfrastructureEvaluator.Parsing;
using InfrastructureEvaluator.Graph;

var file = Parser.parse("/Users/nabhanabedin/NabhanAbedin/InfrastructureEvaluator/Examples/Architecture/two-tier.yaml");
var graph = Builder.build(file);
Console.WriteLine(graph);
