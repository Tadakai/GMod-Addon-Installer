using System;
using System.IO;
using System.Linq;

namespace GmodAddonInstaller.Core
{
    /// <summary>Places addons inside the game's addons folder.</summary>
    public static class AddonFolder
    {
        internal const string Marker = ".workshop_id";

        /// <summary>True when the path looks like a Garry's Mod base folder.</summary>
        public static bool IsGameFolder(string path) =>
            !string.IsNullOrEmpty(path) && Directory.Exists(Path.Combine(path, "garrysmod"));

        /// <summary>Extracts a GMA file into the addons folder and returns the final path.</summary>
        public static string Install(string gameFolder, string gmaFile, string id, string name)
        {
            if (!IsGameFolder(gameFolder))
                throw new DirectoryNotFoundException("Game folder not found. Choose it again.");
            var addons = Path.Combine(gameFolder, "garrysmod", "addons");
            Directory.CreateDirectory(addons);
            var target = ChooseTarget(addons, id, name);
            // Staging outside addons keeps the game from loading partial files.
            var staging = Path.Combine(gameFolder, "garrysmod", ".staging_" + Guid.NewGuid().ToString("N"));
            try
            {
                using (var input = File.OpenRead(gmaFile)) GmaExtractor.Extract(input, staging);
                Directory.CreateDirectory(staging);
                File.WriteAllText(Path.Combine(staging, Marker), id);
                Replace(staging, target);
            }
            finally
            {
                if (Directory.Exists(staging)) Directory.Delete(staging, true);
            }
            return target;
        }

        private static string ChooseTarget(string addons, string id, string name)
        {
            var disabled = addons + "_disabled";
            var roots = new[] { addons, disabled }.Where(Directory.Exists);
            // A disabled addon is updated where it is, so it stays disabled.
            var installed = roots.SelectMany(Directory.GetDirectories).FirstOrDefault(d => Owns(d, id));
            if (installed != null) return installed;
            var target = Path.Combine(addons, name);
            if (Directory.Exists(target) || Directory.Exists(Path.Combine(disabled, name))) target += "_" + id;
            if (Directory.Exists(target))
                throw new IOException("Folder already exists and will not be replaced: " + target);
            return target;
        }

        private static bool Owns(string folder, string id)
        {
            var marker = Path.Combine(folder, Marker);
            return File.Exists(marker) && File.ReadAllText(marker) == id;
        }

        private static void Replace(string staging, string target)
        {
            if (!Directory.Exists(target))
            {
                Directory.Move(staging, target);
                return;
            }
            var backup = staging + "_old";
            Directory.Move(target, backup);
            try { Directory.Move(staging, target); }
            catch (IOException)
            {
                Directory.Move(backup, target);
                throw;
            }
            Directory.Delete(backup, true);
        }
    }
}
