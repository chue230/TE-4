using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TextCompressor.Compression;

namespace TextCompressor.Models
{
    internal class MyZipArchive
    {
        private static readonly byte[] HeaderMagic = Encoding.ASCII.GetBytes("MYZIP1");

        public List<MyZipEntry> Entries { get; } = new();

        public void Save(string filePath)
        {
            using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
            using var writer = new BinaryWriter(stream, Encoding.UTF8, true);

            writer.Write(HeaderMagic);
            writer.Write(Entries.Count);

            foreach (var entry in Entries)
            {
                writer.Write(entry.FileName);
                writer.Write((int)entry.Algorithm);
                writer.Write(entry.OriginalLength);
                writer.Write(entry.CompressedLength);
                writer.Write(entry.CompressedData.Length);
                writer.Write(entry.CompressedData);
            }

            writer.Flush();
        }

        public static MyZipArchive Load(string filePath)
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            using var reader = new BinaryReader(stream, Encoding.UTF8, true);

            var header = reader.ReadBytes(HeaderMagic.Length);

            if (!IsValidHeader(header))
                throw new InvalidDataException("El archivo no es un .myzip válido.");

            int entryCount = reader.ReadInt32();
            var archive = new MyZipArchive();

            for (int i = 0; i < entryCount; i++)
            {
                var entry = new MyZipEntry
                {
                    FileName = reader.ReadString(),
                    Algorithm = (CompressionAlgorithmType)reader.ReadInt32(),
                    OriginalLength = reader.ReadInt64(),
                    CompressedLength = reader.ReadInt64()
                };

                int dataLength = reader.ReadInt32();
                entry.CompressedData = reader.ReadBytes(dataLength);

                archive.Entries.Add(entry);
            }

            return archive;
        }

        private static bool IsValidHeader(byte[] header)
        {
            if (header.Length != HeaderMagic.Length)
                return false;

            for (int i = 0; i < HeaderMagic.Length; i++)
            {
                if (header[i] != HeaderMagic[i])
                    return false;
            }

            return true;
        }
    }
}
