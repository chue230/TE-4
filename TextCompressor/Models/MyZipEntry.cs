using System;
using TextCompressor.Compression;

namespace TextCompressor.Models
{
    internal class MyZipEntry
    {
        public string FileName { get; set; } = string.Empty;

        public CompressionAlgorithmType Algorithm { get; set; }

        public long OriginalLength { get; set; }

        public long CompressedLength { get; set; }

        public byte[] CompressedData { get; set; } = Array.Empty<byte>();
    }
}
