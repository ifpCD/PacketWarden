using System;
using System.Diagnostics;

namespace PacketWarden;

public abstract partial class PacketWarden<T> : IDisposable
    where T : struct, IPacket
{
    /// <summary>
    /// Standard server-side pipeline for incoming packets. <br/>
    /// RateLimit -> Authority -> Validate -> ProcessApprovedPacket
    /// </summary>
    protected void WhenServerReceivesPacket(ref T packet, int peerId)
    {
#if UNITY_EDITOR || DEBUG
        if (ShouldLog)
            UnityEngine.Debug.Log($"[PacketWarden] Receiving {typeof(T).Name} from Peer {peerId} at {UnityEngine.Time.time}");
#endif

        if (!TryPassServerRateLimit(in packet, peerId))
            return;

        if (IsUnauthorized(peerId))
        {
            SendRejection(in packet, peerId, new Rejection(RejectReason.Unauthorized));
            return;
        }

        Rejection rejection = Validate(ref packet, peerId);

        if (rejection.IsRejected)
        {
            SendRejection(in packet, peerId, rejection);
            return;
        }

        ProcessApprovedPacket(ref packet, peerId);
    }

    protected bool TryPassServerRateLimit(in T packet, int peerId)
    {
        RateLimitConfig config = ServerRateLimit;

        if (!config.Enabled)
            return true;

        double nowSeconds = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

        if (_serverRateLimiter.TryConsume(peerId, nowSeconds, in config, out bool notify))
            return true;

        if (notify)
            OnRateLimited(in packet, peerId, in config);

        switch (config.Action)
        {
            case RateLimitAction.Reject:
                if (notify)
                    SendRejection(in packet, peerId, new Rejection(RejectReason.RateLimited));
                return false;
            case RateLimitAction.Disconnect:
                Network.DisconnectPeer(peerId);
                return false;
            default:
                return false;
        }
    }

    /// <summary>
    /// Whether a peer may send this packet. By default only the server may send anything above <see cref="Authority.Anyone"/>.
    /// </summary>
    protected virtual bool IsUnauthorized(int peerId) => Authority != Authority.Anyone && peerId != INetworkTransport.LocalPeerId;

    /// <summary>
    /// Sanitize and validate a client's packet (ownership, ranges, game rules). <br/>
    /// Return <see cref="Rejection.None"/> to accept.
    /// </summary>
    protected virtual Rejection Validate(ref T packet, int peerId) => Rejection.None;

    /// <summary>
    /// Called after a packet passes all validation and rate limits on the server. <br/>
    /// Mutates the packet, broadcasts it to clients, and applies it locally. <br/>
    /// <b>OVERRIDE THIS METHOD ONLY TO DEFER PACKET APPLICATION OR MODIFY WHO GETS THE INFORMATION <br/>
    /// USE MUTATEAPPROVEDPACKET AND APPLY FOR ALL THE ACTUAL PACKET LOGIC</b>
    /// </summary>
    protected virtual void ProcessApprovedPacket(ref T packet, int peerId)
    {
        MutateApprovedPacket(ref packet, peerId);
        Network.SendData(ref packet, DeliveryType);
        Apply(ref packet, peerId);
    }

    /// <summary>
    /// Allows the server to alter packet data before broadcasting it (e.g., forcing a server-authoritative Timestamp).
    /// </summary>
    protected virtual void MutateApprovedPacket(ref T packet, int peerId) { }

    /// <summary>
    /// Sends a <see cref="RejectionPacket{T}"/> back to the offending peer.
    /// </summary>
    protected void SendRejection(in T packet, int peerId, Rejection rejection)
    {
        RejectionPacket<T> rejected = new()
        {
            Payload = packet,
            Reason = rejection.Reason,
            Code = rejection.Code,
        };

        Network.SendDataToPeer(ref rejected, DeliveryType, peerId);
    }

    /// <summary>
    /// Invoked when a peer exceeds the ServerRateLimit threshold, at most once per RejectCooldownSeconds.
    /// </summary>
    protected virtual void OnRateLimited(in T packet, int peerId, in RateLimitConfig config) =>
        UnityEngine.Debug.Log($"Rate-limiting peer {peerId}, Packet {typeof(T).Name}");
}
