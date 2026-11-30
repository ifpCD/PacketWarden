using System;

namespace PacketWarden;

public abstract partial class PacketWarden<T> : IDisposable
    where T : struct, IPacket
{
    #region Receiving
    void WhenReceivedInternal(ref T packet, int peerId)
    {
        if (Network.IsServer)
            WhenServerReceivesPacket(ref packet, peerId);
        else
            WhenClientReceivesPacket(ref packet, peerId);
    }

    void WhenRejectionReceivedInternal(ref RejectionPacket<T> packet, int peerId)
    {
        if (Network.IsClient)
            WhenClientReceivesRejection(ref packet, peerId);
    }
    #endregion

    #region Sending
    /// <summary>
    /// The entry point for sending a packet. <br/>
    /// Dispatches the packet to the network.<br/>
    /// Clients send to the server; the server processes and broadcasts.
    /// </summary>
    /// <param name="packet">The packet payload to send.</param>
    /// <param name="targetPeerId">If provided (and invoked by the server), the packet is sent only to this specific peer.</param>
    protected void DispatchPacket(ref T packet, int? targetPeerId = null)
    {
        if (!Network.IsServer && !Network.IsClient)
            return;

        if (!Network.IsHeadless && IsUnauthorized(INetworkTransport.LocalPeerId))
            return;

#if UNITY_EDITOR || DEBUG
        if (ShouldLog)
            UnityEngine.Debug.Log($"[PacketWarden] Sending {typeof(T).Name} at {UnityEngine.Time.time}");
#endif

        ApplyOptimistically(ref packet);

        if (Network.IsClient)
        {
            Network.SendData(ref packet, DeliveryType);
            return;
        }

        if (targetPeerId == null)
        {
            ProcessApprovedPacket(ref packet, INetworkTransport.LocalPeerId);
            return;
        }

        MutateApprovedPacket(ref packet, targetPeerId.Value);

        if (targetPeerId.Value == INetworkTransport.LocalPeerId)
            Apply(ref packet, INetworkTransport.LocalPeerId);
        else
            Network.SendDataToPeer(ref packet, DeliveryType, targetPeerId.Value);
    }
    #endregion

    #region Application Pipeline
    /// <summary>
    /// Called instantly upon dispatching the packet for Client-Side Prediction. <br/>
    /// Mutate local state here before the server confirms it. <br/>
    /// <b>WARNING: This should really only be used for SFX/VFX.</b>
    /// </summary>
    protected virtual void ApplyOptimistically(ref T packet) { }

    /// <summary>
    /// The core execution logic for this packet type. <br/>
    /// Executed locally on the server immediately, and on clients once received from the server.
    /// </summary>
    /// <param name="packet">The deserialized packet payload.</param>
    /// <param name="peerId">The ID of the peer who sent it.</param>
    protected abstract void Apply(ref T packet, int peerId);
    #endregion
}
