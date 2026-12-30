namespace EInvoiceExplainer.Cli;

/// <summary>Parses arguments, checks the files and picks the exit code. Writes only to the given writers, so tests can call it.</summary>
internal static class CommandLine
{
    public const int Ok = 0;
    public const int ProblemsFound = 1;
    public const int CouldNotRun = 2;

    private const string Help = """
        Checks UBL 2.1 e-invoices against a subset of the EN 16931 rules and explains each problem.

        Usage: einvoice-explain <file or folder>... [options]

        Folders are searched for *.xml files, including subfolders.

        Options:
          --format text|json      Output format (default: text)
          --fail-on error|warning Lowest severity that gives exit code 1 (default: error)
          --max-size <MB>         Largest accepted file in megabytes (default: 20)
          --list-rules            List every rule that is checked
          --version               Show the version
          --help                  Show this help

        Exit codes:
          0  No problems at or above the --fail-on severity
          1  At least one invoice has a problem
          2  Could not run: wrong arguments, or a file or folder is missing, unreadable or empty
        """;

    private sealed record Options
    {
        public List<string> Paths { get; } = [];
        public bool Json { get; set; }
        public Severity FailOn { get; set; } = Severity.Error;
        public ValidatorOptions Limits { get; set; } = new();
    }

    /// <summary>A mistake the user can fix. Printed without a stack trace.</summary>
    private sealed class UsageException(string message) : Exception(message);

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
            {
                (args.Length == 0 ? error : output).WriteLine(Help);
                return args.Length == 0 ? CouldNotRun : Ok;
            }

            if (args.Contains("--version"))
            {
                output.WriteLine(Report.ToolVersion);
                return Ok;
            }

            if (args.Contains("--list-rules"))
            {
                foreach (var rule in EInvoiceValidator.Rules)
                    output.WriteLine($"{rule.Id,-10} {rule.Severity.ToString().ToLowerInvariant(),-8} {rule.Title}");
                return Ok;
            }

            var options = Parse(args);
            var files = FindFiles(options.Paths);
            var validator = new EInvoiceValidator(options.Limits);
            var results = files.Select(file => new CheckedFile(Display(file), validator.ValidateFile(file))).ToList();

            if (options.Json)
                Report.WriteJson(output, results);
            else
                Report.WriteText(output, results);

            return results.Any(r => r.Result.Findings.Any(f => f.Severity >= options.FailOn)) ? ProblemsFound : Ok;
        }
        catch (Exception e) when (e is UsageException or IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"einvoice-explain: {e.Message}");
            return CouldNotRun;
        }
    }

    /// <summary>Forward slashes everywhere, so reports look the same on Windows and Linux.</summary>
    private static string Display(string path) => Path.DirectorySeparatorChar == '\\' ? path.Replace('\\', '/') : path;

    private static Options Parse(string[] args)
    {
        var options = new Options();
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--format":
                    options.Json = Value() switch
                    {
                        "json" => true,
                        "text" => false,
                        var other => throw new UsageException($"Unknown format '{other}'. Use text or json."),
                    };
                    break;
                case "--fail-on":
                    options.FailOn = Value() switch
                    {
                        "error" => Severity.Error,
                        "warning" => Severity.Warning,
                        var other => throw new UsageException($"Unknown severity '{other}'. Use error or warning."),
                    };
                    break;
                case "--max-size":
                    var text = Value();
                    if (!int.TryParse(text, out var megabytes) || megabytes is < 1 or > 1024)
                        throw new UsageException($"'{text}' is not a valid size. Use a whole number of megabytes from 1 to 1024.");
                    options.Limits = options.Limits with { MaxBytes = megabytes * 1024L * 1024L };
                    break;
                case var option when option.StartsWith('-'):
                    throw new UsageException($"Unknown option '{option}'. Run with --help to see the options.");
                case var path:
                    options.Paths.Add(path);
                    break;
            }

            string Value() => ++i < args.Length ? args[i] : throw new UsageException($"{args[i - 1]} needs a value.");
        }

        return options.Paths.Count > 0 ? options : throw new UsageException("Give at least one file or folder.");
    }

    private static List<string> FindFiles(List<string> paths)
    {
        var files = new List<string>();
        foreach (var path in paths)
        {
            if (File.Exists(path))
            {
                files.Add(path);
            }
            else if (Directory.Exists(path))
            {
                var found = Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
                    .Where(f => Path.GetExtension(f).Equals(".xml", StringComparison.OrdinalIgnoreCase))
                    .Order(StringComparer.Ordinal)
                    .ToList();

                // A wrong folder must not look like a successful check in CI.
                if (found.Count == 0)
                    throw new UsageException($"No .xml files found in '{path}'.");
                files.AddRange(found);
            }
            else
            {
                throw new UsageException($"'{path}' does not exist.");
            }
        }

        return [.. files.Distinct()];
    }
}
