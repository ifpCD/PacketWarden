# PacketWarden

**PacketWarden** is an under development, zero-trust packet-centric game networking framework for **Unity** and **.NET**, built with **LiteNetLib** and **MemoryPack**.  

Each **PacketWarden** defines the processing pipeline for a specific packet type, centralizing dispatch, authorization, rate limiting, server-side validation, optimistic prediction, and packet application.  

Unlike higher-level networking frameworks such as **FishNet** and **Netcode for GameObjects** - **PacketWarden** avoids making implicit RPCs or automatic state synchronization the primary programming model. Instead, it provides an explicit, standardized, and inspectable approach to gameplay networking, where packet behavior and its associated policies are defined in one place.  

**PacketWarden** intentionally favors explicitness over convenience - this introduces more upfront boilerplate, but makes networking behavior easier to trace, reason about, audit, and extend.

# Usage
```cs
[MemoryPackable]
public partial struct PlayerJumpPacket : IPacket
{
    [MemoryPackAllowSerialize]
    public Player player; // MemoryPack let you provide custom class serialization, such as a stable ID.
}

// The networking backend can be overriden per PacketWarden for a custom INetworkTranspot implementation
public class PlayerJumpPacketWarden : PacketWarden<PlayerJumpPacket>
{
    // Client/Server sends
    public void Send(Player player)
    {
        var packet = new PlayerJumpPacket { player = player };

        DispatchPacket(ref packet); // Hand off to PacketWarden internals.
    }

    // Client/Server invokes on own packet
    // ApplyOptimistically      (Packet approval prediction for VFX/SFX)

    // if client sends, the server invokes:
    // IsAuthorized             (Server-side gate; Anyone, Admin, Server Only)
    // Validate                 (Server-side packet-specific validation)
    // MutateApprovedPacket     (Server-side post-approval data stamping)
    // ProcessApprovedPacket    (Server-side routing tactic of an approved packet)

    // Whenever a packet has been approved by the server - it's broadcasted and sent here.
    protected override void Apply(ref PlayerJumpPacket packet, int peerId)
    {
        packet.player.Jump();
    }

    // If server rejects, client invokes:
    // ApplyRejection           (Client-side rollback tactic for packet rejections)
}
```