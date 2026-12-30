# GMod Addon Installer

This program allows you to easily and simply install Steam Workshop add-ons on your Garry's Mod, even if your Garry's Mod is not the Steam version. The app downloads each item with SteamCMD, unpacks it into `garrysmod/addons` and names the folder after the addon title.

## Requirements

- Windows with .NET Framework 4.8

## Usage

1. Run `GmodAddonInstaller.exe`.
2. Click **Browse...** and select the game base folder, the one that contains `garrysmod`.
3. Paste one ID or link per line, for example `105982362`.
4. Click **Install** and follow the progress in the activity log.

SteamCMD is downloaded on first use, so the first installation takes longer.

## Build and test

    dotnet build src/GmodAddonInstaller -c Release
    dotnet test tests/GmodAddonInstaller.Tests

## License

Released under the MIT License. The LZMA decoder in `third_party/lzma` is in the public domain.
