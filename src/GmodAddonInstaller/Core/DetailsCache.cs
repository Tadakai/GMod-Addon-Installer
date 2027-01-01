using System.Diagnostics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;

namespace GmodAddonInstaller.Core
{
    /// <summary>Keeps Workshop details on disk so Steam is asked once per item.</summary>
    public sealed class DetailsCache
    {
        private const int BatchSize = 100;
        private static readonly TimeSpan Spacing = TimeSpan.FromSeconds(1);
        // Shared by all instances, so tabs and installs never send requests at once.
        private static readonly object Gate = new object();
        private static DateTime lastRequest;

        private readonly string file;
        private readonly Func<IList<string>, Dictionary<string, Workshop.Item>> fetch;
        private readonly DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(Workshop.Item[]));

        /// <summary>Opens the cache; <paramref name="fetch"/> asks Steam for unknown items.</summary>
        public DetailsCache(string dataFolder, Func<IList<string>, Dictionary<string, Workshop.Item>> fetch = null)
        {
            file = Path.Combine(dataFolder, "details.json");
            this.fetch = fetch ?? Workshop.GetDetails;
        }

        /// <summary>Returns the details by ID, asking again for all of them when refreshing.</summary>
        public Dictionary<string, Workshop.Item> Get(IEnumerable<string> ids, bool refresh = false)
        {
            lock (Gate)
            {
                var known = Load();
                var wanted = ids.Distinct().ToList();
                var missing = wanted.Where(id => refresh || !known.ContainsKey(id)).ToList();
                for (var start = 0; start < missing.Count; start += BatchSize)
                {
                    var batch = missing.Skip(start).Take(BatchSize).ToList();
                    var reply = Request(batch);
                    // Items without details are remembered too, to avoid asking every time.
                    foreach (var id in batch)
                        known[id] = reply.TryGetValue(id, out var item) ? item : new Workshop.Item { Id = id };
                    Save(known.Values);
                }
                return wanted.ToDictionary(id => id, id => known[id]);
            }
        }

        private Dictionary<string, Workshop.Item> Request(IList<string> ids)
        {
            Trace.WriteLine("Steam Web API: asking for " + ids.Count + " item(s): " + string.Join(", ", ids));
            var wait = lastRequest + Spacing - DateTime.UtcNow;
            if (wait > TimeSpan.Zero) Thread.Sleep(wait);
            try { return fetch(ids); }
            finally { lastRequest = DateTime.UtcNow; }
        }

        private Dictionary<string, Workshop.Item> Load()
        {
            var empty = new Dictionary<string, Workshop.Item>();
            if (!File.Exists(file)) return empty;
            try
            {
                using (var input = File.OpenRead(file))
                    return ((Workshop.Item[])serializer.ReadObject(input)).ToDictionary(item => item.Id);
            }
            // A damaged or locked cache is simply fetched again.
            catch (SerializationException) { return empty; }
            catch (IOException) { return empty; }
        }

        private void Save(IEnumerable<Workshop.Item> items)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                using (var output = File.Create(file)) serializer.WriteObject(output, items.ToArray());
            }
            // Failing to cache must not hide the details already received.
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
