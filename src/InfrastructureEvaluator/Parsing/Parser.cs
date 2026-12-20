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
        
        return file;
    }
}