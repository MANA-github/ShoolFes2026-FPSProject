using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Visuals only. The server decides activation and capture from synchronized positions.
public class FlagView : MonoBehaviour
{
    private Material flagMaterial;
    private TMP_Text label;
    private long lastRevision = -1;
    private static readonly Dictionary<int, FlagView> flags = new Dictionary<int, FlagView>();

    public static void ClearAll()
    {
        foreach (var flag in flags.Values) if (flag != null) Destroy(flag.gameObject);
        flags.Clear();
    }

    public static void Receive(int team, Vector3 position, long revision, float blueHold, float redHold, bool contested)
    {
        if (!flags.TryGetValue(team, out var flag) || flag == null)
        {
            flag = new GameObject("Central Flag").AddComponent<FlagView>();
            flags[team] = flag;
            flag.CreateVisuals();
        }
        if (revision <= flag.lastRevision) return;
        flag.lastRevision = revision;
        flag.transform.position = position;
        flag.label.text = (contested ? "CENTRAL FLAG - BOTH TEAMS CAPTURING" : "CENTRAL FLAG - HOLD 3s")
            + $"\nBLUE {Mathf.Clamp(blueHold, 0, 3):F1} / 3s   RED {Mathf.Clamp(redHold, 0, 3):F1} / 3s";
    }

    void CreateVisuals()
    {
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.transform.SetParent(transform, false);
        pole.transform.localScale = new Vector3(.08f, 1.5f, .08f);
        pole.transform.localPosition = new Vector3(0, .5f, 0);
        Destroy(pole.GetComponent<Collider>());
        flagMaterial = pole.GetComponent<Renderer>().material;
        flagMaterial.color = new Color(1f, .8f, .15f);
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
        label.rectTransform.sizeDelta = new Vector2(10, 2);
        label.text = "CENTRAL FLAG\nHOLD 3s TO WIN";
        var ringObject = new GameObject("Capture radius");
        ringObject.transform.SetParent(transform, false);
        var ring = ringObject.AddComponent<LineRenderer>();
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = 64;
        ring.widthMultiplier = .04f;
        ring.sharedMaterial = flagMaterial;
        for (int i = 0; i < 64; i++)
        {
            float angle = i * Mathf.PI * 2 / 64;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * 1.25f, -.98f, Mathf.Sin(angle) * 1.25f));
        }
    }

    void LateUpdate()
    {
        var camera = Camera.main;
        if (camera != null) label.transform.rotation = camera.transform.rotation;
    }

    void OnDestroy() { if (flagMaterial != null) Destroy(flagMaterial); }
}
