using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using GmodAddonInstaller.Core;

namespace GmodAddonInstaller.UI
{
    /// <summary>Loads small addon pictures in the background and keeps them in memory.</summary>
    internal sealed class Thumbnails
    {
        private const int Parallel = 4;
        private readonly SemaphoreSlim slots = new SemaphoreSlim(Parallel);
        private readonly Dictionary<string, Task<Image>> loaded = new Dictionary<string, Task<Image>>();
        private readonly PreviewCache cache;

        public Thumbnails(string dataFolder)
        {
            cache = new PreviewCache(dataFolder);
            // Desktop apps allow only two connections per host by default.
            ServicePointManager.DefaultConnectionLimit = Parallel;
        }

        /// <summary>Returns the shared picture of an item, or null. Call from the UI thread.</summary>
        public Task<Image> Get(string id, string url)
        {
            // Failed loads are tried again the next time.
            if (!loaded.TryGetValue(id, out var task) || (task.IsCompleted && task.Result == null))
                loaded[id] = task = Load(id, url);
            return task;
        }

        private async Task<Image> Load(string id, string url)
        {
            await slots.WaitAsync();
            try { return await Task.Run(() => Read(cache.Get(id, url))); }
            finally { slots.Release(); }
        }

        private static Image Read(string file)
        {
            if (file == null) return null;
            try
            {
                using (var stream = File.OpenRead(file))
                using (var image = Image.FromStream(stream)) return new Bitmap(image, 150, 150);
            }
            catch (ArgumentException) { return null; }
            catch (IOException) { return null; }
        }
    }
}
