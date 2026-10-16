using System;
using LiteNetLib;

public partial class LNLBackend : INetworkTransport, IDisposable, INetEventListener
{
    public string GetAdminAuthorizationPassword(int peerId) => null;
}
