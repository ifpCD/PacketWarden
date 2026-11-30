using System;
using LiteNetLib;

namespace PacketWarden.LiteNetLib;

public partial class LNLBackend : INetworkTransport, IDisposable, INetEventListener
{
    public string GetAdminAuthorizationPassword(int peerId) => null;
}
