using System.Text;
using System.Text.Json;
using VopLab;

try
{
    switch (args)
    {
        case ["run", var fixture]:
            Console.WriteLine(JsonSerializer.Serialize(ScenarioRunner.Run(ScenarioRunner.Read(fixture)),
                ScenarioRunner.Json));
            return 0;
        case ["demo", var folder, var output]:
            var scenarios = Directory.GetFiles(folder, "*.json")
                .Where(path => !path.EndsWith(".expected.json", StringComparison.Ordinal))
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => ScenarioRunner.Run(ScenarioRunner.Read(path))).ToArray();
            if (scenarios.Length == 0)
                throw new InvalidDataException("The demo requires at least one scenario.");
            using (var stream = typeof(ScenarioRunner).Assembly.GetManifestResourceStream("VopLab.Demo")!)
            using (var reader = new StreamReader(stream))
            {
                var page = reader.ReadToEnd().Replace("/*__DATA__*/",
                    JsonSerializer.Serialize(scenarios, ScenarioRunner.Json), StringComparison.Ordinal);
                File.WriteAllText(output, page, new UTF8Encoding(false));
            }
            return 0;
        default:
            Console.Error.WriteLine("Usage: VopLab run <scenario.json> | demo <fixture-directory> <output.html>");
            return 2;
    }
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or
    JsonException or ArgumentException or InvalidDataException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}
