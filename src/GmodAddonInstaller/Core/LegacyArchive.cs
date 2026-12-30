using System;
using System.IO;
using SevenZip.Compression.LZMA;

namespace GmodAddonInstaller.Core
{
    /// <summary>Decompresses the LZMA files used by old Workshop addons.</summary>
    public static class LegacyArchive
    {
        /// <summary>Decompresses an LZMA "alone" stream into the output stream.</summary>
        public static void Decompress(Stream input, Stream output)
        {
            var header = new BinaryReader(input);
            var properties = header.ReadBytes(5);
            var size = header.ReadInt64();
            var decoder = new Decoder();
            decoder.SetDecoderProperties(properties);
            decoder.Code(input, output, input.Length - input.Position, size, null);
        }
    }
}
