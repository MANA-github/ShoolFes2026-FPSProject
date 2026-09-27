using UnityEngine;
using UnityEngine.SceneManagement;

public partial class UdpNetworkClient
{
    public bool IsSpectating { get; private set; }
    public string SpectatorStatus { get; private set; }
    private long spectatorRevision;
    private float nextSpectatorRequest, lastSpectatorSnapshot;

    void UpdateSpectatorConnection()
    {
        if (!IsSpectating) return;
        if (Time.unscaledTime >= nextSpectatorRequest)
        {
            SendMessageToServer($"SPECTATE,{SelectedPlayerCount}");
            nextSpectatorRequest = Time.unscaledTime + 1;
        }
        if (Time.unscaledTime - lastSpectatorSnapshot > 5)
            SpectatorStatus = "Connecting to spectator server...  (Esc / Options: leave)";
    }

    void StopSpectatingConnection()
    {
        if (!IsSpectating) return;
        SendMessageToServer("UNSPECTATE");
        IsSpectating = false;
        client?.Close();
        client = null;
        spectatorRevision = 0;
        ResetMatchData();
    }

    public void LeaveSpectating()
    {
        if (!IsSpectating) return;
        PrepareForLobby();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (SceneManager.GetActiveScene().name != "Lobby") LoadSceneIfNeeded("Lobby");
        else
        {
            if (matchingOverlay != null) matchingOverlay.SetActive(false);
            if (matchingButton != null) matchingButton.interactable = true;
            if (statusText != null) statusText.text = "Ready to match";
        }
    }

    // Spectators stay in the field between rounds. Only this sequenced snapshot
    // changes their lifecycle; delayed player-only result packets cannot load UI.
    bool HandleSpectatorMessage(string[] p)
    {
        if (!IsSpectating) return p[0].StartsWith("SPECTATOR_");
        if (p[0] == "SPECTATOR_WAIT")
        {
            if (p.Length == 3 && long.TryParse(p[1], out long revision) && revision > spectatorRevision
                && int.TryParse(p[2], out int count) && count == SelectedPlayerCount)
            {
                spectatorRevision = revision;
                lastSpectatorSnapshot = Time.unscaledTime;
                SpectatorStatus = $"Waiting for a {(count == 4 ? "2 vs 2" : "1 vs 1")} game...";
                roundPlaying = BattleStarted = false;
                PlayerStates.Clear();
                ProjectileVisual.ClearAll();
                FlagView.ClearAll();
                FlagsActive = false;
                if (statusText != null) statusText.text = SpectatorStatus;
            }
            return true;
        }
        if (p[0] == "SPECTATOR_STATE")
        {
            if (p.Length != 10 || !long.TryParse(p[1], out long revision) || revision <= spectatorRevision
                || !int.TryParse(p[2], out int token) || token < RoundToken
                || !int.TryParse(p[3], out int round) || !TryParseFloat(p[4], out float time)
                || !int.TryParse(p[5], out int count) || count != SelectedPlayerCount
                || !int.TryParse(p[7], out int blue) || !int.TryParse(p[8], out int red)
                || !int.TryParse(p[9], out int winner)) return true;
            string phase = p[6];
            if (phase != "RoundLoading" && phase != "RoundCountdown" && phase != "RoundPlaying"
                && phase != "RoundResult" && phase != "MatchEnded") return true;
            spectatorRevision = revision;
            lastSpectatorSnapshot = Time.unscaledTime;
            if (token != RoundToken)
            {
                PlayerStates.Clear();
                ProjectileVisual.ClearAll();
                FlagView.ClearAll();
                FlagsActive = false;
            }
            RoundToken = token;
            CurrentRound = round;
            MatchPlayerCount = count;
            Player1Wins = blue;
            Player2Wins = red;
            RoundWinnerId = winner;
            MatchFinished = phase == "MatchEnded";
            MatchWinnerId = MatchFinished ? (blue >= 2 ? 1 : 2) : -1;
            remainingTime = phase == "RoundResult" || MatchFinished ? 0 : time;
            isMatching = false;
            roundPlaying = true; // Keep receiving player state even during result pauses.
            BattleStarted = phase == "RoundPlaying";
            if (!BattleStarted) { ProjectileVisual.ClearAll(); FlagView.ClearAll(); FlagsActive = false; }
            SpectatorStatus = phase == "RoundLoading" ? "Loading players..."
                : phase == "RoundCountdown" ? "Battle starting..."
                : phase == "RoundResult" ? "Round finished - waiting for next round"
                : MatchFinished ? $"Match finished: {(blue >= 2 ? "BLUE" : "RED")} wins" : "Live";
            LoadSceneIfNeeded("Map_2v2_FPS_Greybox(ver1.1)");
            return true;
        }
        if (p[0] == "SPECTATOR_REJECTED" || p[0] == "SERVER_FULL" || p[0] == "INVALID_MODE")
        {
            LeaveSpectating();
            if (statusText != null) statusText.text = "Unable to spectate this server.";
            return true;
        }
        if (!BattleStarted && (p[0] == "PROJECTILE" || p[0] == "PROJECTILE_IMPACT" || p[0] == "FLAG_STATE"))
            return true;
        // Live visual packets use the existing decoding. Game progression and
        // readiness remain exclusive to players and never originate from viewers.
        return p[0] != "PLAYER_STATE" && p[0] != "PROJECTILE" && p[0] != "PROJECTILE_IMPACT"
            && p[0] != "KILL_LOG" && p[0] != "FLAG_STATE" && p[0] != "WEAPON_CONFIG" && p[0] != "PONG";
    }
}
