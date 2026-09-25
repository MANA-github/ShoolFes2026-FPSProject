using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Visuals only. The server decides activation and capture from synchronized positions.
public class FlagView : MonoBehaviour
{
    private Material flagMaterial;
    private TMP_Text label;
    private int owner;
    private static readonly Dictionary<int, FlagView> flags = new Dictionary<int, FlagView>();

    public static void ClearAll()
    {
        foreach (var flag in flags.Values) if (flag != null) Destroy(flag.gameObject);
        flags.Clear();
    }

    public static void Receive(int team, Vector3 position)
    {
        if (!flags.TryGetValue(team, out var flag) || flag == null)
        {
            flag = new GameObject("Team " + team + " flag").AddComponent<FlagView>();
            flag.owner = team;
            flags[team] = flag;
            flag.CreateVisuals();
        }
        flag.transform.position = position;
    }

    void CreateVisuals()
    {
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.transform.SetParent(transform, false);
        pole.transform.localScale = new Vector3(.08f, 1.5f, .08f);
        pole.transform.localPosition = new Vector3(0, .5f, 0);
        Destroy(pole.GetComponent<Collider>());
        flagMaterial = pole.GetComponent<Renderer>().material;
        flagMaterial.color = owner == 1 ? new Color(.2f, .65f, 1f) : new Color(1f, .35f, .2f);
        var cloth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cloth.transform.SetParent(transform, false);
        cloth.transform.localPosition = new Vector3(.6f, 1.5f, 0);
        cloth.transform.localScale = new Vector3(1.2f, .7f, .06f);
        cloth.GetComponent<Renderer>().sharedMaterial = flagMaterial;
        Destroy(cloth.GetComponent<Collider>());
        var text = new GameObject("Flag label", typeof(TextMeshPro));
        text.transform.SetParent(transform, false);
        text.transform.localPosition = new Vector3(0, 2.5f, 0);
        label = text.GetComponent<TextMeshPro>();
        label.fontSize = 3;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(6, 2);
        bool own = UdpNetworkClient.Instance != null && UdpNetworkClient.Instance.PlayerId == owner;
        label.text = own ? "YOUR FLAG\nDEFEND" : "ENEMY FLAG\nTOUCH TO WIN";
    }

    void LateUpdate()
    {
        var camera = Camera.main;
        if (camera != null) label.transform.rotation = camera.transform.rotation;
    }

    void OnDestroy() { if (flagMaterial != null) Destroy(flagMaterial); }
}
