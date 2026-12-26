# Security

TouchDeck is beta software and is not digitally signed or independently security audited at this time. A warning from Windows or an antivirus product should be evaluated on its merits; do not disable protections to run the application.

## Expected application behavior

- Configuration and bundled resources are stored under the current user's AppData.
- The application accesses native Windows APIs for input, window/process monitoring, audio and hardware measurements.
- User-configured macros may send keyboard input or launch applications. Automatic external triggers are disabled by default and limited to supported workflows.
- Opt-in Windows startup writes to the current user's Run registry key.
- The optional browser player and connector use local loopback services; optional YouTube metadata requests contact YouTube.
- Updates are optional and use a user-configured HTTPS manifest. Installation is manual.
- The BeamNG integration receives user-configured local UDP telemetry. The manual ping tool contacts only the selected destination.
- The optional system-wide EQ creates its managed filter and edits a selected Equalizer APO configuration after user confirmation.

These are intended behaviors, not a guarantee of security. Do not import an untrusted profile or run an unfamiliar macro.

## Reporting issues

For general bugs, use the public issue template. For a potential vulnerability, do not publish exploit details, private files, credentials, or personal data in a public issue. Request a private reporting channel from the repository maintainer and provide reproducible, sanitized information there.

If a security product reports an issue, share its detection name, the SHA-256 of the specific file, the version and relevant sanitized evidence. Do not assume that a detection is either correct or a false positive without investigation.
