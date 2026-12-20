using YamlDotNet.Serialization;

namespace InfrastructureEvaluator.Parsing;

public class ServiceSettings
{
    [YamlMember(Alias = "image")]
    public string ImageName  {get; set;}
    [YamlMember(Alias = "depends_on")]
    public List<string> DependedOnServices { get; set; } = new();
}