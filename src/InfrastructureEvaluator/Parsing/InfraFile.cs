using YamlDotNet.Serialization;

namespace InfrastructureEvaluator.Parsing;

public class InfraFile
{   
    public string? FileName { get; set; }
    
    [YamlMember(Alias = "services")]
    public Dictionary<string, ServiceSettings> ServiceSettingsMap { get; set; } = new();
}