# PacketWarden

**PacketWarden** is a zero-trust, packet-centric networking framework for **Unity** and **.NET**, built on **LiteNetLib** and **MemoryPack**.  

Each **PacketWarden** defines the processing pipeline for a specific packet type, centralizing dispatch, authority, authorization, rate limiting, server-side validation, client-side prediction, and packet application.  

Unlike higher-level networking frameworks such as **FishNet** and **Netcode for GameObjects** - **PacketWarden** avoids making implicit RPCs or automatic state synchronization the primary programming model. Instead, it provides an explicit, standardized, and inspectable approach to gameplay networking, where packet behavior and its associated policies are defined in one place.  

**PacketWarden** intentionally favors explicitness over convenience.  This introduces more upfront boilerplate, but makes networking behavior easier to trace, reason about, audit, and extend.

# Usage
```cs
[MemoryPackable]
public partial struct PlayerJumpPacket : IPacket
{
    [MemoryPackAllowSerialize]
    public Player player; // MemoryPack let you provide custom class serialization, such as a stable ID.
}

public class PlayerJumpPacketWarden : PacketWarden<PlayerJumpPacket>
{
    // Client sends this
    public void Send(Player player)
    {
        var packet = new PlayerJumpPacket { player = player };

        DispatchPacket(ref packet); // Hand off to PacketWarden internals.
    }

    // Authority                (Server-side gate; Anyone, Admin, Server Only)
    // Validate                 (Server-side packet-specific validation)
    // MutateApprovedPacket     (Server-side post-approval data stamping)
    // ProcessApprovedPacket    (Server-side routing tactic of an approved packet)
    // ApplyOptimistically      (Packet approval prediction for VFX/SFX)
    // ApplyRejection           (Client-side rollback tactic for packet rejections)

    // Whenever a packet has been approved by the server - it's broadcasted and sent here.
    protected override void Apply(PlayerJumpPacket packet, int peerId)
    {
        packet.player.Jump();
    }
}
```