using System;
using LiteNetLib.Utils;
using MemoryPack;

namespace PacketWarden.LiteNetLib;

public static class MemoryPackLiteNetExtension
{
    [ThreadStatic]
    private static NetDataWriterBufferWriter _cachedBufferWriter;

    /// <summary>
    /// Serializes a MemoryPackable object directly into the NetDataWriter.
    /// </summary>
    public static void PutPackable<T>(this NetDataWriter writer, in T value)
    {
        _cachedBufferWriter ??= new NetDataWriterBufferWriter();

        _cachedBufferWriter.Writer = writer;

        try
        {
            MemoryPackSerializer.Serialize(_cachedBufferWriter, in value);
        }
        finally
        {
            _cachedBufferWriter.Writer = null;
        }
    }
}
