using System;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace GmodAddonInstaller.Core
{
    /// <summary>Talks to the Steam Web API and SteamCMD.</summary>
    public sealed class Workshop
    {
        private const string SteamCmdUrl = "https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip";
        private const string DetailsUrl =
            "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/";
        private readonly string root;

        public Workshop(string dataFolder) => root = Path.Combine(dataFolder, "steamcmd");

        /// <summary>Returns the addon title, or null when Steam has none.</summary>
        public string GetTitle(string id)
        {
            using (var client = new WebClient())
            {
                var form = new NameValueCollection { { "itemcount", "1" }, { "publishedfileids[0]", id } };
                using (var body = new MemoryStream(client.UploadValues(DetailsUrl, form)))
                {
                    var serializer = new DataContractJsonSerializer(typeof(Reply));
                    var reply = (Reply)serializer.ReadObject(body);
                    return reply.Response?.Items?.FirstOrDefault()?.Title;
                }
            }
        }

        /// <summary>Downloads an item and returns its folder. Installs SteamCMD if needed.</summary>
        public string Download(string id)
        {
            var exe = EnsureSteamCmd();
            var folder = Path.Combine(root, "steamapps", "workshop", "content", "4000", id);
            // SteamCMD may only update itself on the first run, so try twice.
            for (var attempt = 0; attempt < 2; attempt++)
            {
                var arguments = "+login anonymous +workshop_download_item 4000 " + id + " +quit";
                using (var process = Process.Start(new ProcessStartInfo(exe, arguments) { UseShellExecute = false }))
                {
                    process.WaitForExit();
                    if (process.ExitCode == 0 && Directory.Exists(folder)) return folder;
                }
            }
            throw new IOException("SteamCMD could not download item " + id + ".");
        }

        private string EnsureSteamCmd()
        {
            var exe = Path.Combine(root, "steamcmd.exe");
            if (File.Exists(exe)) return exe;
            Directory.CreateDirectory(root);
            var zip = Path.Combine(root, "steamcmd.zip");
            using (var client = new WebClient()) client.DownloadFile(SteamCmdUrl, zip);
            using (var archive = ZipFile.OpenRead(zip))
                archive.GetEntry("steamcmd.exe").ExtractToFile(exe, true);
            File.Delete(zip);
            return exe;
        }

        [DataContract]
        private sealed class Reply
        {
            [DataMember(Name = "response")] public Body Response { get; set; }
        }

        [DataContract]
        private sealed class Body
        {
            [DataMember(Name = "publishedfiledetails")] public Item[] Items { get; set; }
        }

        [DataContract]
        private sealed class Item
        {
            [DataMember(Name = "title")] public string Title { get; set; }
        }
    }
}
