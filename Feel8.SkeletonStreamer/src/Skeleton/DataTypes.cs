using System;
using System.Collections.Generic;
using System.Text;

namespace SkeletonStreamer.Skeleton
{
    public struct BoneData
    {
        public string name;
        public float x, y, z;
        public float qw, qx, qy, qz;
    };

    public struct SkeletonData
    {
        public string modelName;
        public long timestamp; // in milliseconds
        public string schema; // VAMFemale@1.0, VAMMale@1.0, VAMDildo@1.0
        public BoneData[] bones;
    };

    public static class SkeletonDataSerializer
    {
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
        private static readonly BoneData[] EmptyBones = new BoneData[0];

        public static byte[] Serialize(SkeletonData skeleton)
        {
            var bones = skeleton.bones ?? EmptyBones;

            var builder = new ByteBuilder();
            WriteAlignedString(builder, skeleton.modelName);
            builder.AddUInt64(unchecked((ulong)Math.Max(0L, skeleton.timestamp)));
            WriteAlignedString(builder, skeleton.schema);
            builder.AddInt32(bones.Length);

            for (int i = 0; i < bones.Length; i++)
            {
                var bone = bones[i];
                WriteAlignedString(builder, bone.name);
                builder.AddFloat(bone.x);
                builder.AddFloat(bone.y);
                builder.AddFloat(bone.z);
                builder.AddFloat(bone.qw);
                builder.AddFloat(bone.qx);
                builder.AddFloat(bone.qy);
                builder.AddFloat(bone.qz);
            }

            return builder.ToArray();
        }

        private static void WriteAlignedString(ByteBuilder builder, string value)
        {
            var bytes = Utf8NoBom.GetBytes(value ?? string.Empty);
            builder.AddBytes(bytes);
            builder.AddByte(0);
            PadStreamTo4Bytes(builder);
        }

        private static void PadStreamTo4Bytes(ByteBuilder builder)
        {
            var paddingNeeded = (int)((4 - (builder.Length & 0x03)) & 0x03);
            for (var i = 0; i < paddingNeeded; i++)
            {
                builder.AddByte(0);
            }
        }

        private sealed class ByteBuilder
        {
            private readonly List<byte> _buffer = new List<byte>(1024);

            public int Length { get { return _buffer.Count; } }

            public void AddByte(byte value)
            {
                _buffer.Add(value);
            }

            public void AddBytes(byte[] bytes)
            {
                if (bytes != null && bytes.Length > 0)
                    _buffer.AddRange(bytes);
            }

            public void AddInt32(int value)
            {
                var bytes = BitConverter.GetBytes(value);
                _buffer.AddRange(bytes);
            }

            public void AddUInt64(ulong value)
            {
                var bytes = BitConverter.GetBytes(value);
                _buffer.AddRange(bytes);
            }

            public void AddFloat(float value)
            {
                var bytes = BitConverter.GetBytes(value);
                _buffer.AddRange(bytes);
            }

            public byte[] ToArray()
            {
                return _buffer.ToArray();
            }
        }
    }
}
