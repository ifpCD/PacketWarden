using System;

namespace PacketWarden;

using static INetworkTransport;

public class LocalBackend : INetworkTransport
{
    public bool IsServer => true;
    public bool IsClient => false;
    public bool IsHeadless => false;
    public bool IsOnline => false;

    public int MyId => LocalPeerId;

    public Action OnNetworkCreated { get; set; }
    public Action OnNetworkDestroyed { get; set; }

    public Action<int> OnPeerConnected { get; set; }
    public Action<int> OnPeerDisconnected { get; set; }

    public void Dispose() { }

    public void RegisterPacket<T>(NetPacketHandler<T> onReceive)
        where T : IPacket { }

    public void DeregisterPacket<T>()
        where T : IPacket { }

    public void SendData<T>(ref T packet, DeliveryType method)
        where T : IPacket { }

    public void SendDataToPeer<T>(ref T packet, DeliveryType method, int peerId)
        where T : IPacket { }

    public void DisconnectPeer(int peerId) { }

    public string GetAdminAuthorizationPassword(int peerId) => null;

    public void Poll() { }

    public void Flush() { }
}
