PacketWarden is a Zero-Trust Command-Pattern Networking Framework for Unity and .NET built atop of LiteNetLib and MemoryPack.  

Every PacketWarden is a class that controls the dispatch, client prediction, server validation, rate limitting, authorization, and the application of a defined struct.  

Unlike solutions like FishNet or Netcode For Gameobjects - PacketWarden expliticly avoids implicit RPC or state synchronization tactics across the domain, instead guardrailing the gameplay networking design towards a standardized and easily introspectable pattern.  

# Usage
Out the box, PacketWarden requires more boilerplate.  
```cs
[MemoryPackable]
public partial struct MoneyResyncPacket : IPacket
{
    [MemoryPackAllowSerialize]
    public Player player; // MemoryPack allows you to provide custom class serialization, such as a stable ID.
    public int newMoney;
}

public class MoneyResyncPacketWarden : LambdaPacketWarden<MoneyResyncPacket>
{
    public void Send(Player player, int newMoney)
    {
        var packet = new MoneyResyncPacket
        {
            player = player,
            newMoney = newMoney
        };

        DispatchPacket(ref packet); // Hand off to PacketWarden internals where it's auto serialized and dispatched.
    }

    // PacketWarden internals will invoke this if the packet has been approved.
    protected override void Apply(MoneyResyncPacket packet, int peerId)
    {
        packet.player.Context.SetMoney(packet.newMoney);
    }

    // ApplyOptimistically      (Client Prediction for VFX/SFX)
    // ApplyRejection           (Client Rollback tactic for packet rejection)
    // Authority                (Anyone, Admin, Server Only)
    // Validate                 (Server-side packet validation)
    // MutateApprovedPacket     (Server-side post-approval data stamping)
    // ProcessApprovedPacket    (Server-side routing of an approved packet)
}
```