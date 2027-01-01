using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GmodAddonInstaller.Core
{
    /// <summary>One addon folder, either enabled or disabled.</summary>
    public sealed class InstalledAddon
    {
        public string Name { get; set; }
        public string Folder { get; set; }
        /// <summary>Workshop ID, or null for addons added by hand.</summary>
        public string Id { get; set; }
        public bool Enabled { get; set; }
    }

    /// <summary>Lists, enables, disables and removes the addons of one game folder.</summary>
    public sealed class AddonLibrary
    {
        private readonly string enabled;
        private readonly string disabled;

        /// <summary>Opens the addons of the given Garry's Mod folder.</summary>
        public AddonLibrary(string gameFolder)
        {
            enabled = Path.Combine(gameFolder, "garrysmod", "addons");
            disabled = Path.Combine(gameFolder, "garrysmod", "addons_disabled");
        }

        /// <summary>Returns every addon folder, sorted by folder name.</summary>
        public List<InstalledAddon> List() =>
            Scan(enabled, true).Concat(Scan(disabled, false)).OrderBy(a => a.Name).ToList();

        /// <summary>Moves an addon to the enabled or disabled folder.</summary>
        public void SetEnabled(InstalledAddon addon, bool value)
        {
            if (addon.Enabled == value) return;
            var root = value ? enabled : disabled;
            var target = Path.Combine(root, addon.Name);
            if (Directory.Exists(target)) throw new IOException("Folder already exists: " + target);
            Directory.CreateDirectory(root);
            Trace.WriteLine("Moving " + addon.Folder + " to " + target);
            Directory.Move(addon.Folder, target);
            addon.Folder = target;
            addon.Enabled = value;
        }

        /// <summary>Deletes an addon folder permanently.</summary>
        public void Uninstall(InstalledAddon addon)
        {
            Trace.WriteLine("Deleting " + addon.Folder);
            Delete(new DirectoryInfo(addon.Folder));
        }

        /// <summary>
        /// Runs an action on each addon, continuing after failures.
        /// Returns one message for each addon that failed.
        /// </summary>
        public static List<string> ForEach(IEnumerable<InstalledAddon> addons, Action<InstalledAddon> action)
        {
            var errors = new List<string>();
            foreach (var addon in addons)
            {
                try { action(addon); }
                catch (IOException error) { errors.Add(addon.Name + ": " + error.Message); }
                catch (UnauthorizedAccessException error) { errors.Add(addon.Name + ": " + error.Message); }
            }
            return errors;
        }

        private static void Delete(DirectoryInfo folder)
        {
            // A linked folder is only unlinked, so the files it points to survive.
            if ((folder.Attributes & FileAttributes.ReparsePoint) == 0)
            {
                foreach (var child in folder.GetDirectories()) Delete(child);
                foreach (var file in folder.GetFiles())
                {
                    file.Attributes = FileAttributes.Normal;
                    file.Delete();
                }
            }
            folder.Delete();
        }

        private static IEnumerable<InstalledAddon> Scan(string root, bool isEnabled)
        {
            if (!Directory.Exists(root)) return Enumerable.Empty<InstalledAddon>();
            return Directory.GetDirectories(root).Select(folder => new InstalledAddon
            {
                Name = Path.GetFileName(folder),
                Folder = folder,
                Id = ReadId(folder),
                Enabled = isEnabled
            });
        }

        private static string ReadId(string folder)
        {
            var marker = Path.Combine(folder, AddonFolder.Marker);
            if (!File.Exists(marker)) return null;
            var id = File.ReadAllText(marker).Trim();
            // The ID is later used in file names, so only digits are accepted.
            return id.Length > 0 && id.All(char.IsDigit) ? id : null;
        }
    }
}
