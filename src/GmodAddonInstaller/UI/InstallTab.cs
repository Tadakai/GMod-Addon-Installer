using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using System.Windows.Forms;
using GmodAddonInstaller.Core;

namespace GmodAddonInstaller.UI
{
    /// <summary>Link input, preview of the items and installation.</summary>
    internal sealed class InstallTab : UserControl
    {
        private readonly TextBox items = new TextBox { Multiline = true, Dock = DockStyle.Left, Width = 250, ScrollBars = ScrollBars.Vertical };
        private readonly SmoothPanel preview = new SmoothPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false };
        private readonly Button install = Theme.Button("Install", true);
        private readonly Label status = new Label { Text = "Paste Workshop IDs or links, one per line", AutoSize = true, Dock = DockStyle.Left, Padding = new Padding(0, 10, 0, 0) };
        private readonly Timer typing = new Timer { Interval = 700 };
        private readonly Dictionary<string, PreviewRow> rows = new Dictionary<string, PreviewRow>();
        private readonly Func<string> gameFolder;
        private readonly string dataFolder;
        private readonly Thumbnails thumbnails;
        private readonly Action<string> log;

        public InstallTab(Func<string> gameFolder, string dataFolder, Thumbnails thumbnails, Action<string> log)
        {
            this.gameFolder = gameFolder;
            this.dataFolder = dataFolder;
            this.thumbnails = thumbnails;
            this.log = log;
            Dock = DockStyle.Fill;
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(0, 6, 0, 0) };
            install.Dock = DockStyle.Right;
            install.MinimumSize = new Size(160, 36);
            footer.Controls.AddRange(new Control[] { status, install });
            Controls.AddRange(new Control[] { preview, items, footer });
            // Waiting for a pause in typing avoids one request per keystroke.
            items.TextChanged += (s, e) => { typing.Stop(); typing.Start(); };
            typing.Tick += async (s, e) => await ShowPreview();
            install.Click += async (s, e) => await InstallAll();
        }

        /// <summary>Raised when an installation starts or ends.</summary>
        public event Action<bool> BusyChanged;

        public bool Busy { get; private set; }

        private List<string> Lines() => items.Lines.Where(line => line.Trim().Length > 0).ToList();

        private static string TryParse(string line)
        {
            try { return Naming.ParseId(line); }
            catch (FormatException) { return null; }
        }

        private async Task ShowPreview()
        {
            typing.Stop();
            var ids = Lines().Select(TryParse).Where(id => id != null).Distinct().ToList();
            preview.SuspendLayout();
            foreach (var gone in rows.Keys.Except(ids).ToList())
            {
                rows[gone].Dispose();
                rows.Remove(gone);
            }
            foreach (var id in ids.Where(id => !rows.ContainsKey(id)))
                preview.Controls.Add(rows[id] = new PreviewRow(id, preview.ClientSize.Width - 24));
            preview.ResumeLayout();
            if (ids.Count == 0) return;
            try
            {
                var cache = new DetailsCache(dataFolder);
                var found = await Task.Run(() => cache.Get(ids));
                await Task.WhenAll(ids.Select(id => Fill(id, found[id])));
            }
            catch (WebException error) { log("Could not load the preview: " + error.Message); }
            catch (SerializationException error) { log("Could not read the preview: " + error.Message); }
        }

        private async Task Fill(string id, Workshop.Item item)
        {
            PreviewRow row;
            if (!rows.TryGetValue(id, out row)) return;
            row.Title = item.Title ?? "Unknown item";
            var picture = await thumbnails.Get(id, item.PreviewUrl);
            if (!row.IsDisposed) row.Picture = picture;
        }

        private async Task InstallAll()
        {
            if (!AddonFolder.IsGameFolder(gameFolder()) || Lines().Count == 0)
            {
                log("Choose the game folder in Settings and enter at least one Workshop ID or link.");
                return;
            }
            SetBusy(true);
            await ShowPreview();
            var lines = Lines();
            var ids = lines.Select(TryParse).Where(id => id != null).ToList();
            foreach (var line in lines.Where(line => TryParse(line) == null)) log("Not a Workshop ID or link: " + line);
            var failures = lines.Count - ids.Count;
            ids = ids.Distinct().ToList();
            var workshop = new Workshop(dataFolder);
            var game = gameFolder();
            var downloads = await DownloadAll(workshop, ids);
            for (var i = 0; i < ids.Count; i++)
            {
                status.Text = "Installing " + (i + 1) + " of " + ids.Count + "...";
                if (!await InstallOne(workshop, game, ids[i], downloads)) failures++;
            }
            status.Text = failures == 0 ? "Done" : "Done, " + failures + " failed";
            log(failures == 0 ? "Installed " + ids.Count + " addon(s)."
                : failures + " item(s) failed. Enable the debug log in Settings for details.");
            SetBusy(false);
        }

        private void SetBusy(bool busy)
        {
            Busy = busy;
            install.Enabled = !busy;
            items.ReadOnly = busy;
            BusyChanged?.Invoke(busy);
        }

        private async Task<IDictionary<string, string>> DownloadAll(Workshop workshop, List<string> ids)
        {
            if (ids.Count == 0) return new Dictionary<string, string>();
            status.Text = "Downloading " + ids.Count + " item(s)...";
            IProgress<string> output = new Progress<string>(line => Trace.WriteLine(line));
            try { return await Task.Run(() => workshop.Download(ids, output.Report)); }
            // UI boundary: without a download, every item is then reported as failed.
            catch (Exception error)
            {
                log("Download failed: " + error.Message);
                return new Dictionary<string, string>();
            }
        }

        private async Task<bool> InstallOne(
            Workshop workshop, string game, string id, IDictionary<string, string> downloads)
        {
            try
            {
                string download;
                if (!downloads.TryGetValue(id, out download))
                    throw new IOException("SteamCMD could not download item " + id + ".");
                PreviewRow row;
                var path = await Task.Run(() => Installer.Install(workshop, game, id, download));
                Trace.WriteLine("Installed: " + path);
                if (rows.TryGetValue(id, out row)) row.State = "Installed";
                return true;
            }
            // UI boundary: report any failure and continue with the next item.
            catch (Exception error)
            {
                log("Failed: " + error.Message);
                PreviewRow failed;
                if (rows.TryGetValue(id, out failed)) failed.State = "Failed";
                return false;
            }
        }
    }
}
