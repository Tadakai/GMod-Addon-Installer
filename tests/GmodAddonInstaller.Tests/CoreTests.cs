using System;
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
