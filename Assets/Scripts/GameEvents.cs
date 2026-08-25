using System;
using UnityEngine;

// Central place gameplay announces things that happened. UI, audio and FX all
// listen here instead of being wired directly into the gameplay scripts, so
// adding a new reaction never means editing the thing that caused it.
public static class GameEvents
{
    public static event Action<Vector3> Jumped;
    public static event Action<Vector3> DoubleJumped;
    public static event Action<Vector3, float> Landed;      // position, impact speed
    public static event Action<Vector3> Dashed;
    public static event Action<Vector3> Died;
    public static event Action<Vector3> Respawned;
    public static event Action<string, Vector3> CheckpointReached;
    public static event Action<Vector3> Collected;
    public static event Action<string> Hint;
    public static event Action Finished;

    public static void RaiseJumped(Vector3 at) { Jumped?.Invoke(at); }
    public static void RaiseDoubleJumped(Vector3 at) { DoubleJumped?.Invoke(at); }
    public static void RaiseLanded(Vector3 at, float impact) { Landed?.Invoke(at, impact); }
    public static void RaiseDashed(Vector3 at) { Dashed?.Invoke(at); }
    public static void RaiseDied(Vector3 at) { Died?.Invoke(at); }
    public static void RaiseRespawned(Vector3 at) { Respawned?.Invoke(at); }
    public static void RaiseCheckpointReached(string label, Vector3 at) { CheckpointReached?.Invoke(label, at); }
    public static void RaiseCollected(Vector3 at) { Collected?.Invoke(at); }
    public static void RaiseHint(string message) { Hint?.Invoke(message); }
    public static void RaiseFinished() { Finished?.Invoke(); }

    // Static events survive "Enter Play Mode Options" with domain reload off,
    // which would otherwise leave listeners from the previous run attached.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearSubscribers()
    {
        Jumped = null; DoubleJumped = null; Landed = null; Dashed = null;
        Died = null; Respawned = null; CheckpointReached = null;
        Collected = null; Hint = null; Finished = null;
    }
}
