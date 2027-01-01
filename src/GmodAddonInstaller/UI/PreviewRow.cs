using System.Drawing;
using System.Windows.Forms;

namespace GmodAddonInstaller.UI
{
    /// <summary>One item of the installation preview.</summary>
    internal sealed class PreviewRow : Panel
    {
        private readonly PictureBox picture = new PictureBox { Bounds = new Rectangle(6, 6, 60, 60), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Theme.Field };
        private readonly Label title = new Label { Location = new Point(76, 14), Height = 20, AutoEllipsis = true, UseMnemonic = false, Text = "Loading..." };
        private readonly Label state = new Label { Location = new Point(76, 40), Height = 20, ForeColor = Theme.Muted };

        public PreviewRow(string id, int width)
        {
            Size = new Size(width, 72);
            BackColor = Theme.Surface;
            title.Width = state.Width = width - 84;
            state.Text = "ID " + id;
            Controls.AddRange(new Control[] { picture, title, state });
        }

        public Image Picture { set { picture.Image = value; } }

        public string Title { set { title.Text = value; } }

        public string State { set { state.Text = value; } }
    }
}
