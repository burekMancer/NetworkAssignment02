using Unity.Netcode;
using UnityEngine;

namespace NetworkTankArena.Networking
{
    public enum MatchPhase : byte
    {
        WaitingForPlayers = 0,
        WaitingForReady = 1,
        Playing = 2,
        Countdown = 3,
        MatchEnded = 4
    }

    [DisallowMultipleComponent] // Prevents multiple instances of this component on the same GameObject
    [RequireComponent(typeof(NetworkObject))] // Ensures that a NetworkObject component is attached to the same GameObject
    public sealed class NetworkMatchState : NetworkBehaviour
    {
        private readonly NetworkVariable<MatchPhase> phase = new NetworkVariable<MatchPhase>(
            MatchPhase.WaitingForPlayers,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
            );
        
        [SerializeField] private float countdownDuration = 5f;

        private readonly NetworkVariable<double> countdownEndTime =
            new NetworkVariable<double>(
                0d,
                NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Server);
        
        [SerializeField] private float matchDuration = 60f;

        private readonly NetworkVariable<double> matchEndTime =
            new NetworkVariable<double>(
                0d,
                NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Server);

        public MatchPhase Phase => phase.Value; // Public getter for the current match phase

        public bool CanChangeReady =>
            Phase == MatchPhase.WaitingForPlayers ||
            Phase == MatchPhase.WaitingForReady ||
            Phase == MatchPhase.MatchEnded;
        
        public bool CanPlay => Phase == MatchPhase.Playing;


        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                EvaluateReadyGate();
            }
        }

        // Re-evaluate the pre-match gate from authoritative PlayerObjects.
        // The server is the only writer of MatchPhase.
        internal void EvaluateReadyGate()
        {
            if (!IsSpawned || !IsServer ||
                Phase == MatchPhase.Playing ||
                Phase == MatchPhase.Countdown)
            {
                return;
            }
        

            int connectedPlayers = 0;
            bool allReady = true;

            foreach (var pair in NetworkManager.ConnectedClients)
            {
                NetworkObject playerObject = pair.Value.PlayerObject; // pair = KeyValuePair<ulong, NetworkClient>
                if (playerObject == null || !playerObject.IsSpawned || !playerObject.TryGetComponent(out NetworkTankController player))
                {
                    continue;
                }

                connectedPlayers++;
                allReady &= player.IsReady;
            }

            if (Phase == MatchPhase.MatchEnded &&
                connectedPlayers >= 2 && !allReady)
            {
                return;
            }
            
            MatchPhase next = connectedPlayers < 2
                ? MatchPhase.WaitingForPlayers
                : allReady
                    ? MatchPhase.Countdown
                    : MatchPhase.WaitingForReady;

            if (phase.Value != next)
            {
                if (next == MatchPhase.Countdown)
                {
                    ResetRoundState();

                    countdownEndTime.Value =
                        NetworkManager.ServerTime.Time + countdownDuration;
                }

                phase.Value = next;
            }
        }
        private void Update()
        {
            if (!IsSpawned || !IsServer)
                return;

            double serverTime = NetworkManager.ServerTime.Time;

            if (Phase == MatchPhase.Countdown &&
                serverTime >= countdownEndTime.Value)
            {
                matchEndTime.Value = serverTime + matchDuration;

                phase.Value = MatchPhase.Playing;
            }
            else if (Phase == MatchPhase.Playing &&
                     serverTime >= matchEndTime.Value)
            {
                phase.Value = MatchPhase.MatchEnded;

                ClearAllProjectiles();
                ResetAllPlayersReady();
            }
        }
        private void ResetAllPlayersReady()
        {
            if (!IsSpawned || !IsServer)
                return;

            foreach (var pair in NetworkManager.ConnectedClients)
            {
                NetworkObject playerObject = pair.Value.PlayerObject;

                if (playerObject == null || !playerObject.IsSpawned)
                    continue;

                if (playerObject.TryGetComponent(
                        out NetworkTankController player))
                {
                    player.ResetReady();
                }
            }
        }
        
        private void ClearAllProjectiles()
        {
            if (!IsSpawned || !IsServer)
                return;

            foreach (var pair in NetworkManager.ConnectedClients)
            {
                NetworkObject playerObject = pair.Value.PlayerObject;

                if (playerObject == null || !playerObject.IsSpawned)
                    continue;

                if (playerObject.TryGetComponent(
                        out NetworkTankController player))
                {
                    player.ClearProjectiles();
                }
            }
        }
        
        private void ResetRoundState()
        {
            if (!IsSpawned || !IsServer)
                return;

            ClearAllProjectiles();

            NetworkDamageTestTarget target =
                FindFirstObjectByType<NetworkDamageTestTarget>();

            if (target != null)
            {
                target.ResetDamage();
            }
        }
        
        //CHECK!
        internal void NotifyPlayerDisconnected()
        {
            if (!IsSpawned || !IsServer)
                return;

            phase.Value = MatchPhase.WaitingForPlayers;

            countdownEndTime.Value = 0d;
            matchEndTime.Value = 0d;

            ClearAllProjectiles();
            ResetAllPlayersReady();
        }
        //CHECK!

        private void OnGUI()
        {
            if (!IsSpawned || !IsClient)
                return;

            string message = $"Match Phase: {Phase}";

            if (Phase == MatchPhase.Countdown)
            {
                double remaining = countdownEndTime.Value -
                                   NetworkManager.ServerTime.Time;

                int seconds = Mathf.CeilToInt(
                    Mathf.Max(0f, (float)remaining));

                message = $"Match starts in: {seconds}";
            }
            else if (Phase == MatchPhase.Playing)
            {
                double remaining = matchEndTime.Value -
                                   NetworkManager.ServerTime.Time;

                int seconds = Mathf.CeilToInt(
                    Mathf.Max(0f, (float)remaining));

                message = $"Time remaining: {seconds}";
            }
            else if (Phase == MatchPhase.MatchEnded)
            {
                message = "Match ended!";
            }

            GUI.Box(new Rect(12f, 225f, 300f, 42f), message);
        }
    }
}