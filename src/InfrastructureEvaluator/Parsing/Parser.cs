using System.IO;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace InfrastructureEvaluator.Parsing;

public class Parser
{

    public static InfraFile parse(string fileName)
    {
        var file = new InfraFile(fileName);
        



        return file;
    }
}