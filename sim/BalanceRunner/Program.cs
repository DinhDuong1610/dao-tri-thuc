using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using DaoTriThuc.Domain.Combat.Core;

namespace DaoTriThuc.BalanceRunner
{
    public static class Program
    {
        public static int Main(string[] args) => Run(args, Console.Out);

        public static int Run(string[] args, TextWriter output)
        {
            try
            {
                if (args.Length == 2 && args[0] == "--audit")
                {
                    return Audit.Replay(File.ReadAllText(args[1]), output) ? 0 : 1;
                }

                if (args.Length == 2 && args[0] == "--matrix" && args[1] == "default")
                {
                    var config = CombatConfig.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "combat.json")));
                    var rows = Matrix.Generate(config, new uint[] { 1, 42, 846 }, Enumerable.Range(0, 9).ToArray());
                    output.WriteLine($"Config {config.ConfigVersion}, {config.TickMs} ms/tick");
                    output.WriteLine("Seed Barracks Workshop% Strategy Met Result HP Fee Ticks");
                    foreach (var row in rows)
                    {
                        output.WriteLine(row);
                    }

                    bool passed = Matrix.Check(config, rows, output);
                    output.WriteLine($"{rows.Length} attempts: {(passed ? "PASS" : "FAIL")}");
                    return passed ? 0 : 1;
                }

                output.WriteLine("Usage: BalanceRunner --matrix default | --audit <log.json>");
                return 2;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or
                InvalidDataException or FormatException or ArgumentException or InvalidOperationException or
                System.Collections.Generic.KeyNotFoundException or OverflowException)
            {
                output.WriteLine($"Error: {e.Message}");
                return 2;
            }
        }
    }
}
