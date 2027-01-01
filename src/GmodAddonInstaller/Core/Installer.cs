using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;

namespace GmodAddonInstaller.Core
{
    /// <summary>Runs the full installation of one Workshop item.</summary>
    public static class Installer
    {
        /// <summary>Unpacks and installs a downloaded item, returning its folder.</summary>
        public static string Install(Workshop workshop, string gameFolder, string id, string download)
        {
            var gma = Directory.GetFiles(download, "*.gma").FirstOrDefault();
            Trace.WriteLine("Item " + id + ": " + (gma == null ? "legacy archive" : "GMA " + new FileInfo(gma).Length + " bytes") + " in " + download);
            var temporary = gma == null ? Path.GetTempFileName() : null;
            try
            {
                if (temporary != null) Unpack(download, temporary);
                var name = Naming.FolderName(TryGetTitle(workshop, id), id);
                return AddonFolder.Install(gameFolder, gma ?? temporary, id, name);
            }
            finally
            {
                if (temporary != null) File.Delete(temporary);
            }
        }

        private static void Unpack(string download, string destination)
        {
            var legacy = Directory.GetFiles(download, "*_legacy.bin").FirstOrDefault();
            if (legacy == null) throw new FileNotFoundException("The download contains no addon file.");
            using (var input = File.OpenRead(legacy))
            using (var output = File.Create(destination))
                LegacyArchive.Decompress(input, output);
        }

        private static string TryGetTitle(Workshop workshop, string id)
        {
            // The title only affects the folder name, so the ID is an acceptable fallback.
            try { return workshop.GetTitle(id); }
            catch (WebException) { return null; }
        }
    }
}
