using System;
using System.Collections.Generic;
using System.Net;
using LiteNetLib;
using LiteNetLib.Utils;
using MemoryPack;

namespace PacketWarden.LiteNetLib;

using static INetworkTransport;

public partial class LNLBackend : INetworkTransport, IDisposable, INetEventListener
{
    public bool IsServer { get; private set; } = false;
    public bool IsClient { get; private set; } = false;
    public bool IsHeadless { get; private set; } = false;
    public bool IsOnline { get; private set; } = false;

    public int MyId { get; private set; } = LocalPeerId;

    public Action OnNetworkCreated { get; set; }
    public Action OnNetworkDestroyed { get; set; }

    public Action<int> OnPeerConnected { get; set; }
    public Action<int> OnPeerDisconnected { get; set; }

    delegate bool Receiver(ReadOnlySpan<byte> payload, int peerId);

    readonly NetManager _netManager;
    readonly NetDataWriter _dataWriter = new();
    readonly Dictionary<uint, Receiver> _receivers = [];
    readonly string _connectionKey;

    public LNLBackend(string connectionKey = "PacketWarden")
    {
        _connectionKey = connectionKey;
        _netManager = new(this) { AutoRecycle = true };
        
    }

    public void Host(int port, bool headless = false)
    {
        _netManager.Start(port);

        IsServer = true;
        IsClient = false;
        IsHeadless = headless;
        IsOnline = true;

        OnNetworkCreated?.Invoke();
    }

    public void Connect(IPEndPoint endPoint)
    {
        if (!_netManager.IsRunning)
            _netManager.Start();

        _netManager.Connect(endPoint, _connectionKey);
    }

    public void Poll() => _netManager.PollEvents();

    public void Flush() => _netManager.TriggerUpdate();

    public void Dispose()
    {
        _netManager.Stop();

        bool wasOnline = IsOnline;
        IsServer = false;
        IsClient = false;
        IsOnline = false;
        MyId = LocalPeerId;

        if (wasOnline)
            OnNetworkDestroyed?.Invoke();
    }

    public void RegisterPacket<T>(NetPacketHandler<T> onReceive)
        where T : IPacket
    {
        uint id = PacketIdCache<T>.Id;

        if (_receivers.ContainsKey(id))
            throw new InvalidOperationException(
                $"Packet id {id} of {typeof(T).Name} is already registered."
            );

        _receivers.Add(
            id,
            (payload, peerId) =>
            {
                T packet = default;

                try
                {
                    if (MemoryPackSerializer.Deserialize(payload, ref packet) != payload.Length)
                        return false;
                }
                catch
                {
                    return false;
                }

                onReceive(ref packet, peerId);
                return true;
            }
        );
    }

    public void DeregisterPacket<T>()
        where T : IPacket => _receivers.Remove(PacketIdCache<T>.Id);

    public void DisconnectPeer(int peerId)
    {
        if (IsServer && _netManager.TryGetPeerById(peerId, out LiteNetPeer peer))
            _netManager.DisconnectPeer(peer);
    }

    public void SendData<T>(ref T packet, DeliveryType method)
        where T : IPacket
    {
        if (IsServer)
            _netManager.SendToAll(Write(ref packet), (DeliveryMethod)method);
        else if (IsClient && _netManager.FirstPeer != null)
            _netManager.FirstPeer.Send(Write(ref packet), (DeliveryMethod)method);
    }

    public void SendDataToPeer<T>(ref T packet, DeliveryType method, int peerId)
        where T : IPacket
    {
        if (_netManager.TryGetPeerById(peerId, out LiteNetPeer peer))
            peer.Send(Write(ref packet), (DeliveryMethod)method);
    }

    ReadOnlySpan<byte> Write<T>(ref T packet)
    {
        _dataWriter.Reset();
        _dataWriter.Put(PacketIdCache<T>.Id);
        _dataWriter.PutPackable(packet);
        return _dataWriter.AsReadOnlySpan();
    }
}
