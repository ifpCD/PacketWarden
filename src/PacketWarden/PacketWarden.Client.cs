using System;

namespace PacketWarden;

public abstract partial class PacketWarden<T> : IDisposable
    where T : struct, IPacket
{
    protected virtual void WhenClientReceivesPacket(ref T packet, int peerId)
    {
#if UNITY_EDITOR || DEBUG
        if (ShouldLog)
            UnityEngine.Debug.Log($"[PacketWarden] Receiving {typeof(T).Name} from Server at {UnityEngine.Time.time}");
#endif
        Apply(ref packet, peerId);
    }

    protected void WhenClientReceivesRejection(ref RejectionPacket<T> rejectedPacket, int peerId)
    {
#if UNITY_EDITOR || DEBUG
        if (ShouldLog)
            UnityEngine.Debug.Log($"[PacketWarden] Server rejected {typeof(T).Name}: {rejectedPacket.Reason} ({rejectedPacket.Code})");
#endif
        ApplyRejection(ref rejectedPacket.Payload, new Rejection(rejectedPacket.Reason, rejectedPacket.Code));
    }

    /// <summary>
    /// Fallback logic invoked on the client if the server rejects this packet. <br/>
    /// Used to rollback state changes made in <see cref="ApplyOptimistically"/>.
    /// </summary>
    protected virtual void ApplyRejection(ref T packet, Rejection rejection) { }
}
