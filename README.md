Following the December 2026 disclosures of mathematical weaknesses in widely used 256-bit elliptic curves like NIST P-256, government agencies and major technology providers accelerated deprecation timelines for classical public-key algorithms and mandated immediate adoption of post-quantum and hybrid standards (such as NIST's ML-KEM, ML-DSA, and SLH-DSA alongside stronger classical fallbacks like P-384).

### SFTPx2
**SFTPx2** provides C# client (`sftpx2`) and server (`sftpx2d`) applications for Secure File Transfer Protocol. They use OpenSSH for the secure connection and file transfer.

The applications require hybrid key exchange, hybrid signatures, pinned identities, and strong encryption. Connections that do not meet those requirements are rejected. OpenSSH handles the network protocol and encryption.

### Requirements

- .NET 10.
- OpenSSH client and server executables supporting `mlkem768x25519-sha256` and `ssh-mldsa44-ed25519`.
- An existing operating system account for the SFTP user.
- A host key, an authorized keys file, and a client identity using the hybrid signature algorithm.
- A known hosts file containing the server's verified public host key. Verify the key through a trusted channel before adding it.

The server requires the privileges needed by OpenSSH to authenticate the account and confine it to the root directory. Protect the host key and authorized keys file from modification by the SFTP account. The root directory and its parents must meet OpenSSH ownership and permission requirements. Give the account access only to the intended files inside the root.

### Server

Run the server with paths to the OpenSSH installation, root directory, host private key, and authorized keys file:

```text
sftpx2d --openssh-dir <directory> --user <account> --root <directory> --host-key <file> --authorized-keys <file> --listen <ip-address> --port <port>
```

The default listen address is `127.0.0.1` and the default port is `2222`. The server allows only the specified account and public key authentication. It runs OpenSSH in the foreground with SFTP only and forwarding disabled.

### Client

Run the client with the OpenSSH directory, server address, account, identity file, and known hosts file:

```text
sftpx2 --openssh-dir <directory> --host <host> --user <account> --identity <file> --known-hosts <file> --port <port> put <local-file> <remote-file>
sftpx2 --openssh-dir <directory> --host <host> --user <account> --identity <file> --known-hosts <file> --port <port> get <remote-file> <local-file>
sftpx2 --openssh-dir <directory> --host <host> --user <account> --identity <file> --known-hosts <file> --port <port> ls [remote-directory]
```

The default port is `2222`. The client uses noninteractive public key authentication. An encrypted identity must be available through an SSH agent. Paths containing wildcard characters or line breaks are not supported.

### Windows preview

The Windows OpenSSH 10.4 preview uses a hybrid signature name that is different from the name used by OpenSSH 10.6. Add `--legacy-signatures` to both applications when using that profile. Both ends must support the same profile. The older version lacks later security fixes.
