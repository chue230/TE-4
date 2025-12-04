using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace TextCompressor.Compression
{
    internal class Lz77Algorithm : ICompressionAlgorithm
    {
        public string Name => "LZ77";

        public CompressionAlgorithmType AlgorithmType => CompressionAlgorithmType.LZ77;


        private const int SearchWindowSize = 4096;
        private const int MinimumMatchLength = 3;

        public byte[] Compress(byte[] originalData)
        {
            if (originalData == null)
                throw new ArgumentNullException(nameof(originalData));

            if (originalData.Length == 0)
                return Array.Empty<byte>();

            using var outputStream = new MemoryStream();
            using var writer = new BinaryWriter(outputStream, Encoding.UTF8, true);

            int currentIndex = 0;
            int lastIndex = originalData.Length;

            while (currentIndex < lastIndex)
            {
                var bestMatch = FindBestMatch(originalData, currentIndex);

                if (bestMatch.Length >= MinimumMatchLength)
                {
                    bool hasNextByte = currentIndex + bestMatch.Length < lastIndex;
                    byte nextByte = hasNextByte ? originalData[currentIndex + bestMatch.Length] : (byte)0;

                    writer.Write((ushort)bestMatch.Offset);
                    writer.Write((ushort)bestMatch.Length);
                    writer.Write((byte)(hasNextByte ? 1 : 0));

                    if (hasNextByte)
                    {
                        writer.Write(nextByte);
                    }

                    currentIndex += bestMatch.Length + (hasNextByte ? 1 : 0);
                }
                else
                {
                    writer.Write((ushort)0);
                    writer.Write((ushort)0);
                    writer.Write((byte)1);
                    writer.Write(originalData[currentIndex]);
                    currentIndex++;
                }
            }

            writer.Flush();
            return outputStream.ToArray();
        }

        public byte[] Decompress(byte[] compressedData)
        {
            if (compressedData == null)
                throw new ArgumentNullException(nameof(compressedData));

            if (compressedData.Length == 0)
                return Array.Empty<byte>();

            using var inputStream = new MemoryStream(compressedData);
            using var reader = new BinaryReader(inputStream, Encoding.UTF8, true);

            var output = new List<byte>();

            while (inputStream.Position < inputStream.Length)
            {
                ushort offset = reader.ReadUInt16();
                ushort length = reader.ReadUInt16();
                byte hasNextByte = reader.ReadByte();

                if (offset == 0 && length == 0)
                {
                    // Literal
                    if (hasNextByte == 1)
                    {
                        byte value = reader.ReadByte();
                        output.Add(value);
                    }
                }
                else
                {
                    int copyFromIndex = output.Count - offset;

                    for (int i = 0; i < length; i++)
                    {
                        byte value = output[copyFromIndex + i];
                        output.Add(value);
                    }

                    if (hasNextByte == 1)
                    {
                        byte next = reader.ReadByte();
                        output.Add(next);
                    }
                }
            }

            return output.ToArray();
        }

        private (int Offset, int Length) FindBestMatch(byte[] data, int currentIndex)
        {
            int bestOffset = 0;
            int bestLength = 0;

            int searchWindowStart = Math.Max(0, currentIndex - SearchWindowSize);

            for (int index = searchWindowStart; index < currentIndex; index++)
            {
                int length = 0;

                while (currentIndex + length < data.Length &&
                       index + length < currentIndex &&
                       data[index + length] == data[currentIndex + length])
                {
                    length++;
                }

                if (length > bestLength && length >= MinimumMatchLength)
                {
                    bestLength = length;
                    bestOffset = currentIndex - index;
                }
            }

            return (bestOffset, bestLength);
        }
    }
}
