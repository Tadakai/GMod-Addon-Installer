using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using GmodAddonInstaller.Core;

namespace GmodAddonInstaller.UI
{
    /// <summary>Grid card with the picture, name and actions of one addon.</summary>
    internal sealed class AddonCard : Panel
    {
        private readonly PictureBox picture = new PictureBox { Bounds = new Rectangle(10, 8, 150, 150), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Gainsboro };
        private readonly Label title = new Label { Bounds = new Rectangle(8, 162, 156, 34), AutoEllipsis = true, UseMnemonic = false };

        public AddonCard(InstalledAddon addon, Action toggle, Action uninstall)
        {
            Addon = addon;
            Size = new Size(172, 268);
            BorderStyle = BorderStyle.FixedSingle;
            title.Text = addon.Name;
            var info = (addon.Id == null ? "Added manually" : "ID " + addon.Id) + (addon.Enabled ? "" : "\nDisabled");
            Controls.Add(picture);
            Controls.Add(title);
            Controls.Add(new Label { Bounds = new Rectangle(8, 196, 156, 36), Text = info, ForeColor = Color.DimGray });
            AddButton(addon.Enabled ? "Disable" : "Enable", 8, toggle);
            AddButton("Uninstall", 88, uninstall);
        }

        public InstalledAddon Addon { get; }

        /// <summary>Shows the Workshop title and picture when available.</summary>
        public void ShowDetails(string name, string pictureFile)
        {
            if (!string.IsNullOrEmpty(name)) title.Text = name;
            if (pictureFile == null) return;
            try
            {
                // The copy releases the file, which GDI+ would otherwise keep locked.
                using (var stream = File.OpenRead(pictureFile))
                using (var image = Image.FromStream(stream)) picture.Image = new Bitmap(image);
            }
            catch (ArgumentException) { picture.Image = null; }
            catch (IOException) { picture.Image = null; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) picture.Image?.Dispose();
            base.Dispose(disposing);
        }

        private void AddButton(string text, int left, Action action)
        {
            var button = new Button { Text = text, Bounds = new Rectangle(left, 232, 76, 28) };
            button.Click += (s, e) => action();
            Controls.Add(button);
        }
    }
}
