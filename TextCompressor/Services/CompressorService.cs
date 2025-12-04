using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using TextCompressor.Compression;
using TextCompressor.Models;

namespace TextCompressor.Services
{
    internal static class CompressorService
    {
        public static CompressionStats CompressFiles(
            IList<string> filePaths,
            CompressionAlgorithmType algorithmType,
            string outputFilePath)
        {
            if (filePaths == null || filePaths.Count == 0)
                throw new ArgumentException("Debes seleccionar al menos un archivo.", nameof(filePaths));

            var algorithm = CreateAlgorithm(algorithmType);
            var archive = new MyZipArchive();

            long totalOriginalSize = 0;
            long totalCompressedSize = 0;

            long memoryBefore = GC.GetTotalMemory(true);
            var stopwatch = Stopwatch.StartNew();

            foreach (string filePath in filePaths)
            {
                byte[] originalData = File.ReadAllBytes(filePath);
                totalOriginalSize += originalData.Length;

                byte[] compressedData = algorithm.Compress(originalData);
                totalCompressedSize += compressedData.Length;

                var entry = new MyZipEntry
                {
                    FileName = Path.GetFileName(filePath),
                    Algorithm = algorithmType,
                    OriginalLength = originalData.LongLength,
                    CompressedLength = compressedData.LongLength,
                    CompressedData = compressedData
                };

                archive.Entries.Add(entry);
            }

            archive.Save(outputFilePath);

            stopwatch.Stop();
            long memoryAfter = GC.GetTotalMemory(true);

            double ratio = totalOriginalSize > 0
                ? (double)totalCompressedSize / totalOriginalSize
                : 1.0;

            return new CompressionStats
            {
                Duration = stopwatch.Elapsed,
                MemoryBytes = Math.Max(0, memoryAfter - memoryBefore),
                OriginalSizeBytes = totalOriginalSize,
                CompressedSizeBytes = totalCompressedSize,
                CompressionRatio = ratio
            };
        }

        public static CompressionStats DecompressArchive(string archiveFilePath, string outputFolder)
        {
            Directory.CreateDirectory(outputFolder);

            long memoryBefore = GC.GetTotalMemory(true);
            var stopwatch = Stopwatch.StartNew();

            var archive = MyZipArchive.Load(archiveFilePath);

            long totalOriginalSize = 0;
            long totalCompressedSize = 0;

            foreach (var entry in archive.Entries)
            {
                var algorithm = CreateAlgorithm(entry.Algorithm);
                byte[] decompressed = algorithm.Decompress(entry.CompressedData);

                totalOriginalSize += decompressed.Length;
                totalCompressedSize += entry.CompressedData.LongLength;

                string outputPath = Path.Combine(outputFolder, entry.FileName);
                File.WriteAllBytes(outputPath, decompressed);
            }

            stopwatch.Stop();
            long memoryAfter = GC.GetTotalMemory(true);

            double ratio = totalOriginalSize > 0
                ? (double)totalCompressedSize / totalOriginalSize
                : 1.0;

            return new CompressionStats
            {
                Duration = stopwatch.Elapsed,
                MemoryBytes = Math.Max(0, memoryAfter - memoryBefore),
                OriginalSizeBytes = totalOriginalSize,
                CompressedSizeBytes = totalCompressedSize,
                CompressionRatio = ratio
            };
        }

        private static ICompressionAlgorithm CreateAlgorithm(CompressionAlgorithmType type)
        {
            return type switch
            {
                CompressionAlgorithmType.Huffman => new HuffmanAlgorithm(),
                CompressionAlgorithmType.LZ77 => new Lz77Algorithm(),
                CompressionAlgorithmType.LZ78 => new Lz78Algorithm(),
                _ => throw new NotSupportedException($"Algoritmo no soportado: {type}")
            };
        }
    }
}
