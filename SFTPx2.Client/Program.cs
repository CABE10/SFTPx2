using System.Diagnostics;
using SFTPx2;

try
{
    var options = new Options(args, "--openssh-dir", "--host", "--user", "--port", "--identity", "--known-hosts");
    string directory = options.Require("--openssh-dir");
    string sftp = Options.Executable(directory, "sftp");
    string ssh = Options.Executable(directory, "ssh");
    string host = Options.Name(options.Require("--host"), "host");
    string user = Options.Name(options.Require("--user"), "user");
    string identity = Options.FilePath(options.Require("--identity"));
    string knownHosts = Options.FilePath(options.Require("--known-hosts"));
    int port = options.Port();

    if (options.Arguments.Count < 1)
        throw new ArgumentException("Specify put, get, or ls.");

    string operation = options.Arguments[0];
    string command = operation switch
    {
        "put" when options.Arguments.Count == 3 =>
            "put " + Quote(Options.FilePath(options.Arguments[1])) + " " + Quote(options.Arguments[2]),
        "get" when options.Arguments.Count == 3 =>
            "get " + Quote(options.Arguments[1]) + " " + Quote(Path.GetFullPath(options.Arguments[2])),
        "ls" when options.Arguments.Count == 2 => "ls " + Quote(options.Arguments[1]),
        "ls" when options.Arguments.Count == 1 => "ls",
        _ => throw new ArgumentException("Use put <local> <remote>, get <remote> <local>, or ls [remote].")
    };

    if (options.LegacySignatures)
        Console.Error.WriteLine("Warning: the older OpenSSH signature profile is not intended for production.");

    var start = Options.Process(sftp);
    start.RedirectStandardInput = true;
    string signature = Options.Signature(options.LegacySignatures);
    string[] arguments =
    [
        "-b", "-", "-F", "none", "-S", ssh, "-P", port.ToString(),
        "-o", "BatchMode=yes",
        "-o", "StrictHostKeyChecking=yes",
        "-o", "GlobalKnownHostsFile=none",
        "-o", "UpdateHostKeys=no",
        "-o", "VerifyHostKeyDNS=no",
        "-o", "UserKnownHostsFile=" + Options.ConfigValue(knownHosts),
        "-o", "IdentityFile=" + Options.ConfigValue(identity),
        "-o", "IdentitiesOnly=yes",
        "-o", "PreferredAuthentications=publickey",
        "-o", "KexAlgorithms=mlkem768x25519-sha256",
        "-o", "HostKeyAlgorithms=" + signature,
        "-o", "PubkeyAcceptedAlgorithms=" + signature,
        "-o", "Ciphers=aes256-gcm@openssh.com,chacha20-poly1305@openssh.com",
        user + "@" + host
    ];
    foreach (string argument in arguments)
        start.ArgumentList.Add(argument);

    using Process process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the SFTP client.");
    await process.StandardInput.WriteLineAsync(command);
    process.StandardInput.Close();
    await process.WaitForExitAsync();
    return process.ExitCode;
}
catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static string Quote(string value)
{
    if (string.IsNullOrEmpty(value) || value[0] == '-' || value.IndexOfAny(['\r', '\n', '\0', '*', '?', '[', ']']) >= 0)
        throw new ArgumentException("A path contains unsupported characters.");
    return "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
}
