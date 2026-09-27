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
    public void SelectPrimary(string code)
    {
        if (isMatching || roundPlaying || !WeaponDefinitions.IsPrimary(code)) return;
        SelectedPrimary = code;
        PlayerPrefs.SetString("PrimaryWeapon", code);
        PlayerPrefs.Save();
    }

    public void SelectPlayerCount(int count)
    {
        if (isMatching || roundPlaying || (count != 2 && count != 4)) return;
        SelectedPlayerCount = count;
        PlayerPrefs.SetInt("MatchPlayerCount", count);
        PlayerPrefs.Save();
    }

    public void SelectPreferredTeam(int team)
    {
        if (isMatching || roundPlaying || IsSpectating || team < 0 || team > 2) return;
        PreferredTeam = team;
        PlayerPrefs.SetInt("PreferredTeam", team);
        PlayerPrefs.Save();
    }

    public void StartOfflineTest()
    {
        if (isMatching || roundPlaying) return;
        PrepareForLobby();
        ResetMatchData();
        IsOfflineTest = true;
        LoadSceneIfNeeded("testStage");
    }

    public void PrepareForLobby()
    {
        StopSpectatingConnection();
        ProjectileVisual.ClearAll();
        FlagView.ClearAll();
        FlagsActive = false;
        IsOfflineTest = false;
        inLobby = true;
        isMatching = false;
        roundPlaying = false;
        BattleStarted = false;
        StopAllCoroutines();
        while (receivedMessages.TryDequeue(out _)) { }
    }

    void BindLobbyUI(Button button, TMP_Text text, GameObject overlay)
    {
        if (button == null) return;
        if (matchingButton != null) matchingButton.onClick.RemoveListener(StartMatching);
        matchingButton = button;
        statusText = text;
        matchingOverlay = overlay;
        matchingButton.onClick.AddListener(StartMatching);
        matchingButton.interactable = true;
        if (matchingOverlay != null) matchingOverlay.SetActive(false);
        if (statusText != null) statusText.text = "Ready to match";
    }

    // Matching開始
    public void StartMatching() => BeginMatching(false);
    public void StartSpectating() => BeginMatching(true);

    void BeginMatching(bool spectating)
    {
        if (isMatching || roundPlaying || IsSpectating)
        {
            return;
        }
        while (receivedMessages.TryDequeue(out _)) { }
        IsOfflineTest = false;
        // Resolve once per match, not on every position/shot send.
        try
        {
            var address = IPAddress.TryParse(serverIp, out var ip) ? ip : Dns.GetHostAddresses(serverIp)[0];
            serverEndpoint = new IPEndPoint(address, serverPort);
        }
        catch (Exception e) { Debug.LogError($"サーバーアドレスが不正です: {e.Message}"); return; }
        PingMilliseconds = -1;
        pendingPing = 0;
        nextPing = 0;
        if (client == null) { client = new UdpClient(); _ = ReceiveLoop(client); }
        if (spectating && client != null) { client.Close(); client = new UdpClient(); _ = ReceiveLoop(client); }
        IsSpectating = spectating;
        spectatorRevision = 0;
        SpectatorStatus = "Waiting for a matching game...";
        nextSpectatorRequest = 0;
        receivedWeaponConfigs.Clear();
        ResetMatchData();
        inLobby = false;
        isMatching = true;
        if (matchingOverlay != null)
        {
            matchingOverlay.SetActive(!spectating);
        }
        if (matchingButton != null)
        {
            matchingButton.interactable = false;
        }
        if (statusText != null)
        {
            statusText.text = spectating ? "Waiting for a matching game..." : "Waiting for player...";
        }
        Debug.Log("マッチング開始");
        if (!spectating) StartCoroutine(ConnectRetryLoop());
    }

    IEnumerator ConnectRetryLoop()
    {
        while (isMatching)
        {
            SendMessageToServer($"CONNECT,{SelectedPrimary},{SelectedPlayerCount},{PreferredTeam}");
            yield return new WaitForSeconds(1.0f);
        }
    }

}
