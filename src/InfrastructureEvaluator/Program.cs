using InfrastructureEvaluator.Evaluation;
using YamlDotNet.Core;

public class Program
{
    public static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Need an argument.");
            return;
        }

        foreach (var path in args)
        {
            try
            {
                var observations = Evaluator.Evaluate(path);
                if (observations.Count != 0)
                {
                    Console.WriteLine("obervations:");
                    foreach (var observation in observations)
                    {
                        Console.WriteLine($"obervation: {observation}");
                    }
                }
                else
                {
                    Console.WriteLine("No implementation rule was broken.");
                }
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"Invalid operation: {ex.Message}");
            }

            catch (FileNotFoundException ex)
            {
                Console.WriteLine($"File not found: {ex.Message}");
            }

            catch (DirectoryNotFoundException ex)
            {
                Console.WriteLine($"Directory doesn't exist {ex.Message}");
            }

            catch (SemanticErrorException ex)
            {
                Console.WriteLine($"Semantic error {ex.Message}");
            }
        }
    }
}


