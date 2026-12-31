using System.Text;
using System.Text.Json;
using VopLab;

try
{
    switch (args)
    {
        case ["run", var fixture]:
            Write(ScenarioRunner.Run(ScenarioRunner.Read(fixture)));
            return 0;
        case ["run", var fixture, "--policy", var policy]:
            Write(ScenarioRunner.Run(ScenarioRunner.Read(fixture), PolicyProfile.Parse(policy)));
            return 0;
        case ["shadow-rollout", var fixture]:
            Write(ShadowRollout.Demo(ScenarioRunner.Read(fixture)));
            return 0;
        case ["rollback-replay", var fixture]:
            Write(RollbackReplay.Run(RollbackReplay.Read(fixture)));
            return 0;
        case ["rollback-replay", var fixture, "--primary-only"]:
            Write(RollbackReplay.Run(RollbackReplay.Read(fixture), includeShadow: false));
            return 0;
        case ["matrix"]:
            Write(PolicyProfile.Profiles);
            return 0;
        case ["names", var labelFile]:
            Write(NameStudy.Compare(NameStudy.Read(labelFile)));
            return 0;
        case ["demo", var folder, var output]:
            var scenarios = Directory.GetFiles(folder, "*.json")
                .Where(path => !path.EndsWith(".expected.json", StringComparison.Ordinal))
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(ScenarioRunner.Read).ToArray();
            if (scenarios.Length == 0)
                throw new InvalidDataException("The demo requires at least one scenario.");
            if (scenarios.Select(scenario => scenario.Id).Distinct(StringComparer.Ordinal).Count() != scenarios.Length)
                throw new InvalidDataException("Demo scenario IDs must be unique.");
            var nameFile = Path.Combine(folder, "names", "pairs.json");
            var rollbackFile = Path.Combine(folder, "rollout", "rollback-payee.json");
            var dataset = new
            {
                Profiles = PolicyProfile.Profiles,
                Runs = (from profile in PolicyProfile.Profiles
                        from scenario in scenarios
                        select ScenarioRunner.Run(scenario, profile)).ToArray(),
                Names = NameStudy.Compare(NameStudy.Read(nameFile)),
                Rollback = File.Exists(rollbackFile) ? RollbackReplay.Run(RollbackReplay.Read(rollbackFile)) : null
            };
            using (var stream = typeof(ScenarioRunner).Assembly.GetManifestResourceStream("VopLab.Demo")!)
            using (var reader = new StreamReader(stream))
            {
                var page = reader.ReadToEnd().Replace("/*__DATA__*/",
                    JsonSerializer.Serialize(dataset, ScenarioRunner.Json), StringComparison.Ordinal);
                File.WriteAllText(output, page, new UTF8Encoding(false));
            }
            return 0;
        default:
            Console.Error.WriteLine("Usage: VopLab run <scenario.json> [--policy <id>] | shadow-rollout <scenario.json> | rollback-replay <fixture.json> [--primary-only] | matrix | names <pairs.json> | demo <fixture-directory> <output.html>");
            return 2;
    }
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or
    JsonException or ArgumentException or InvalidDataException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

static void Write<T>(T value) => Console.WriteLine(JsonSerializer.Serialize(value, ScenarioRunner.Json));
