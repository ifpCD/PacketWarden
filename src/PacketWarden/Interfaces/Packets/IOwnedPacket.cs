using System;

namespace PacketWarden;

public interface IOwnedPacket : IPacket
{
    public int OwnerId { get; set; }
    
}