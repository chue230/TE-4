using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace TextCompressor.Compression
{
    internal class Lz78Algorithm : ICompressionAlgorithm
    {
        public string Name => "LZ78";

        public CompressionAlgorithmType AlgorithmType => CompressionAlgorithmType.LZ78;


        public byte[] Compress(byte[] originalData)
        {
            if (originalData == null)
                throw new ArgumentNullException(nameof(originalData));

            if (originalData.Length == 0)
                return Array.Empty<byte>();

            using var outputStream = new MemoryStream();
            using var writer = new BinaryWriter(outputStream, Encoding.UTF8, true);

            // Diccionario: índice -> bytes (phrase)
            var dictionary = new List<byte[]> { Array.Empty<byte>() };

            int currentIndex = 0;

            while (currentIndex < originalData.Length)
            {
                int bestIndex = 0;
                int bestLength = 0;

                // Buscar la entrada más larga que coincida
                for (int i = 1; i < dictionary.Count; i++)
                {
                    var phrase = dictionary[i];
                    int phraseLength = phrase.Length;

                    if (phraseLength == 0)
                        continue;

                    if (currentIndex + phraseLength > originalData.Length)
                        continue;

                    bool match = true;

                    for (int j = 0; j < phraseLength; j++)
                    {
                        if (originalData[currentIndex + j] != phrase[j])
                        {
                            match = false;
                            break;
                        }
                    }

                    if (match && phraseLength > bestLength)
                    {
                        bestLength = phraseLength;
                        bestIndex = i;
                    }
                }

                int lengthToCopy = bestLength;
                bool hasNextByte = currentIndex + lengthToCopy < originalData.Length;
                byte nextByte = hasNextByte ? originalData[currentIndex + lengthToCopy] : (byte)0;

                writer.Write((ushort)bestIndex);
                writer.Write((byte)(hasNextByte ? 1 : 0));

                if (hasNextByte)
                {
                    writer.Write(nextByte);
                }

                // Nueva frase en el diccionario
                var prefix = dictionary[bestIndex];
                byte[] newPhrase;

                if (hasNextByte)
                {
                    newPhrase = new byte[prefix.Length + 1];
                    Buffer.BlockCopy(prefix, 0, newPhrase, 0, prefix.Length);
                    newPhrase[prefix.Length] = nextByte;
                }
                else
                {
                    newPhrase = prefix;
                }

                dictionary.Add(newPhrase);

                currentIndex += lengthToCopy + (hasNextByte ? 1 : 0);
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

            var dictionary = new List<byte[]> { Array.Empty<byte>() };
            var output = new List<byte>();

            while (inputStream.Position < inputStream.Length)
            {
                ushort prefixIndex = reader.ReadUInt16();
                byte hasNextByte = reader.ReadByte();
                byte nextByte = 0;

                if (hasNextByte == 1)
                {
                    nextByte = reader.ReadByte();
                }

                byte[] prefix = dictionary[prefixIndex];

                byte[] phrase;

                if (hasNextByte == 1)
                {
                    phrase = new byte[prefix.Length + 1];
                    Buffer.BlockCopy(prefix, 0, phrase, 0, prefix.Length);
                    phrase[prefix.Length] = nextByte;
                }
                else
                {
                    phrase = prefix;
                }

                output.AddRange(phrase);
                dictionary.Add(phrase);
            }

            return output.ToArray();
        }
    }
}
