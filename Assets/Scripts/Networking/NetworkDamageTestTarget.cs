using NetworkTankArena.Combat;
using Unity.Netcode;
using UnityEngine;

namespace NetworkTankArena.Networking
{
    /// <summary>Persistent server result for the combat lab. No health or destruction rules.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkDamageTestTarget : NetworkBehaviour, IDamageable
    {
        private readonly NetworkVariable<int> hitCount = new NetworkVariable<int>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> accumulatedDamage = new NetworkVariable<int>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public int HitCount => hitCount.Value;
        public int AccumulatedDamage => accumulatedDamage.Value;

        public void ApplyDamage(int amount, GameObject source)
        {
            if (!IsSpawned || !IsServer || !isActiveAndEnabled || amount <= 0)
                return;

            // Keep the teaching counters nonnegative even in a very long-running session.
            hitCount.Value = (int)System.Math.Min(int.MaxValue, (long)hitCount.Value + 1);
            accumulatedDamage.Value = (int)System.Math.Min(int.MaxValue, (long)accumulatedDamage.Value + amount);
        }
        
        internal void ResetDamage()
        {
            if (!IsSpawned || !IsServer)
                return;

            hitCount.Value = 0;
            accumulatedDamage.Value = 0;
        }

        private void OnGUI()
        {
            if (!IsSpawned || !IsClient)
                return;

            GUI.Box(new Rect(12f, 335f, 300f, 50f),
                $"Damage test target\nHits: {HitCount}   Damage: {AccumulatedDamage}");
        }
    }
}
