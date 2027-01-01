using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using GmodAddonInstaller.Core;

namespace GmodAddonInstaller.UI
{
    /// <summary>Puts Workshop titles and pictures on addon cards.</summary>
    internal sealed class Catalog
    {
        private readonly DetailsCache details;
        private readonly Thumbnails thumbnails;
        private readonly Action<string> log;

        public Catalog(string dataFolder, Thumbnails thumbnails, Action<string> log)
        {
            details = new DetailsCache(dataFolder);
            this.thumbnails = thumbnails;
            this.log = log;
        }

        /// <summary>Fills the cards that have a Workshop ID. Call from the UI thread.</summary>
        public async Task Fill(IEnumerable<AddonCard> cards, bool refresh = false)
        {
            var shown = cards.Where(card => card.Addon.Id != null).ToList();
            if (shown.Count == 0) return;
            try
            {
                var ids = shown.Select(card => card.Addon.Id).ToList();
                var found = await Task.Run(() => details.Get(ids, refresh));
                await Task.WhenAll(shown.Select(card => Fill(card, found[card.Addon.Id])));
            }
            catch (WebException error) { log("Could not load addon details: " + error.Message); }
            catch (SerializationException error) { log("Could not read addon details: " + error.Message); }
        }

        private async Task Fill(AddonCard card, Workshop.Item item)
        {
            card.Title = item.Title;
            var picture = await thumbnails.Get(card.Addon.Id, item.PreviewUrl);
            if (!card.IsDisposed) card.Picture = picture;
        }
    }
}
