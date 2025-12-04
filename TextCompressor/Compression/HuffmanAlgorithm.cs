using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace TextCompressor.Compression
{
    internal class HuffmanAlgorithm : ICompressionAlgorithm
    {
        public string Name => "Huffman";

        public CompressionAlgorithmType AlgorithmType => CompressionAlgorithmType.Huffman;

        private class HuffmanNode
        {
            public byte? Symbol;
            public int Frequency;
            public HuffmanNode? Left;
            public HuffmanNode? Right;

            public bool IsLeaf => Left == null && Right == null;
        }

        // ------------------- INTERFAZ -------------------

        public byte[] Compress(byte[] originalData)
        {
            if (originalData == null)
                throw new ArgumentNullException(nameof(originalData));

            if (originalData.Length == 0)
                return Array.Empty<byte>();

            var frequencyTable = BuildFrequencyTable(originalData);
            var rootNode = BuildHuffmanTree(frequencyTable);
            var encodingTable = BuildEncodingTable(rootNode);

            string bitsAsText = ConvertDataToBitString(originalData, encodingTable);
            byte[] bitBytes = ConvertBitStringToBytes(bitsAsText);

            return SerializeCompressedData(encodingTable, bitsAsText.Length, bitBytes);
        }

        public byte[] Decompress(byte[] compressedData)
        {
            if (compressedData == null)
                throw new ArgumentNullException(nameof(compressedData));

            if (compressedData.Length == 0)
                return Array.Empty<byte>();

            using var inputStream = new MemoryStream(compressedData);
            using var reader = new BinaryReader(inputStream, Encoding.UTF8, true);

            var decodingTable = ReadDecodingTable(reader);
            int totalBits = reader.ReadInt32();
            int byteCount = reader.ReadInt32();
            byte[] bitBytes = reader.ReadBytes(byteCount);

            string bitString = ConvertBytesToBitString(bitBytes, totalBits);

            return DecodeData(bitString, decodingTable);
        }

        // ------------------- COMPRESIÓN -------------------

        private Dictionary<byte, int> BuildFrequencyTable(byte[] data)
        {
            var frequencies = new Dictionary<byte, int>();

            foreach (byte b in data)
            {
                if (!frequencies.ContainsKey(b))
                {
                    frequencies[b] = 0;
                }

                frequencies[b]++;
            }

            return frequencies;
        }

        private HuffmanNode BuildHuffmanTree(Dictionary<byte, int> frequencies)
        {
            var nodes = new List<HuffmanNode>();

            foreach (var (symbol, frequency) in frequencies)
            {
                nodes.Add(new HuffmanNode
                {
                    Symbol = symbol,
                    Frequency = frequency
                });
            }

            while (nodes.Count > 1)
            {
                nodes = nodes.OrderBy(n => n.Frequency).ToList();

                var left = nodes[0];
                var right = nodes[1];

                nodes.RemoveAt(0);
                nodes.RemoveAt(0);

                var parent = new HuffmanNode
                {
                    Symbol = null,
                    Frequency = left.Frequency + right.Frequency,
                    Left = left,
                    Right = right
                };

                nodes.Add(parent);
            }

            return nodes[0];
        }

        private Dictionary<byte, string> BuildEncodingTable(HuffmanNode root)
        {
            var encodingTable = new Dictionary<byte, string>();
            BuildEncodingTableRecursive(root, "", encodingTable);
            return encodingTable;
        }

        private void BuildEncodingTableRecursive(
            HuffmanNode node,
            string prefix,
            Dictionary<byte, string> encodingTable)
        {
            if (node.IsLeaf)
            {
                if (prefix == "")
                    prefix = "0"; // caso especial: solo un símbolo

                encodingTable[node.Symbol!.Value] = prefix;
                return;
            }

            if (node.Left != null)
            {
                BuildEncodingTableRecursive(node.Left, prefix + "0", encodingTable);
            }

            if (node.Right != null)
            {
                BuildEncodingTableRecursive(node.Right, prefix + "1", encodingTable);
            }
        }

        private string ConvertDataToBitString(byte[] data, Dictionary<byte, string> encodingTable)
        {
            var builder = new StringBuilder();

            foreach (byte b in data)
            {
                builder.Append(encodingTable[b]);
            }

            return builder.ToString();
        }

        private byte[] ConvertBitStringToBytes(string bits)
        {
            int totalBits = bits.Length;
            int byteCount = (totalBits + 7) / 8;
            var result = new byte[byteCount];

            int bitIndexInByte = 0;
            int currentByte = 0;
            int resultIndex = 0;

            foreach (char bitChar in bits)
            {
                currentByte <<= 1;

                if (bitChar == '1')
                {
                    currentByte |= 1;
                }

                bitIndexInByte++;

                if (bitIndexInByte == 8)
                {
                    result[resultIndex] = (byte)currentByte;
                    resultIndex++;
                    bitIndexInByte = 0;
                    currentByte = 0;
                }
            }

            if (bitIndexInByte > 0)
            {
                currentByte <<= (8 - bitIndexInByte);
                result[resultIndex] = (byte)currentByte;
            }

            return result;
        }

        private byte[] SerializeCompressedData(
            Dictionary<byte, string> encodingTable,
            int totalBits,
            byte[] bitBytes)
        {
            using var outputStream = new MemoryStream();
            using var writer = new BinaryWriter(outputStream, Encoding.UTF8, true);

            writer.Write(encodingTable.Count);

            foreach (var (symbol, code) in encodingTable)
            {
                writer.Write(symbol);
                writer.Write(code.Length);
                writer.Write(code);
            }

            writer.Write(totalBits);
            writer.Write(bitBytes.Length);
            writer.Write(bitBytes);

            writer.Flush();
            return outputStream.ToArray();
        }

        // ------------------- DESCOMPRESIÓN -------------------

        private Dictionary<string, byte> ReadDecodingTable(BinaryReader reader)
        {
            int entryCount = reader.ReadInt32();
            var table = new Dictionary<string, byte>();

            for (int i = 0; i < entryCount; i++)
            {
                byte symbol = reader.ReadByte();
                int length = reader.ReadInt32();
                string code = reader.ReadString();
                table[code] = symbol;
            }

            return table;
        }

        private string ConvertBytesToBitString(byte[] bytes, int totalBits)
        {
            var builder = new StringBuilder(totalBits);

            int bitsRead = 0;

            foreach (byte b in bytes)
            {
                for (int bitIndex = 7; bitIndex >= 0 && bitsRead < totalBits; bitIndex--)
                {
                    int bit = (b >> bitIndex) & 1;
                    builder.Append(bit == 1 ? '1' : '0');
                    bitsRead++;
                }
            }

            return builder.ToString();
        }

        private byte[] DecodeData(string bitString, Dictionary<string, byte> decodingTable)
        {
            var output = new List<byte>();
            var currentCode = new StringBuilder();

            foreach (char bit in bitString)
            {
                currentCode.Append(bit);

                if (decodingTable.TryGetValue(currentCode.ToString(), out var symbol))
                {
                    output.Add(symbol);
                    currentCode.Clear();
                }
            }

            return output.ToArray();
        }
    }
}
