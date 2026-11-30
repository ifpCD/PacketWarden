namespace PacketWarden;

interface IPeer
{
    int Id { get; }
    Authority Priviledge { get; }
}
