namespace InfrastructureEvaluator.Parsing;

public class InfraFile
{   
    public string FileName { get; set; }
    public Dictionary<string, ServiceSettings> ServiceSettingsMap { get; } = new();

    public InfraFile(string fileName)
    {
        FileName = fileName;
    }
}