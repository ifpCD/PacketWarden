using System;

namespace PacketWarden;

/// <summary>
/// The core abstract manager for a specific network packet. <br/>
/// Handles rate limiting, authority validation, sanitization, server-side broadcasting, <br/>
/// and client-side prediction (optimistic execution). <br/>
/// </summary>
/// <typeparam name="T">The packet struct managed by this warden.</typeparam>
public abstract partial class PacketWarden<T> : IDisposable
    where T : struct, IPacket
{
    public PacketWarden(INetworkTransport network)
    {
        Network = network;
        Network.RegisterPacket<T>(WhenReceivedInternal);
        Network.RegisterPacket<RejectionPacket<T>>(WhenRejectionReceivedInternal);
        Network.OnPeerConnected += _serverRateLimiter.Remove;

        IsRegistered = true;
    }

    public virtual void Dispose()
    {
        if (!IsRegistered)
            return;

        Network.DeregisterPacket<T>();
        Network.DeregisterPacket<RejectionPacket<T>>();
        Network.OnPeerConnected -= _serverRateLimiter.Remove;

        IsRegistered = false;
    }

    protected INetworkTransport Network { get; }

    public bool IsRegistered { get; private set; }

    readonly TokenBucketRateLimiter<int> _serverRateLimiter = new();

    #region Configuration
    /// <summary>Defines the rate limiting policy for this packet on the server side. Defaults to Disabled.</summary>
    protected virtual RateLimitConfig ServerRateLimit => RateLimitPresets.Disabled;

    protected virtual DeliveryType DeliveryType => DeliveryType.ReliableOrdered;
    protected virtual Authority Authority => Authority.Anyone;

    protected virtual bool ShouldLog => false;
    #endregion
}
