using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.LowLevel;

// Polls at the start of EarlyUpdate and flushes at the end of PostLateUpdate.
[NoAutoStaticsCleanup]
public static class PacketWardenUnityManager
{
    struct PacketWardenPoll { }

    struct PacketWardenFlush { }

    static readonly List<INetworkTransport> _transports = new();

    public static void Drive(INetworkTransport transport)
    {
        if (!_transports.Contains(transport))
            _transports.Add(transport);
    }

    public static void Release(INetworkTransport transport) => _transports.Remove(transport);

    static void Poll()
    {
        for (int i = 0; i < _transports.Count; i++)
            _transports[i].Poll();
    }

    static void Flush()
    {
        for (int i = 0; i < _transports.Count; i++)
            _transports[i].Flush();
    }

    static void Quit()
    {
        for (int i = _transports.Count - 1; i >= 0; i--)
            _transports[i].Dispose();

        _transports.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Initialize()
    {
        _transports.Clear();

        Application.quitting -= Quit;
        Application.quitting += Quit;

        PlayerLoopSystem root = PlayerLoop.GetCurrentPlayerLoop();

        bool polls = Insert(ref root, typeof(UnityEngine.PlayerLoop.EarlyUpdate), typeof(PacketWardenPoll), Poll, first: true);
        bool flushes = Insert(ref root, typeof(UnityEngine.PlayerLoop.PostLateUpdate), typeof(PacketWardenFlush), Flush, first: false);

        if (polls || flushes)
            PlayerLoop.SetPlayerLoop(root);
    }

    static bool Insert(ref PlayerLoopSystem root, Type phase, Type type, PlayerLoopSystem.UpdateFunction update, bool first)
    {
        for (int i = 0; i < root.subSystemList.Length; i++)
        {
            if (root.subSystemList[i].type != phase)
                continue;

            PlayerLoopSystem[] systems = root.subSystemList[i].subSystemList;

            if (Array.Exists(systems, system => system.type == type))
                return false;

            int at = first ? 0 : systems.Length;
            var inserted = new PlayerLoopSystem[systems.Length + 1];
            Array.Copy(systems, 0, inserted, 0, at);
            inserted[at] = new PlayerLoopSystem { type = type, updateDelegate = update };
            Array.Copy(systems, at, inserted, at + 1, systems.Length - at);

            root.subSystemList[i].subSystemList = inserted;
            return true;
        }

        return false;
    }
}
