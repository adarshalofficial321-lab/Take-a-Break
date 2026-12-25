# Take a Break 9

A personal daily limit for YouTube Shorts and Instagram Reels across connected Windows and Android devices.

## Install

- [Windows installer](Release/Take%20a%20Break%20Setup.exe) for Windows 10 and 11. The installer is unsigned. Exit any previous copy before setup.
- [Android APK](Release/Take%20a%20Break.apk) for Android 8 or newer. Review the Accessibility disclosure before enabling monitoring. Keep Play Protect enabled.
- [SHA-256 checksums](SHA256SUMS.txt) and [setup instructions](START-HERE.txt).

Sign in, then connect each device you want counted. Offline devices can temporarily exceed the shared limit. Daily resets and the 10 PM to 7 AM break use India time. Detection depends on app and browser layouts.

## Development

Run `node account-test.mjs` and `node test.mjs` from the repository root with Node 22. They use local test stores. On Windows, `verify-autoexit.ps1` checks the optional automatic exit feature using test processes.

Build on Windows with .NET Framework 4.x, JDK 17 in `tools/jdk17*`, Android build tools in `tools/android-15`, the API 35 platform jar in `tools/android-35`, and Inno Setup 6 in `tools/inno`. Provide a private Android signing keystore at `tools/private.p12` and its password file at `tools/private.txt` locally. Keep both outside version control. Updates to an existing Android installation require the original signing key.

Run `./build.ps1` and then `./package-release.ps1` from PowerShell. Only the two files in Release are intended for installation.

## Sync

The [account service](https://reelguard-sync-6b2d47.netlify.app/) runs on Netlify Functions and Blobs. Deploy from the server directory with public as its publish directory. The legacy sync function uses the REELGUARD_DIGEST environment variable. Keep deployment state and credentials out of Git.
