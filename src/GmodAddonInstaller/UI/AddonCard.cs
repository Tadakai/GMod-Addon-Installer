using System;
using System.Drawing;
using System.Windows.Forms;
using GmodAddonInstaller.Core;

namespace GmodAddonInstaller.UI
{
    /// <summary>Grid card of one addon. The picture is owned by <see cref="Thumbnails"/>.</summary>
    internal sealed class AddonCard : Panel
    {
        private readonly PictureBox picture = new PictureBox { Bounds = new Rectangle(10, 10, 150, 150), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Theme.Field };
        private readonly Label title = new Label { Bounds = new Rectangle(8, 166, 154, 36), AutoEllipsis = true, UseMnemonic = false };
        private readonly Label info = new Label { Bounds = new Rectangle(8, 206, 116, 36), ForeColor = Theme.Muted };
        private bool selected;

        public AddonCard(InstalledAddon addon, Action<AddonCard> clicked, Action<AddonCard, Point> menu)
        {
            Size = new Size(172, 248);
            Margin = new Padding(6);
            var more = Theme.Button("...");
            more.AutoSize = false;
            more.MinimumSize = Size.Empty;
            more.Bounds = new Rectangle(128, 210, 34, 28);
            more.Click += (s, e) => menu(this, more.PointToScreen(new Point(0, more.Height)));
            // Without a menu the card is only selectable.
            more.Visible = menu != null;
            Controls.AddRange(new Control[] { picture, title, info, more });
            foreach (var control in new Control[] { this, picture, title, info })
                control.MouseUp += (s, e) =>
                {
                    if (e.Button == MouseButtons.Right) menu?.Invoke(this, Cursor.Position);
                    else if (e.Button == MouseButtons.Left) clicked(this);
                };
            title.Text = addon.Name;
            Show(addon);
        }

        public InstalledAddon Addon { get; private set; }

        public Image Picture { set { picture.Image = value; } }

        public string Title { set { if (!string.IsNullOrEmpty(value)) title.Text = value; } }

        public bool Selected
        {
            get => selected;
            set
            {
                selected = value;
                BackColor = value ? Theme.Accent : Theme.Surface;
                info.ForeColor = value ? Theme.OnAccent : Theme.Muted;
                title.ForeColor = value ? Theme.OnAccent : Addon.Enabled ? Theme.Text : Theme.Muted;
            }
        }

        /// <summary>Updates the status text without rebuilding the card.</summary>
        public void Show(InstalledAddon addon)
        {
            Addon = addon;
            Selected = selected;
            info.Text = (addon.Id == null ? "Added manually" : "ID " + addon.Id) + (addon.Enabled ? "" : "\nDisabled");
        }
    }
}
