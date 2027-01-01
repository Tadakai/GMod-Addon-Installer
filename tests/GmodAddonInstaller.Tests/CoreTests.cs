using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GmodAddonInstaller.Core;
using Xunit;

namespace GmodAddonInstaller.Tests
{
    public class CoreTests
    {
        [Fact]
        public void ParseIdAcceptsIdAndLink()
        {
            Assert.Equal("123", Naming.ParseId(" 123 "));
            Assert.Equal("123", Naming.ParseId("https://steamcommunity.com/sharedfiles/filedetails/?id=123&searchtext=a"));
            Assert.Throws<FormatException>(() => Naming.ParseId("123 +quit"));
        }

        [Fact]
        public void FolderNameIsSafe()
        {
            Assert.Equal("the_backrooms_mapa", Naming.FolderName("The Backrooms: Mapá!", "1"));
            Assert.Equal("con_addon", Naming.FolderName("CON", "1"));
            Assert.Equal("1", Naming.FolderName("???", "1"));
        }

        [Fact]
        public void InstallKeepsForeignFolderAndUpdatesOwnFolder()
        {
            var game = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var foreign = Path.Combine(game, "garrysmod", "addons", "map");
            Directory.CreateDirectory(foreign);
            var gma = Path.Combine(game, "a.gma");
            File.WriteAllBytes(gma, Archive("lua/a.lua"));

            var first = AddonFolder.Install(game, gma, "7", "map");
            var second = AddonFolder.Install(game, gma, "7", "renamed");

            Assert.Equal(Path.Combine(game, "garrysmod", "addons", "map_7"), first);
            Assert.Equal(first, second);
            Assert.Equal("hi", File.ReadAllText(Path.Combine(first, "lua", "a.lua")));
            Assert.True(Directory.Exists(foreign));
            Directory.Delete(game, true);
        }

        [Fact]
        public void ExtractRejectsPathTraversal()
        {
            using (var input = new MemoryStream(Archive("../evil.lua")))
                Assert.Throws<InvalidDataException>(() => GmaExtractor.Extract(input, Path.GetTempPath()));
        }

        [Fact]
        public void ScriptDownloadsEveryItemInOneSession()
        {
            var lines = Workshop.ScriptLines(new[] { "1", "2" });

            Assert.Equal(new[]
            {
                "@ShutdownOnFailedCommand 0",
                "login anonymous",
                "workshop_download_item 4000 1",
                "workshop_download_item 4000 2",
                "quit"
            }, lines);
        }

        [Fact]
        public void DownloadedIdReadsOnlySuccessLines()
        {
            Assert.Equal("123", Workshop.DownloadedId("Success. Downloaded item 123 to \"x\" (2 bytes)"));
            Assert.Null(Workshop.DownloadedId("ERROR! Download item 123 failed (Failure)."));
        }

        [Fact]
        public void LibraryDisablesEnablesAndUninstalls()
        {
            var game = NewGame("one");
            var library = new AddonLibrary(game);
            var addon = library.List()[0];

            library.SetEnabled(addon, false);
            Assert.True(!library.List()[0].Enabled);
            library.SetEnabled(addon, true);
            File.SetAttributes(Path.Combine(addon.Folder, "a.lua"), FileAttributes.ReadOnly);
            library.Uninstall(addon);

            Assert.True(library.List().Count == 0);
            Directory.Delete(game, true);
        }

