using System;

public interface IOwnedPacket : IPacket
{
    public int OwnerId { get; set; }
    
}