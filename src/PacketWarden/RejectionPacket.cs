using MemoryPack;

namespace PacketWarden;

public enum RejectReason : byte
{
    None,
    RateLimited,
    Unauthorized,
    Invalid,
}

public readonly struct Rejection
{
    public readonly RejectReason Reason;
    public readonly ushort Code;

    public Rejection(RejectReason reason, ushort code = 0)
    {
        Reason = reason;
        Code = code;
    }

    public bool IsRejected => Reason != RejectReason.None;

    public static Rejection None => default;

    public static Rejection Invalid(ushort code = 0) => new(RejectReason.Invalid, code);
}

/// <summary>
/// A wrapper packet used when the server explicitly rejects a client's packet.
/// </summary>
/// <typeparam name="T">The original packet type that was rejected.</typeparam>
[MemoryPackable]
public partial struct RejectionPacket<T> : IPacket
    where T : struct, IPacket
{
    public T Payload;
    public RejectReason Reason;
    public ushort Code;
}
