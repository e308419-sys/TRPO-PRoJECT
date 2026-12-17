// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.IO;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Dependency-free PNG writer (RGBA8, uncompressed "stored" deflate blocks).
    /// Output bytes are identical on every platform, which makes golden-image tests possible and lets the
    /// engine export outside Unity. Inside Unity, <c>ForgeTextureUtility.EncodePng</c> uses Unity's
    /// compressed encoder instead.
    /// </summary>
    public static class PngWriter
    {
        private static readonly byte[] Signature =
        {
            137,
            80,
            78,
            71,
            13,
            10,
            26,
            10
        };
        private static uint[] _crcTable;
        public static byte[] Encode(PixelImage image)
        {
            if (image == null)
                throw new ArgumentNullException(nameof(image));
            int rowBytes = image.Width * 4 + 1;
            var raw = new byte[rowBytes * image.Height];
            for (int y = 0; y < image.Height; y++)
            {
                int o = y * rowBytes;
                raw[o++] = 0; // filter: none
                for (int x = 0; x < image.Width; x++)
                {
                    PixelColor c = image.Pixels[y * image.Width + x];
                    raw[o++] = c.r;
                    raw[o++] = c.g;
                    raw[o++] = c.b;
                    raw[o++] = c.a;
                }
            }

            using (var png = new MemoryStream())
            {
                png.Write(Signature, 0, Signature.Length);
                var header = new byte[13];
                WriteBigEndian(header, 0, (uint)image.Width);
                WriteBigEndian(header, 4, (uint)image.Height);
                header[8] = 8; // bit depth
                header[9] = 6; // colour type RGBA
                header[10] = 0; // compression
                header[11] = 0; // filter
                header[12] = 0; // interlace
                WriteChunk(png, "IHDR", header);
                WriteChunk(png, "IDAT", ZlibStored(raw));
                WriteChunk(png, "IEND", new byte[0]);
                return png.ToArray();
            }
        }

        private static byte[] ZlibStored(byte[] data)
        {
            using (var z = new MemoryStream())
            {
                z.WriteByte(0x78);
                z.WriteByte(0x01);
                int offset = 0;
                do
                {
                    int length = Math.Min(65535, data.Length - offset);
                    bool final = offset + length >= data.Length;
                    z.WriteByte((byte)(final ? 1 : 0));
                    z.WriteByte((byte)(length & 0xFF));
                    z.WriteByte((byte)(length >> 8));
                    z.WriteByte((byte)(~length & 0xFF));
                    z.WriteByte((byte)((~length >> 8) & 0xFF));
                    z.Write(data, offset, length);
                    offset += length;
                }
                while (offset < data.Length);
                uint a = 1, b = 0;
                for (int i = 0; i < data.Length; i++)
                {
                    a = (a + data[i]) % 65521U;
                    b = (b + a) % 65521U;
                }

                var adler = new byte[4];
                WriteBigEndian(adler, 0, (b << 16) | a);
                z.Write(adler, 0, 4);
                return z.ToArray();
            }
        }

        private static void WriteChunk(Stream stream, string type, byte[] data)
        {
            var length = new byte[4];
            WriteBigEndian(length, 0, (uint)data.Length);
            stream.Write(length, 0, 4);
            var typeBytes = new byte[4];
            for (int i = 0; i < 4; i++)
                typeBytes[i] = (byte)type[i];
            stream.Write(typeBytes, 0, 4);
            stream.Write(data, 0, data.Length);
            uint crc = 0xFFFFFFFFU;
            crc = UpdateCrc(crc, typeBytes);
            crc = UpdateCrc(crc, data);
            var crcBytes = new byte[4];
            WriteBigEndian(crcBytes, 0, crc ^ 0xFFFFFFFFU);
            stream.Write(crcBytes, 0, 4);
        }

        private static uint UpdateCrc(uint crc, byte[] bytes)
        {
            if (_crcTable == null)
            {
                var table = new uint[256];
                for (uint n = 0; n < 256; n++)
                {
                    uint c = n;
                    for (int k = 0; k < 8; k++)
                        c = (c & 1) != 0 ? 0xEDB88320U ^ (c >> 1) : c >> 1;
                    table[n] = c;
                }

                _crcTable = table;
            }

            for (int i = 0; i < bytes.Length; i++)
                crc = _crcTable[(crc ^ bytes[i]) & 0xFF] ^ (crc >> 8);
            return crc;
        }

        private static void WriteBigEndian(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte)(value >> 24);
            buffer[offset + 1] = (byte)(value >> 16);
            buffer[offset + 2] = (byte)(value >> 8);
            buffer[offset + 3] = (byte)value;
        }
    }
}
