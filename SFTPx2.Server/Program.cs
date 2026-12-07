using System.Diagnostics;
using System.Net;
using System.Text;
using SFTPx2;

try
{
    var options = new Options(args, "--openssh-dir", "--user", "--root", "--host-key", "--authorized-keys", "--listen", "--port");
    if (options.Arguments.Count != 0)
        throw new ArgumentException("Unexpected arguments.");

    string sshd = Options.Executable(options.Require("--openssh-dir"), "sshd");
    string user = Options.Name(options.Require("--user"), "user");
    string root = Path.GetFullPath(options.Require("--root"));
    if (!Directory.Exists(root))
        throw new ArgumentException("Root directory not found: " + root);
    if (OperatingSystem.IsWindows() && root.StartsWith(@"\\", StringComparison.Ordinal))
        throw new ArgumentException("The root directory must be on a local drive.");
    string hostKey = Options.FilePath(options.Require("--host-key"));
    string authorizedKeys = Options.FilePath(options.Require("--authorized-keys"));
    string listen = options.Get("--listen", "127.0.0.1");
    if (!IPAddress.TryParse(listen, out _))
        throw new ArgumentException("Listen address must be an IP address.");
    int port = options.Port();
    string signature = Options.Signature(options.LegacySignatures);
    if (options.LegacySignatures)
        Console.Error.WriteLine("Warning: the older OpenSSH signature profile is not intended for production.");

    string config = string.Join('\n',
        "Port " + port,
        "PidFile none",
        "ListenAddress " + listen,
        "HostKey " + Options.ConfigValue(hostKey),
        "AuthorizedKeysFile " + Options.ConfigValue(authorizedKeys),
        "ChrootDirectory " + Options.ConfigValue(root),
        "AllowUsers " + user,
        "AuthenticationMethods publickey",
        "PubkeyAuthentication yes",
        "PasswordAuthentication no",
        "KbdInteractiveAuthentication no",
        "PermitEmptyPasswords no",
        "PermitRootLogin no",
        "StrictModes yes",
        "PermitTTY no",
        "PermitTunnel no",
        "PermitUserRC no",
        "PermitUserEnvironment no",
        "DisableForwarding yes",
        "X11Forwarding no",
        "KexAlgorithms mlkem768x25519-sha256",
        "HostKeyAlgorithms " + signature,
        "PubkeyAcceptedAlgorithms " + signature,
        "Ciphers aes256-gcm@openssh.com,chacha20-poly1305@openssh.com",
        "Subsystem sftp internal-sftp",
        "ForceCommand internal-sftp",
        "");

    string configPath = Path.Combine(Path.GetTempPath(), "sftpx2d-" + Guid.NewGuid().ToString("N") + ".conf");
    try
    {
        var fileOptions = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows())
            fileOptions.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        using (var stream = new FileStream(configPath, fileOptions))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            await writer.WriteAsync(config);

        var check = Options.Process(sshd);
        check.ArgumentList.Add("-t");
        check.ArgumentList.Add("-f");
        check.ArgumentList.Add(configPath);
        using (Process validation = Process.Start(check) ?? throw new InvalidOperationException("Could not check the server configuration."))
        {
            await validation.WaitForExitAsync();
            if (validation.ExitCode != 0)
                return validation.ExitCode;
        }

        var start = Options.Process(sshd);
        foreach (string argument in new[] { "-D", "-e", "-f", configPath })
            start.ArgumentList.Add(argument);
        using Process server = Process.Start(start) ?? throw new InvalidOperationException("Could not start the SFTP server.");
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            if (!server.HasExited)
                server.Kill(entireProcessTree: true);
        };
        await server.WaitForExitAsync();
        return server.ExitCode;
    }
    finally
    {
        File.Delete(configPath);
    }
}
catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}
