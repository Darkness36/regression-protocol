using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RegressionProtocol.DebugTools
{
    /// <summary>
    /// Registry of console commands. Any system can register commands:
    ///   DebugCommands.Register("give", "give skill &lt;id&gt;", args => { ...; return "done"; });
    /// The handler gets the arguments after the command name and returns text to print.
    /// </summary>
    public static class DebugCommands
    {
        public class Command
        {
            public string Name;
            public string Help;
            public Func<string[], string> Handler;
        }

        private static readonly Dictionary<string, Command> Commands =
            new Dictionary<string, Command>(StringComparer.OrdinalIgnoreCase);

        public static IEnumerable<Command> All => Commands.Values.OrderBy(c => c.Name);

        public static void Register(string name, string help, Func<string[], string> handler)
        {
            Commands[name] = new Command { Name = name, Help = help, Handler = handler };
        }

        public static void Unregister(string name)
        {
            Commands.Remove(name);
        }

        public static string Execute(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            var parts = Tokenize(input);
            var name = parts[0];
            var args = parts.Skip(1).ToArray();

            if (!Commands.TryGetValue(name, out var cmd))
                return $"Unknown command '{name}'. Type 'help'.";

            try
            {
                return cmd.Handler(args) ?? string.Empty;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return $"Error running '{name}': {ex.Message}";
            }
        }

        public static IEnumerable<string> Suggest(string prefix)
        {
            if (string.IsNullOrWhiteSpace(prefix)) return Enumerable.Empty<string>();
            return Commands.Keys
                .Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .OrderBy(k => k);
        }

        // Splits on spaces but keeps "quoted strings" together.
        private static List<string> Tokenize(string input)
        {
            var result = new List<string>();
            var current = new System.Text.StringBuilder();
            var inQuotes = false;

            foreach (var c in input.Trim())
            {
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                    continue;
                }

                if (char.IsWhiteSpace(c) && !inQuotes)
                {
                    if (current.Length > 0)
                    {
                        result.Add(current.ToString());
                        current.Clear();
                    }
                    continue;
                }

                current.Append(c);
            }

            if (current.Length > 0) result.Add(current.ToString());
            return result;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Commands.Clear();
        }
    }
}
