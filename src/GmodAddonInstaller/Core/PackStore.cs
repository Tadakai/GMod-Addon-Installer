using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace GmodAddonInstaller.Core
{
    /// <summary>A named set of addon folder names.</summary>
    [DataContract]
    public sealed class Pack
    {
        [DataMember] public string Name { get; set; }
        [DataMember] public string[] Addons { get; set; }
        public override string ToString() => Name;
    }

    /// <summary>Saves packs and applies them to an addon library.</summary>
    public sealed class PackStore
    {
        private readonly string file;
        private readonly DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(Pack[]));

        /// <summary>Keeps packs in the given data folder.</summary>
        public PackStore(string dataFolder) => file = Path.Combine(dataFolder, "packs.json");

        /// <summary>Returns the saved packs, or none before the first save.</summary>
        public Pack[] Load()
        {
            if (!File.Exists(file)) return new Pack[0];
            using (var input = File.OpenRead(file)) return (Pack[])serializer.ReadObject(input);
        }

        /// <summary>Replaces all saved packs.</summary>
        public void Save(Pack[] packs)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            using (var output = File.Create(file)) serializer.WriteObject(output, packs);
        }

        /// <summary>Saves a pack, replacing the one previously called <paramref name="oldName"/>.</summary>
        public void Put(Pack pack, string oldName = null)
        {
            var others = Load().Where(p => p.Name != oldName).ToList();
            if (others.Any(p => p.Name == pack.Name))
                throw new IOException("A pack is already called " + pack.Name + ".");
            others.Add(pack);
            Save(others.ToArray());
        }

        /// <summary>Removes the named pack. Addons are not touched.</summary>
        public void Remove(string name) => Save(Load().Where(p => p.Name != name).ToArray());

        /// <summary>True when exactly the installed addons of the pack are enabled.</summary>
        public static bool IsActive(IEnumerable<InstalledAddon> addons, Pack pack)
        {
            var wanted = new HashSet<string>(pack.Addons ?? new string[0], StringComparer.OrdinalIgnoreCase);
            var installed = addons.ToList();
            return installed.Any(a => wanted.Contains(a.Name)) && installed.All(a => a.Enabled == wanted.Contains(a.Name));
        }

        /// <summary>Adds addons to the named pack, creating it when needed.</summary>
        public void Add(string name, IEnumerable<string> addons)
        {
            var all = Load().ToList();
            var pack = all.FirstOrDefault(p => p.Name == name);
            if (pack == null) all.Add(pack = new Pack { Name = name });
            pack.Addons = (pack.Addons ?? new string[0]).Union(addons, StringComparer.OrdinalIgnoreCase).ToArray();
            Save(all.ToArray());
        }

        /// <summary>
        /// Enables the addons of the pack and disables all others.
        /// Returns one message for each addon that is missing or could not be moved.
        /// </summary>
        public List<string> Apply(AddonLibrary library, Pack pack)
        {
            var addons = library.List();
            var wanted = new HashSet<string>(pack.Addons, StringComparer.OrdinalIgnoreCase);
            var errors = wanted.Except(addons.Select(a => a.Name), StringComparer.OrdinalIgnoreCase)
                .Select(name => "Not installed: " + name).ToList();
            foreach (var addon in addons)
            {
                try { library.SetEnabled(addon, wanted.Contains(addon.Name)); }
                catch (IOException error) { errors.Add(addon.Name + ": " + error.Message); }
                catch (UnauthorizedAccessException error) { errors.Add(addon.Name + ": " + error.Message); }
            }
            return errors;
        }
    }
}
