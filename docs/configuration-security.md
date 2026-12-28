# OpenPOS Server configuration security

OpenPOS Server stores its persistent configuration in the per-user application
configuration directory:

- Windows: `%APPDATA%\\OpenPOS\\Server\\config.dat`
- Linux and other Unix-like systems: `$XDG_CONFIG_HOME/openpos/server/config.dat`,
  or `~/.config/openpos/server/config.dat` when `XDG_CONFIG_HOME` is unset.

The file is encrypted at rest. OpenPOS does not implement its own cipher:

- **Windows:** Windows Data Protection API (DPAPI), scoped to the current user.
  The protected configuration is bound to the Windows user profile and machine.
  Copying only `config.dat` to another PC or another Windows account will not
  make it decryptable.
- **Linux/Unix:** AES-256-GCM using a randomly generated per-user key stored in
  `config.key`. The configuration directory is restricted to the current user
  (0700), and the key/config files are restricted to the current user (0600).

The Windows DPAPI choice is intentionally CurrentUser rather than LocalMachine:
it prevents other ordinary accounts on the same PC from automatically using
the same protected configuration. A Windows service must therefore run under
the same dedicated account that owns and created the configuration.

## Important operational notes

- Back up the configuration and its protection context together. A Windows
  DPAPI-protected file is not a portable backup; reinstalling Windows or
  changing the owning account can make it unrecoverable.
- On Linux, back up both `config.dat` and `config.key`. Losing the key makes
  the configuration unrecoverable.
- Encryption at rest does not protect against malware or an administrator
  who already controls the running machine/account.
- Never print database connection strings, passwords, decrypted configuration,
  or encryption keys to logs or the console.
- The server's setup flow should validate database settings before saving them.

The storage implementation is in
`src/OpenPOS.Server/Configuration/ServerConfigurationStore.cs`.
