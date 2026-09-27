using System.Collections.Generic;
using System.Globalization;

public class WeaponDefinition
{
    public string Code;
    public int Capacity;
    public int Magazines;
    public int Damage;
    public float Speed;
    public float Interval;
    public float ReloadSeconds;
    public float Range;
    public bool Automatic;
    public float MovementSlowPercent;
    public float MovementMultiplier => 1f - System.Math.Min(100f, System.Math.Max(0f, MovementSlowPercent)) / 100f;
    public bool Melee => Code == "KNIFE";
}

public static class WeaponDefinitions
{
    private static readonly Dictionary<string, WeaponDefinition> definitions = new Dictionary<string, WeaponDefinition> {
        { "M4", new WeaponDefinition { Code = "M4", Capacity = 25, Magazines = 3, Damage = 20, Speed = 45, Interval = .15f, ReloadSeconds = 1.8f, Range = 100, Automatic = true } },
        { "SMG", new WeaponDefinition { Code = "SMG", Capacity = 40, Magazines = 2, Damage = 12, Speed = 30, Interval = .08f, ReloadSeconds = 1.5f, Range = 80, Automatic = true } },
        { "SNIPER", new WeaponDefinition { Code = "SNIPER", Capacity = 5, Magazines = 4, Damage = 80, Speed = 160, Interval = 1.2f, ReloadSeconds = 2.8f, Range = 100 } },
        { "PISTOL", new WeaponDefinition { Code = "PISTOL", Capacity = 8, Magazines = 2, Damage = 25, Speed = 25, Interval = .35f, ReloadSeconds = 1.3f, Range = 60 } },
        { "KNIFE", new WeaponDefinition { Code = "KNIFE", Damage = 40, Interval = .6f, ReloadSeconds = 1, Range = 2 } }
    };

    public const int ConfigCount = 5;
    public static bool IsPrimary(string code) => code == "M4" || code == "SMG" || code == "SNIPER";
    public static string NormalizePrimary(string code) => IsPrimary(code) ? code : "M4";

    public static string DisplayName(string code) => code == "M4" ? "AR" : code;

    public static WeaponDefinition Get(string code) => definitions.TryGetValue(code, out var spec) ? spec : definitions["M4"];

    public static bool Receive(string[] p)
    {
        if (p == null || (p.Length != 10 && p.Length != 11) || !definitions.ContainsKey(p[1])
            || !int.TryParse(p[2], out int capacity) || !int.TryParse(p[3], out int magazines)
            || !int.TryParse(p[4], out int damage) || !Number(p[5], out float speed)
            || !Number(p[6], out float interval) || !Number(p[7], out float reload)
            || !Number(p[8], out float range) || capacity < 0 || interval <= 0 || range <= 0) return false;
        float slow = 0;
        if (p.Length == 11 && (!Number(p[10], out slow) || slow < 0 || slow > 100)) return false;
        definitions[p[1]] = new WeaponDefinition {
            Code = p[1], Capacity = capacity, Magazines = magazines, Damage = damage,
            Speed = speed, Interval = interval, ReloadSeconds = reload, Range = range, Automatic = p[9] == "1", MovementSlowPercent = slow
        };
        return true;
    }

    static bool Number(string s, out float value) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && !float.IsNaN(value) && !float.IsInfinity(value);
}
