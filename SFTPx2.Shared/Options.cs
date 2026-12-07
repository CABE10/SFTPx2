using System.Diagnostics;

namespace SFTPx2;

internal sealed class Options
{
    private readonly Dictionary<string, string> values = new(StringComparer.Ordinal);
    public List<string> Arguments { get; } = [];
    public bool LegacySignatures { get; private set; }

    public Options(string[] args, params string[] permitted)
    {
        var allowed = new HashSet<string>(permitted, StringComparer.Ordinal);
        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            if (arg == "--legacy-signatures")
            {
                if (LegacySignatures)
                    throw new ArgumentException("Duplicate option: " + arg);
                LegacySignatures = true;
            }
            else if (arg.StartsWith("--", StringComparison.Ordinal))
            {
                if (!allowed.Contains(arg) || i + 1 == args.Length)
                    throw new ArgumentException("Invalid option: " + arg);
                if (!values.TryAdd(arg, args[++i]))
                    throw new ArgumentException("Duplicate option: " + arg);
            }
            else
            {
                Arguments.Add(arg);
            }
        }
    }

    public string Require(string name) =>
        values.TryGetValue(name, out string? value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new ArgumentException("Missing option: " + name);

    public string Get(string name, string fallback) =>
        values.TryGetValue(name, out string? value) ? value : fallback;

    public int Port()
    {
        string value = Get("--port", "2222");
        return int.TryParse(value, out int port) && port is >= 1 and <= 65535
            ? port
            : throw new ArgumentException("Port must be between 1 and 65535.");
    }

    public static string FilePath(string value)
    {
        string path = Path.GetFullPath(value);
        if (!File.Exists(path))
            throw new ArgumentException("File not found: " + path);
        return path;
    }

    public static string ConfigValue(string value)
    {
        if (value.IndexOfAny(['\r', '\n', '"', '%', '$', '\0']) >= 0)
            throw new ArgumentException("A configuration value contains unsupported characters.");
        return "\"" + value + "\"";
    }

    public static string Name(string value, string description)
    {
        if (value.Length == 0 || value[0] == '-' ||
            value.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '.' and not '-' and not '_'))
            throw new ArgumentException("Invalid " + description + ".");
        return value;
    }

    public static string Executable(string directory, string name)
    {
        string path = Path.Combine(Path.GetFullPath(directory), name + (OperatingSystem.IsWindows() ? ".exe" : ""));
        return FilePath(path);
    }

    public static string Signature(bool legacySignatures) =>
        legacySignatures ? "ssh-mldsa44-ed25519@openssh.com" : "ssh-mldsa44-ed25519";

    public static ProcessStartInfo Process(string executable)
    {
        return new ProcessStartInfo(executable) { UseShellExecute = false };
    }
}
