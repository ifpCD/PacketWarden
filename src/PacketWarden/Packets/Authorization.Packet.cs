using MemoryPack;

[MemoryPackable]
public partial struct AuthorizationPacket : IPacket
{
    public string Password { get; set; }
}