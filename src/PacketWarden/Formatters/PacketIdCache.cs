using System;

namespace PacketWarden;

// p1 todo: stop using this
public static class PacketIdCache<T>
{
    public static readonly uint Id = Hash(typeof(T), 2166136261);

    // FNV-1a of the type name without assembly qualifiers, generic arguments included
    static uint Hash(Type type, uint hash)
    {
        string name = (type.IsGenericType ? type.GetGenericTypeDefinition() : type).FullName;

        for (int i = 0; i < name.Length; i++)
            hash = (hash ^ name[i]) * 16777619;

        if (type.IsGenericType)
        {
            foreach (Type argument in type.GetGenericArguments())
                hash = Hash(argument, hash);
        }

        return hash;
    }
}
