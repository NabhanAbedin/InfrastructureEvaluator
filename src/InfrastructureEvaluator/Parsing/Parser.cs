using System.IO;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace InfrastructureEvaluator.Parsing;

public class Parser
{

    public static InfraFile parse(string fileName)
    {
        var yaml = File.ReadAllText(fileName);
        var deserializer = new DeserializerBuilder()
            .IgnoreUnmatchedProperties()
            .Build();
        InfraFile file = deserializer.Deserialize<InfraFile>(yaml);
        file.FileName = fileName;

        foreach (var service in file.ServiceSettingsMap)
        {
            var list = BuildDependsOn(service.Value.RawDependsOn);
            service.Value.DependedOnServices = list;
        }
        
        return file;
    }

    private static List<string> BuildDependsOn(object rawDependsOn)
    {
        if (rawDependsOn is null) return new List<string>();
        
        
        List<string> dependedOnList = new();
        
        if (rawDependsOn is List<Object> list)
        {
            foreach (var rawOutput in list)
            {
                dependedOnList.Add(rawOutput.ToString());
            }
        }
        else if (rawDependsOn is Dictionary<object, object> map)
        {
            foreach (var rawOutput in map)
            {
                if (rawOutput.Key is string serviceName)
                {
                    dependedOnList.Add(serviceName);
                }
                else
                {
                    throw new InvalidOperationException(
                        "Each service in depends_on must be a plain name.");
                }
            }
        }
        else
        {
            throw new InvalidOperationException("depends on must be a list or a map.");
        }
        
        return dependedOnList;
    }
}