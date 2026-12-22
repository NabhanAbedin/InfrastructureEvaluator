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

        if (file is null)
        {
            throw new InvalidOperationException($"{fileName} is empty.");
        }
        
        file.FileName = fileName;
        
        if (file.ServiceSettingsMap is null)
        {
            throw new InvalidOperationException($"{fileName} contains no services.");
        }

        foreach (var service in file.ServiceSettingsMap)
        {
            if (service.Value is null)
            {
                throw new InvalidOperationException($"{service.Key} service is empty.");
            }
            var list = BuildDependsOn(service.Value.RawDependsOn);
            service.Value.DependedOnServices = list;
        }
        
        return file;
    }

    private static List<string> BuildDependsOn(object? rawDependsOn)
    {
        if (rawDependsOn is null) return new List<string>();
        List<string> dependedOnList = new();
        
        if (rawDependsOn is List<Object> list)
        {
            foreach (var rawOutput in list)
            {
                if (rawOutput is string serviceName)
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