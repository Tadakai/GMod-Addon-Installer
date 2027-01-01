using System;
using System.IO;
using System.Net;

namespace GmodAddonInstaller.Core
{
    /// <summary>Keeps downloaded addon pictures on disk.</summary>
    public sealed class PreviewCache
    {
        private readonly string folder;

        public PreviewCache(string dataFolder) => folder = Path.Combine(dataFolder, "previews");

        /// <summary>Returns the picture file of an item, downloading it once, or null.</summary>
        public string Get(string id, string url)
        {
            var file = Path.Combine(folder, id + ".img");
            if (File.Exists(file)) return file;
            if (string.IsNullOrEmpty(url)) return null;
            Directory.CreateDirectory(folder);
            var partial = file + ".part";
            try
            {
                using (var client = new WebClient()) client.DownloadFile(url, partial);
                File.Move(partial, file);
                return file;
            }
            // A missing picture is not worth failing the list for.
            catch (WebException) { return null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            finally { File.Delete(partial); }
        }
    }
}