        private static string NewGame(params string[] addons)
        {
            var game = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            foreach (var name in addons)
            {
                var folder = Path.Combine(game, "garrysmod", "addons", name);
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "a.lua"), "hi");
            }
            return game;
        }

        [Fact]
        public void InstallUpdatesDisabledAddonInPlace()
        {
            var game = NewGame();
            Directory.CreateDirectory(Path.Combine(game, "garrysmod"));
            var gma = Path.Combine(game, "a.gma");
            File.WriteAllBytes(gma, Archive("lua/a.lua"));
            var library = new AddonLibrary(game);
            AddonFolder.Install(game, gma, "7", "map");
            library.SetEnabled(library.List()[0], false);

            AddonFolder.Install(game, gma, "7", "map");

            Assert.True(library.List().Count == 1 && !library.List()[0].Enabled);
            Directory.Delete(game, true);
        }

        [Fact]
        public void PackEnablesItsAddonsAndDisablesTheRest()
        {
            var game = NewGame("one", "two");
            var library = new AddonLibrary(game);
            library.SetEnabled(library.List()[0], false);

            var errors = new PackStore(game).Apply(library, new Pack { Addons = new[] { "one", "gone" } });

            var addons = library.List();
            Assert.True(addons[0].Enabled && !addons[1].Enabled);
            Assert.True(errors.Count == 1);
            Directory.Delete(game, true);
        }

        [Fact]
        public void PacksSurviveSaveAndLoad()
        {
            var data = NewGame();
            new PackStore(data).Save(new[] { new Pack { Name = "rp", Addons = new[] { "one" } } });

            var pack = new PackStore(data).Load()[0];

            Assert.Equal("rp", pack.Name);
            Assert.Equal("one", pack.Addons[0]);
            Directory.Delete(data, true);
        }

        [Fact]
        public void DetailsAreReadById()
        {
            var json = "{\"response\":{\"publishedfiledetails\":[{\"publishedfileid\":\"7\",\"title\":\"Map\"}]}}";

            var details = Workshop.ReadDetails(new MemoryStream(Encoding.UTF8.GetBytes(json)));

            Assert.Equal("Map", details["7"].Title);
        }

        [Fact]
        public void DetailsAreRequestedOnlyOnce()
        {
            var data = NewGame();
            var requests = 0;
            Func<IList<string>, Dictionary<string, Workshop.Item>> fetch = ids =>
            {
                requests++;
                return new Dictionary<string, Workshop.Item> { { "1", new Workshop.Item { Id = "1", Title = "Map" } } };
            };

            new DetailsCache(data, fetch).Get(new[] { "1", "2" });
            var cached = new DetailsCache(data, fetch).Get(new[] { "1", "2" });

            Assert.Equal(1, requests);
            Assert.Equal("Map", cached["1"].Title);
            Directory.Delete(data, true);
        }

        [Fact]
        public void AddingToPackKeepsItsAddonsWithoutDuplicates()
        {
            var data = NewGame();
            var store = new PackStore(data);

            store.Add("rp", new[] { "one" });
            store.Add("rp", new[] { "one", "two" });

            Assert.Equal(new[] { "one", "two" }, store.Load()[0].Addons);
            Directory.Delete(data, true);
        }

        [Fact]
        public void SettingsMigrateTheOldFolderAndPersist()
        {
            var data = NewGame();
            Directory.CreateDirectory(data);
            File.WriteAllText(Path.Combine(data, "game-folder.txt"), "game");

            var settings = AppSettings.Load(data);
            Assert.Equal("game", settings.GameFolder);
            Assert.True(!settings.ShowDebugLog);
            settings.Theme = "Dark";
            settings.Save(data);

            Assert.Equal("Dark", AppSettings.Load(data).Theme);
            Directory.Delete(data, true);
        }

        [Fact]
        public void PackIsRenamedAndDetectedAsActive()
        {
            var game = NewGame("one", "two");
            var store = new PackStore(game);
            var library = new AddonLibrary(game);
            store.Put(new Pack { Name = "old", Addons = new[] { "one" } });

            store.Put(new Pack { Name = "new", Addons = new[] { "one" } }, "old");
            Assert.True(store.Load().Length == 1 && !PackStore.IsActive(library.List(), store.Load()[0]));
            store.Apply(library, store.Load()[0]);

            Assert.True(PackStore.IsActive(library.List(), store.Load()[0]));
            Assert.Throws<IOException>(() => store.Put(new Pack { Name = "new", Addons = new string[0] }));
            store.Remove("new");
            Assert.True(store.Load().Length == 0);
            Directory.Delete(game, true);
        }

        [Fact]
        public void BulkActionContinuesAfterAFailure()
        {
            var game = NewGame("one", "two");
            Directory.CreateDirectory(Path.Combine(game, "garrysmod", "addons_disabled", "one"));
            var library = new AddonLibrary(game);
            var enabled = library.List().FindAll(a => a.Enabled);

            var errors = AddonLibrary.ForEach(enabled, a => library.SetEnabled(a, false));

            Assert.True(errors.Count == 1);
            Assert.True(library.List().Exists(a => a.Name == "two" && !a.Enabled));
            Directory.Delete(game, true);
        }

        private static byte[] Archive(string name)
        {
            var stream = new MemoryStream();
            var writer = new BinaryWriter(stream);
            writer.Write(Encoding.ASCII.GetBytes("GMAD"));
            writer.Write((byte)3);
            writer.Write(new byte[16]);
            writer.Write(new byte[4]); // empty required list, name, description, author
            writer.Write(1);
            writer.Write(1u);
            writer.Write(Encoding.UTF8.GetBytes(name + "\0"));
            writer.Write(2L);
            writer.Write(0u);
            writer.Write(0u);
            writer.Write(Encoding.ASCII.GetBytes("hi"));
            return stream.ToArray();
        }
    }
}
