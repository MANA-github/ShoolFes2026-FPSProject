using System.Collections.Generic;
using UnityEngine;

public sealed class KillLogEntry
{
    public long Id;
    public int Token, Round, Killer, Victim;
    public string Cause;
    public float ReceivedAt;
    public string Description => Killer == 0 ? $"User{Victim} (FALL)" : $"User{Killer} -> User{Victim}";
}
public partial class UdpNetworkClient
{
    public readonly List<KillLogEntry> KillLog = new List<KillLogEntry>();
    long killLogRevision = -1; int killLogMatchToken = -1;
    float nextKillLogRequest;
    void ReceiveKillHistory(string[] p)
    {
        if (p.Length != 5 || !int.TryParse(p[1], out int token) || token != RoundToken
            || !int.TryParse(p[2], out int matchToken) || matchToken < 1 || matchToken > token
            || !long.TryParse(p[3], out long revision) || revision < 0 || (matchToken == killLogMatchToken && revision <= killLogRevision)) return;
        var entries = new List<KillLogEntry>();
        long previous = 0;
        foreach (string row in p[4].Split(';'))
        {
            if (row.Length == 0) continue;
            string[] v = row.Split(':');
            if (v.Length != 6 || !long.TryParse(v[0], out long id) || id <= previous || id > revision
                || !int.TryParse(v[1], out int roundToken) || roundToken > token || roundToken < matchToken
                || !int.TryParse(v[2], out int round) || round < 1
                || !int.TryParse(v[3], out int killer) || killer < 0 || killer > MatchPlayerCount
                || !int.TryParse(v[4], out int victim) || victim < 1 || victim > MatchPlayerCount
                || (v[5] != "SHOT" && v[5] != "KNIFE" && v[5] != "FALL")) return;
            var old = matchToken == killLogMatchToken ? KillLog.Find(e => e.Id == id) : null;
            entries.Add(new KillLogEntry { Id = id, Token = roundToken, Round = round, Killer = killer,
                Victim = victim, Cause = v[5], ReceivedAt = old != null ? old.ReceivedAt : Time.unscaledTime });
            previous = id;
        }
        if (previous != revision) return;
        KillLog.Clear(); KillLog.AddRange(entries); killLogRevision = revision; killLogMatchToken = matchToken;
    }
    void UpdateKillHistory()
    {
        if (inLobby || IsOfflineTest || RoundToken <= 0 || Time.unscaledTime < nextKillLogRequest) return;
        SendMessageToServer($"KILL_LOG_REQUEST,{RoundToken}");
        nextKillLogRequest = Time.unscaledTime + 1;
    }
    void ResetKillHistory() { KillLog.Clear(); killLogRevision = -1; killLogMatchToken = -1; nextKillLogRequest = 0; }
}
