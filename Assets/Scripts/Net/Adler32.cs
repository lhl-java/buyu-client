namespace BuyuClient.Net
{
    /// <summary>
    /// RFC 1950 Adler-32 checksum compatible with muduo ProtobufCodec used by
    /// xuanming-server-mmo gate and battle/fishing nodes.
    /// </summary>
    public static class Adler32
    {
        private const uint ModAdler = 65521;

        public static uint Compute(byte[] data, int offset, int length)
        {
            uint a = 1;
            uint b = 0;
            int end = offset + length;
            for (int i = offset; i < end; i++)
            {
                a = (a + data[i]) % ModAdler;
                b = (b + a) % ModAdler;
            }
            return (b << 16) | a;
        }
    }
}
