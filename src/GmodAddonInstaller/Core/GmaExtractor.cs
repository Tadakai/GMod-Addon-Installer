using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace GmodAddonInstaller.Core
{
    /// <summary>Reads Garry's Mod addon archives (GMA).</summary>
    public static class GmaExtractor
    {
        /// <summary>Extracts every file of a GMA stream and returns the file count.</summary>
        public static int Extract(Stream input, string destination)
        {
            var reader = new BinaryReader(input, Encoding.UTF8);
            var entries = ReadIndex(reader);
            foreach (var entry in entries)
            {
                var path = SafePath(destination, entry.Key);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var output = File.Create(path))
                    Copy(input, output, entry.Value);
            }
            return entries.Count;
        }

        private static List<KeyValuePair<string, long>> ReadIndex(BinaryReader reader)
        {
            if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "GMAD")
                throw new InvalidDataException("The file is not a GMA archive.");
            var version = reader.ReadByte();
            reader.ReadBytes(16); // Steam ID and timestamp
            if (version > 1)
                while (ReadText(reader).Length > 0) { } // required content list
            for (var i = 0; i < 3; i++) ReadText(reader); // name, description, author
            reader.ReadInt32(); // addon version

            var entries = new List<KeyValuePair<string, long>>();
            while (reader.ReadUInt32() != 0)
            {
                var name = ReadText(reader);
                var size = reader.ReadInt64();
                reader.ReadUInt32(); // CRC
                entries.Add(new KeyValuePair<string, long>(name, size));
            }
            return entries;
        }

        private static string ReadText(BinaryReader reader)
        {
            var bytes = new List<byte>();
            for (var b = reader.ReadByte(); b != 0; b = reader.ReadByte()) bytes.Add(b);
            return Encoding.UTF8.GetString(bytes.ToArray());
        }

        private static string SafePath(string root, string name)
        {
            // Archive paths are untrusted and must stay inside the destination.
            var parts = name.Split('/', '\\');
            if (parts.Any(p => p.Length == 0 || p == "." || p == ".." || p.Contains(":")))
                throw new InvalidDataException("Unsafe path in archive: " + name);
            return parts.Aggregate(root, Path.Combine);
        }

        private static void Copy(Stream input, Stream output, long size)
        {
            var buffer = new byte[81920];
            while (size > 0)
            {
                var read = input.Read(buffer, 0, (int)Math.Min(buffer.Length, size));
                if (read == 0) throw new InvalidDataException("The archive is truncated.");
                output.Write(buffer, 0, read);
                size -= read;
            }
        }
    }
}
