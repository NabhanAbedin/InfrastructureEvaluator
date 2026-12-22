using YamlDotNet.Serialization;

namespace InfrastructureEvaluator.Parsing;

public class ServiceSettings
{
    [YamlMember(Alias = "image")]
    public string? ImageName  {get; set;}
    
    [YamlIgnore]
    public List<string> DependedOnServices { get; set; } = new();
    
    [YamlMember(Alias = "depends_on")]
    public object? RawDependsOn { get; set; }
    
}