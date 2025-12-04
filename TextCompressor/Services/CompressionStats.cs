using System;

namespace TextCompressor.Services
{
    internal class CompressionStats
    {
        public TimeSpan Duration { get; set; }

        public long MemoryBytes { get; set; }

        public long OriginalSizeBytes { get; set; }

        public long CompressedSizeBytes { get; set; }

        // CompressedSize / OriginalSize (ejemplo: 0.4 = 40%)
        public double CompressionRatio { get; set; }
    }
}
