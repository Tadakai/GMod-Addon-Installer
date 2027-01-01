using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace GmodAddonInstaller.Core
{
    /// <summary>User preferences kept between runs.</summary>
    [DataContract]
    public sealed class AppSettings
    {
        private static readonly DataContractJsonSerializer Serializer = new DataContractJsonSerializer(typeof(AppSettings));

        [DataMember] public string GameFolder { get; set; }
        /// <summary>"System", "Light" or "Dark".</summary>
        [DataMember] public string Theme { get; set; }
        [DataMember] public bool ShowDebugLog { get; set; }

        /// <summary>Reads the settings, or returns defaults when missing or unreadable.</summary>
        public static AppSettings Load(string dataFolder)
        {
            var file = Path.Combine(dataFolder, "settings.json");
            try
            {
                if (File.Exists(file))
                    using (var input = File.OpenRead(file)) return (AppSettings)Serializer.ReadObject(input);
            }
            // A damaged file only costs the preferences, which can be chosen again.
            catch (SerializationException) { }
            catch (IOException) { }
            // Earlier versions saved only the game folder.
            var old = Path.Combine(dataFolder, "game-folder.txt");
            return new AppSettings { GameFolder = File.Exists(old) ? File.ReadAllText(old) : null, Theme = "System" };
        }

        /// <summary>Writes the settings to the data folder.</summary>
        public void Save(string dataFolder)
        {
            Directory.CreateDirectory(dataFolder);
            using (var output = File.Create(Path.Combine(dataFolder, "settings.json")))
                Serializer.WriteObject(output, this);
        }
    }
}
