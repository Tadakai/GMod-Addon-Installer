# GMod Addon Installer

This program allows you to easily and simply install Steam Workshop add-ons on your Garry's Mod, even if your Garry's Mod is not the Steam version. The app downloads each item with SteamCMD, unpacks it into `garrysmod/addons` and names the folder after the addon title.

## Requirements

- Windows with .NET Framework 4.8

## Usage

1. Run `GmodAddonInstaller.exe`.
2. Open **Settings**, click **Browse...** and select the game base folder, the one that contains `garrysmod`.
3. In **Install**, paste one ID or link per line, for example `105982362`. A preview shows the title and picture of each item.
4. Click **Install** and follow the progress in the status bar.

### Managing addons

- **My addons** shows every folder in `garrysmod/addons` and `garrysmod/addons_disabled`. Addons installed by this app show their Workshop title and picture. Enabled and disabled addons are listed in separate sections.
- Click **...** on an addon, or right-click it, to enable, disable, uninstall or add it to a pack.
- **Enable...**, **Disable...** and **Uninstall...** let you click several addons and apply the action to all of them.
- **Add to pack...** lets you click several addons, choose or type a pack name and add them all.
- Titles are saved locally. **Refresh** asks Steam for them again.
- **Disable** moves an addon to `garrysmod/addons_disabled`. **Enable** moves it back.
- **Uninstall** deletes the addon folder permanently.
- In **Packs**, click **+ New pack**, name it, click its addons and save. **Apply** enables the addons of the pack and disables all others.

### Settings

- **Theme** follows Windows by default, or stays light or dark. A change in Windows takes effect the next time the app starts.
- **Show the debug log** displays technical details of downloads and file changes. It is off by default.

Close the game before changing addons. Addons subscribed through Steam are not listed.

SteamCMD is downloaded on first use, so the first installation takes longer.

## Build and test

    dotnet build src/GmodAddonInstaller -c Release
    dotnet test tests/GmodAddonInstaller.Tests

Running the tests requires Windows.

## License

Released under the MIT License. The LZMA decoder in `third_party/lzma` is in the public domain.
