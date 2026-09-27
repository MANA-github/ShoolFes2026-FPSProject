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
    public void SendPosition(Transform player, Camera view)
    {
        if (!roundPlaying || PlayerId < 1 || player == null || view == null) return;
        Vector3 p = player.position;
        float eye = view.transform.position.y - p.y;
        SendMessageToServer(FormattableString.Invariant($"POS,{RoundToken},{++positionSequence},{p.x:R},{p.y:R},{p.z:R},{player.eulerAngles.y:R},{eye:R}"));
    }

    public void SendShot(Vector3 direction, float worldDistance)
    {
        if (!BattleStarted || LocalHp <= 0) return;
        string command = LocalSlot == 3 ? "MELEE" : "SHOOT";
        SendMessageToServer(FormattableString.Invariant($"{command},{RoundToken},{++actionSequence},{direction.x:R},{direction.y:R},{direction.z:R},{worldDistance:R},{LocalSlot}"));
    }

    public void SendWeaponSwitch(int slot)
    {
        if (BattleStarted && slot >= 1 && slot <= 3)
            SendMessageToServer($"SWITCH,{RoundToken},{++actionSequence},{slot}");
    }

    public void SendReload()
    {
        if (BattleStarted && LocalHp > 0) SendMessageToServer($"RELOAD,{RoundToken},{++actionSequence},{LocalSlot}");
    }

    // Result → Server
    public void SendRoundReady()
    {
        if (MatchFinished || roundPlaying) return;
        Debug.Log("ROUND_READY送信");
        SendMessageToServer($"ROUND_READY,{RoundToken}");
    }

    // Debug
    public void DebugWin()
    {
        if (BattleStarted && BattleIntro.ControlsEnabled) SendMessageToServer("DEBUG_WIN");
    }

}
