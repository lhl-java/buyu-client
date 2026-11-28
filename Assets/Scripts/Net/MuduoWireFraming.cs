using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace BuyuClient.Net
{
    public readonly struct WireFrame
    {
        public string TypeName { get; }
        public byte[] Payload { get; }

        public WireFrame(string typeName, byte[] payload)
        {
            TypeName = typeName;
            Payload = payload;
        }
    }

    /// <summary>
    /// Wire envelope compatible with muduo ProtobufCodec on xuanming-server-mmo:
    ///   [len:int32 BE]             bytes of (nameLen + typeName + body + adler32)
    ///   [nameLen:int32 BE]         length of typeName including trailing '\0'
    ///   [typeName:nameLen bytes]   ASCII protobuf full message name + '\0'
    ///   [body:variable]            serialized protobuf payload
    ///   [adler32:int32 BE]         adler32(nameLen || typeName || body)
    ///
    /// Used identically over native TCP streams and binary WebSocket frames.
    /// </summary>
    public static class MuduoWireFraming
    {
        private const int HeaderLen = sizeof(int);
        private const int MinMessageLen = 2 * HeaderLen + 2;
        private const int MaxFrameLen = 64 * 1024 * 1024;

        public static byte[] Encode(string typeName, byte[] payload)
        {
            if (string.IsNullOrEmpty(typeName))
                throw new ArgumentException("typeName must not be empty", nameof(typeName));

            payload ??= Array.Empty<byte>();
            byte[] nameBytes = Encoding.ASCII.GetBytes(typeName);
            int nameLen = nameBytes.Length + 1;

            int frameLen = HeaderLen + nameLen + payload.Length + HeaderLen;
            byte[] buf = new byte[HeaderLen + frameLen];

            BinaryPrimitives.WriteInt32BigEndian(buf.AsSpan(0, 4), frameLen);

            int p = HeaderLen;
            BinaryPrimitives.WriteInt32BigEndian(buf.AsSpan(p, 4), nameLen);
            p += 4;

            Buffer.BlockCopy(nameBytes, 0, buf, p, nameBytes.Length);
            p += nameBytes.Length;
            buf[p++] = 0;

            if (payload.Length > 0)
            {
                Buffer.BlockCopy(payload, 0, buf, p, payload.Length);
                p += payload.Length;
            }

            uint checksum = Adler32.Compute(buf, HeaderLen, p - HeaderLen);
            BinaryPrimitives.WriteInt32BigEndian(buf.AsSpan(p, 4), unchecked((int)checksum));
            return buf;
        }

        public static bool TryDecode(byte[] buffer, int offset, int available, out WireFrame frame, out int consumed)
        {
            frame = default;
            consumed = 0;
            if (available < MinMessageLen + HeaderLen) return false;

            int len = BinaryPrimitives.ReadInt32BigEndian(buffer.AsSpan(offset, 4));
            if (len < MinMessageLen || len > MaxFrameLen)
                throw new InvalidDataException($"MuduoWireFraming: invalid frame length {len}");

            int totalNeeded = HeaderLen + len;
            if (available < totalNeeded) return false;

            int p = offset + HeaderLen;
            int nameLen = BinaryPrimitives.ReadInt32BigEndian(buffer.AsSpan(p, 4));
            p += 4;
            if (nameLen <= 0 || nameLen > len - HeaderLen - HeaderLen)
                throw new InvalidDataException($"MuduoWireFraming: invalid nameLen {nameLen}");

            string typeName = Encoding.ASCII.GetString(buffer, p, nameLen - 1);
            p += nameLen;

            int bodyLen = len - HeaderLen - nameLen - HeaderLen;
            byte[] body = bodyLen > 0 ? new byte[bodyLen] : Array.Empty<byte>();
            if (bodyLen > 0)
                Buffer.BlockCopy(buffer, p, body, 0, bodyLen);
            p += bodyLen;

            uint expected = unchecked((uint)BinaryPrimitives.ReadInt32BigEndian(buffer.AsSpan(p, 4)));
            uint actual = Adler32.Compute(buffer, offset + HeaderLen, len - HeaderLen);
            if (expected != actual)
                throw new InvalidDataException($"MuduoWireFraming: adler32 mismatch for {typeName}");

            frame = new WireFrame(typeName, body);
            consumed = totalNeeded;
            return true;
        }
    }
}
