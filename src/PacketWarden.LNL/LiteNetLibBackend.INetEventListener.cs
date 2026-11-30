using System;
using System.Net;
using System.Net.Sockets;
using LiteNetLib;

namespace PacketWarden.LiteNetLib;

public partial class LNLBackend
{
    void INetEventListener.OnConnectionRequest(ConnectionRequest request)
    {
        if (IsServer)
            request.AcceptIfKey(_connectionKey);
        else
            request.Reject();
    }

    void INetEventListener.OnPeerConnected(NetPeer peer)
    {
        if (IsServer)
        {
            OnPeerConnected?.Invoke(peer.Id);
            return;
        }

        IsClient = true;
        IsOnline = true;
        MyId = peer.RemoteId;

        OnNetworkCreated?.Invoke();
    }

    void INetEventListener.OnPeerDisconnected(NetPeer peer, DisconnectInfo disconnectInfo)
    {
        if (IsServer)
        {
            OnPeerDisconnected?.Invoke(peer.Id);
            return;
        }

        if (!IsClient)
            return;

        IsClient = false;
        IsOnline = false;
        MyId = INetworkTransport.LocalPeerId;

        OnNetworkDestroyed?.Invoke();
    }

    // Never throws: an exception escaping PollEvents drops every event queued behind it.
    void INetEventListener.OnNetworkReceive(
        NetPeer peer,
        NetPacketReader reader,
        byte channelNumber,
        DeliveryMethod deliveryMethod
    )
    {
        try
        {
            if (!reader.TryGetUInt(out uint id))
                Malformed(peer);
            else if (
                _receivers.TryGetValue(id, out Receiver receiver)
                && !receiver(reader.GetRemainingBytesSpan(), peer.Id)
            )
                Malformed(peer);
        }
        catch (Exception exception)
        {
            UnityEngine.Debug.LogException(exception);
        }
    }

    void Malformed(NetPeer peer)
    {
        if (IsServer)
            peer.Disconnect();
    }

    void INetEventListener.OnNetworkError(IPEndPoint endPoint, SocketError socketErrorCode) =>
        UnityEngine.Debug.Log($"[PacketWarden] Network error {socketErrorCode} with {endPoint}");

    void INetEventListener.OnNetworkReceiveUnconnected(
        IPEndPoint remoteEndPoint,
        NetPacketReader reader,
        UnconnectedMessageType messageType
    ) { }

    void INetEventListener.OnNetworkLatencyUpdate(NetPeer peer, int latency) { }
}
