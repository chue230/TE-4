namespace TextCompressor.Compression
{
    internal interface ICompressionAlgorithm
    {
        string Name { get; }

        CompressionAlgorithmType AlgorithmType { get; }

        byte[] Compress(byte[] originalData);

        byte[] Decompress(byte[] compressedData);
    }
}
