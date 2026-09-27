using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Sockets;
using System.Net;
using Stopwatch = System.Diagnostics.Stopwatch;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class UdpNetworkClient : MonoBehaviour
{
    // サーバーメッセージ処理
    void HandleServerMessage(string message)
    {
        if (inLobby || IsOfflineTest) return;
        if (verboseNetworkLogs && !message.StartsWith("PLAYER_STATE,") && !message.StartsWith("PROJECTILE,")) Debug.Log($"Server -> {message}");
        string[] parts = message.Split(',');
        if (HandleSpectatorMessage(parts)) return;
        switch (parts[0])
        {
            case "MATCH_STATUS":
                if (isMatching && parts.Length == 3 && int.TryParse(parts[1], out int joined)
                    && int.TryParse(parts[2], out int wanted) && wanted == SelectedPlayerCount && statusText != null)
                    statusText.text = $"{(wanted == 4 ? "2 vs 2" : "1 vs 1")}  {joined} / {wanted}\nWaiting for players...";
                break;
            case "INVALID_MODE":
                HandleMatchingError("対戦人数が不正です", "Invalid player count.");
                break;
            case "PONG":
                if (parts.Length == 2 && long.TryParse(parts[1], out long pong) && pong == pendingPing && pong > 0)
                {
                    // Timestamp at socket reception excludes main-thread queue delay (shown separately).
                    PingMilliseconds = (float)((lastReceivedAt - pong) * 1000.0 / Stopwatch.Frequency);
                    lastPongTime = Time.unscaledTime;
                    pendingPing = 0;
                }
                break;
            case "FLAG_STATE":
                if (roundPlaying && parts.Length == 10
                    && int.TryParse(parts[1], out int flagRound) && flagRound == RoundToken
                    && int.TryParse(parts[2], out int team) && team == 0
                    && TryParseFloat(parts[3], out float fx) && TryParseFloat(parts[4], out float fy)
                    && TryParseFloat(parts[5], out float fz)
                    && long.TryParse(parts[6], out long flagRevision)
                    && TryParseFloat(parts[7], out float blueHold) && TryParseFloat(parts[8], out float redHold)
                    && int.TryParse(parts[9], out int contested))
                {
                    FlagsActive = true;
                    FlagView.Receive(team, new Vector3(fx, fy, fz), flagRevision, blueHold, redHold, contested != 0);
                }
                break;
            case "KILL_LOG":
                ReceiveKillHistory(parts);
                break;
            case "WEAPON_CONFIG":
                if (WeaponDefinitions.Receive(parts)) receivedWeaponConfigs.Add(parts[1]);
                break;
            case "MELEE_SWING":
                if (roundPlaying && parts.Length == 3 && int.TryParse(parts[1], out int meleeRound) && meleeRound == RoundToken
                    && int.TryParse(parts[2], out int attacker))
                {
                    if (attacker == PlayerId && !IsSpectating)
                        FindObjectOfType<WeaponController>()?.ShowKnifeSwing();
                    else
                        foreach (var view in FindObjectsOfType<RemotePlayerView>())
                            if (view.PlayerId == attacker)
                            {
                                view.GetComponentInChildren<PlayerAvatarMotion>()?.PlayKnifeAttack();
                                break;
                            }
                }
                break;
            case "INVALID_LOADOUT":
                HandleMatchingError("武器選択が不正です", "Invalid loadout");
                break;
            case "PROJECTILE":
                if (roundPlaying) ProjectileVisual.ReceiveFlight(parts, RoundToken);
                break;
            case "PROJECTILE_IMPACT":
                if (roundPlaying) ProjectileVisual.ReceiveImpact(parts, RoundToken);
                break;
            case "PLAYER_STATE":
                HandlePlayerState(parts);
                break;
            case "BATTLE_COUNTDOWN":
                if (parts.Length >= 3 && int.TryParse(parts[1], out int preparingRound)
                    && preparingRound == RoundToken && roundPlaying && !BattleStarted
                    && TryParseFloat(parts[2], out float seconds))
                    BattleCountdown = seconds;
                break;
            case "BATTLE_START":
                if (parts.Length >= 2 && int.TryParse(parts[1], out int playingRound)
                    && playingRound == RoundToken && roundPlaying && !MatchFinished)
                    BattleStarted = true;
                break;
            // PLAYER_ID
            case "PLAYER_ID":
                HandlePlayerId(parts);
                break;
            // 最初のラウンド
            // MATCH_START,1,180
            case "MATCH_START":
                HandleMatchStart(parts);
                break;
            // Round2以降
            // ROUND_START,2,180
            case "ROUND_START":
                HandleRoundStart(parts);
                break;
            // 時間
            case "TIME":
                HandleTime(parts);
                break;
            // ラウンド終了
            case "ROUND_END":
                HandleRoundEnd(parts);
                break;
            // READY確認
            case "ROUND_READY_ACK":
                Debug.Log("ROUND_READYをサーバーが受理");
                break;
            // BO3終了
            case "MATCH_END":
                HandleMatchEnd(parts);
                break;
            // Error系
            case "SERVER_FULL":
                HandleMatchingError("サーバーが満員です", "Server is full.");
                break;
            case "MATCH_ALREADY_STARTED":
                HandleMatchingError("すでに試合が開始されています", "Match already started.");
                break;
            default:
                Debug.LogWarning($"不明なメッセージ: {message}");
                break;
        }
    }

    // 接続エラー時のUI更新
    void HandleMatchingError(string error, string status)
    {
        if (!isMatching) return;
        Debug.LogWarning(error);
        isMatching = false;
        inLobby = true;
        if (matchingOverlay != null) matchingOverlay.SetActive(false);
        if (statusText != null)
        {
            statusText.text = status;
        }
        if (matchingButton != null)
        {
            matchingButton.interactable = true;
        }
    }

    void HandlePlayerId(string[] parts)
    {
        if (parts.Length < 2)
        {
            return;
        }
        if (!isMatching) return;
        if (int.TryParse(parts[1], out int id) && id >= 1 && id <= SelectedPlayerCount
            && parts.Length >= 3 && int.TryParse(parts[2], out int count) && count == SelectedPlayerCount)
        {
            playerId = id;
            MatchPlayerCount = count;
            Debug.Log($"Player{playerId}として登録");
            if (statusText != null)
            {
                statusText.text = $"Player {playerId}\nWaiting for players...";
            }
        }
    }

    // MATCH_START
    void HandleMatchStart(string[] parts)
    {
        // The start packet carries identity too, so a dropped/reordered PLAYER_ID is harmless.
        if (isMatching && parts.Length >= 6 && int.TryParse(parts[4], out int assigned)
            && int.TryParse(parts[5], out int count) && count == SelectedPlayerCount
            && assigned >= 1 && assigned <= count)
        {
            playerId = assigned;
            MatchPlayerCount = count;
        }
        // Keep retrying CONNECT if PLAYER_ID was lost before MATCH_START arrived.
        if (playerId < 1) return;
        if (!TryReadRoundStart(parts, out int round, out float time))
        {
            return;
        }

        if (parts.Length < 4 || !int.TryParse(parts[3], out int token)
            || token <= RoundToken || MatchFinished) return;
        RoundToken = token;
        PlayerStates.Clear();
        ProjectileVisual.ClearAll();
        FlagView.ClearAll();
        FlagsActive = false;
        positionSequence = actionSequence = 0;
        SetRoundState(round, time);
        MatchFinished = false;
        MatchWinnerId = -1;
        isMatching = false;

        Debug.Log($"MATCH START Round{CurrentRound}");
        LoadSceneIfNeeded("Map_2v2_FPS_Greybox(ver1.1)");
    }

    // ROUND_START
    void HandleRoundStart(string[] parts)
    {
        if (!TryReadRoundStart(parts, out int round, out float time))
        {
            return;
        }

        if (parts.Length < 4 || !int.TryParse(parts[3], out int token)
            || token <= RoundToken || MatchFinished) return;
        RoundToken = token;
        PlayerStates.Clear();
        ProjectileVisual.ClearAll();
        FlagView.ClearAll();
        FlagsActive = false;
        positionSequence = actionSequence = 0;
        SetRoundState(round, time);
        Debug.Log($"ROUND {CurrentRound} START");
        LoadSceneIfNeeded("Map_2v2_FPS_Greybox(ver1.1)");
    }

    static bool TryReadRoundStart(string[] parts, out int round, out float time)
    {
        round = 0;
        time = 0f;
        if (parts.Length < 3)
        {
            Debug.LogError($"{parts[0]}の形式が不正です");
            return false;
        }

        return int.TryParse(parts[1], out round) && TryParseFloat(parts[2], out time);
    }

    void SetRoundState(int round, float time)
    {
        CurrentRound = round;
        remainingTime = time;
        RoundWinnerId = -1;
        roundPlaying = true;
        BattleStarted = false;
        BattleCountdown = -1f;
    }

    // TIME
    void HandleTime(string[] parts)
    {
        if (parts.Length < 3 || !int.TryParse(parts[2], out int token) || token != RoundToken || !roundPlaying) return;
        if (TryParseFloat(parts[1], out float serverTime))
        {
            /*
             * サーバーとの差が大きい場合のみ補正。
             *
             * 0.2秒程度の差なら
             * Unity側の表示をそのまま使う。
             */
            if (Mathf.Abs(remainingTime - serverTime) > 0.2f)
            {
                remainingTime = serverTime;
            }
        }
    }

    // ROUND_END,round,winner,p1Wins,p2Wins
    void HandleRoundEnd(string[] parts)
    {
        if (parts.Length < 6 || !int.TryParse(parts[5], out int endToken) || endToken != RoundToken)
        {
            Debug.LogError("ROUND_ENDの形式が不正です");
            return;
        }
        int.TryParse(parts[1], out int round);
        int.TryParse(parts[2], out int winnerId);
        int.TryParse(parts[3], out int p1Wins);
        int.TryParse(parts[4], out int p2Wins);
        if (MatchFinished || round < CurrentRound) return;
        CurrentRound = round;
        RoundWinnerId = winnerId;
        Player1Wins = p1Wins;
        Player2Wins = p2Wins;
        if (p1Wins >= 2 || p2Wins >= 2)
        {
            MatchFinished = true;
            MatchWinnerId = p1Wins >= 2 ? 1 : 2;
        }
        remainingTime = 0f;
        roundPlaying = false;
        BattleStarted = false;
        Debug.Log($"ROUND {CurrentRound} END Winner = Player{RoundWinnerId} Score = {Player1Wins}-{Player2Wins}");
        ProjectileVisual.ClearAll();
        FlagView.ClearAll();
        FlagsActive = false;
        LoadSceneIfNeeded("result");
    }

    // MATCH_END,winner,p1Wins,p2Wins
    void HandleMatchEnd(string[] parts)
    {
        if (parts.Length < 5 || !int.TryParse(parts[4], out int endToken) || endToken != RoundToken)
        {
            Debug.LogError("MATCH_ENDの形式が不正です");
            return;
        }
        int.TryParse(parts[1], out int winnerId);
        int.TryParse(parts[2], out int p1Wins);
        int.TryParse(parts[3], out int p2Wins);
        MatchFinished = true;
        MatchWinnerId = winnerId;
        Player1Wins = p1Wins;
        Player2Wins = p2Wins;
        roundPlaying = false;
        BattleStarted = false;
        remainingTime = 0f;
        Debug.Log($"MATCH END Winner = Player{MatchWinnerId}");
        // ROUND_ENDが届かなかった場合の保険
        ProjectileVisual.ClearAll();
        FlagView.ClearAll();
        FlagsActive = false;
        LoadSceneIfNeeded("result");
    }

    void HandlePlayerState(string[] p)
    {
        if (!roundPlaying || p.Length != 17
            || !int.TryParse(p[1], out int token) || token != RoundToken
            || !long.TryParse(p[2], out long revision)
            || !int.TryParse(p[3], out int id) || id < 1 || id > MatchPlayerCount
            || !TryParseFloat(p[4], out float x) || !TryParseFloat(p[5], out float y)
            || !TryParseFloat(p[6], out float z) || !TryParseFloat(p[7], out float yaw)
            || !int.TryParse(p[8], out int hp) || !int.TryParse(p[9], out int ammo)
            || !int.TryParse(p[10], out int alive) || !int.TryParse(p[11], out int reloading)
            || !int.TryParse(p[12], out int slot) || slot < 1 || slot > 3
            || !int.TryParse(p[14], out int capacity) || !int.TryParse(p[15], out int reserve)) return;
        if (PlayerStates.TryGetValue(id, out var previous) && previous.Revision >= revision) return;
        PlayerStates[id] = new NetworkPlayerState {
            Revision = revision, Position = new Vector3(x, y, z), Yaw = yaw,
            Hp = hp, Ammo = ammo, Alive = alive != 0, Reloading = reloading != 0,
            Slot = slot, Weapon = p[13], Capacity = capacity, Reserve = reserve
        };
    }

}
