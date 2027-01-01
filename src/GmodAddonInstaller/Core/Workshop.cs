using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;

[assembly: InternalsVisibleTo("GmodAddonInstaller.Tests")]

namespace GmodAddonInstaller.Core
{
    /// <summary>Talks to the Steam Web API and SteamCMD.</summary>
    public sealed class Workshop
    {
        private const string SteamCmdUrl = "https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip";
        private const string DetailsUrl =
            "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/";
        private readonly string root;
        private readonly DetailsCache details;

        public Workshop(string dataFolder)
        {
            root = Path.Combine(dataFolder, "steamcmd");
            details = new DetailsCache(dataFolder);
        }

        /// <summary>Returns the addon title, or null when Steam has none.</summary>
        public string GetTitle(string id) => details.Get(new[] { id })[id].Title;

        /// <summary>Returns title and preview address of the items Steam knows, keyed by ID.</summary>
        public static Dictionary<string, Item> GetDetails(IList<string> ids)
        {
            using (var client = new WebClient())
            {
                var form = new NameValueCollection { { "itemcount", ids.Count.ToString() } };
                for (var i = 0; i < ids.Count; i++) form.Add("publishedfileids[" + i + "]", ids[i]);
                using (var body = new MemoryStream(client.UploadValues(DetailsUrl, form)))
                    return ReadDetails(body);
            }
        }

        internal static Dictionary<string, Item> ReadDetails(Stream body)
        {
            var reply = (Reply)new DataContractJsonSerializer(typeof(Reply)).ReadObject(body);
            var items = reply.Response?.Items ?? new Item[0];
            return items.Where(item => item.Id != null).GroupBy(item => item.Id)
                .ToDictionary(group => group.Key, group => group.First());
        }

        /// <summary>
        /// Downloads all items in one SteamCMD session, installing SteamCMD if needed.
        /// Returns the folder of each downloaded item, keyed by ID.
        /// </summary>
        public IDictionary<string, string> Download(IEnumerable<string> ids, Action<string> report)
        {
            var exe = EnsureSteamCmd();
            var pending = ids.Distinct().ToList();
            var folders = new Dictionary<string, string>();
            // A second session covers SteamCMD updating itself and transient failures.
            for (var attempt = 0; attempt < 2 && pending.Count > 0; attempt++)
            {
                Trace.WriteLine("SteamCMD session " + (attempt + 1) + " for " + pending.Count + " item(s)");
                foreach (var id in RunSteamCmd(exe, pending, report))
                {
                    var folder = Path.Combine(root, "steamapps", "workshop", "content", "4000", id);
                    if (Directory.Exists(folder)) folders[id] = folder;
                }
                pending.RemoveAll(folders.ContainsKey);
            }
            return folders;
        }

        private List<string> RunSteamCmd(string exe, IEnumerable<string> ids, Action<string> report)
        {
            // A script file avoids the command line length limit with long lists.
            var script = Path.Combine(root, "download.txt");
            File.WriteAllLines(script, ScriptLines(ids));
            var start = new ProcessStartInfo(exe, "+runscript \"" + script + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };
            var succeeded = new List<string>();
            using (var process = Process.Start(start))
            {
                string line;
                while ((line = process.StandardOutput.ReadLine()) != null)
                {
                    // The exit code covers the whole session, so read each item's result.
                    var id = DownloadedId(line);
                    if (id != null) succeeded.Add(id);
                    if (line.Trim().Length > 0) report(line.Trim());
                }
                process.WaitForExit();
                Trace.WriteLine("SteamCMD exit code: " + process.ExitCode);
            }
            return succeeded;
        }

        internal static IEnumerable<string> ScriptLines(IEnumerable<string> ids) =>
            new[] { "@ShutdownOnFailedCommand 0", "login anonymous" }
                .Concat(ids.Select(id => "workshop_download_item 4000 " + id))
                .Concat(new[] { "quit" });

        internal static string DownloadedId(string line)
        {
            var match = Regex.Match(line, @"Success\. Downloaded item (\d+)");
            return match.Success ? match.Groups[1].Value : null;
        }

        private string EnsureSteamCmd()
        {
            var exe = Path.Combine(root, "steamcmd.exe");
            if (File.Exists(exe)) return exe;
            Directory.CreateDirectory(root);
            Trace.WriteLine("Downloading SteamCMD from " + SteamCmdUrl);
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

        /// <summary>Public details of one Workshop item.</summary>
        [DataContract]
        public sealed class Item
        {
            [DataMember(Name = "publishedfileid")] public string Id { get; set; }
            [DataMember(Name = "preview_url")] public string PreviewUrl { get; set; }
            [DataMember(Name = "title")] public string Title { get; set; }
        }
    }
}
