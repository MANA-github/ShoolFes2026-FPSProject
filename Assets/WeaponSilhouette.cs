using UnityEngine;
using UnityEngine.UI;

// Lightweight vector silhouettes, drawn as UI geometry without texture assets.
public sealed class WeaponSilhouette : MaskableGraphic
{
    string weapon = "M4";
    public void SetWeapon(string code)
    {
        if (weapon == code) return;
        weapon = code;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (weapon == "KNIFE")
        {
            Polygon(mesh, 37, 26, 85, 26, 100, 42, 37, 36);
            Box(mesh, 31, 19, 6, 24);
            Polygon(mesh, 3, 25, 30, 25, 30, 36, 6, 36);
        }
        else if (weapon == "PISTOL")
        {
            Box(mesh, 22, 31, 59, 13);
            Box(mesh, 29, 27, 45, 5);
            Polygon(mesh, 30, 4, 46, 4, 53, 30, 36, 30);
            Box(mesh, 28, 44, 5, 3);
            Box(mesh, 73, 44, 4, 3);
            Box(mesh, 47, 16, 14, 3);
            Box(mesh, 58, 18, 3, 11);
            Box(mesh, 50, 22, 3, 7);
        }
        else if (weapon == "SNIPER")
        {
            // Long barrel, shoulder stock, telescopic sight and folding bipod.
            Polygon(mesh, 0, 18, 18, 24, 29, 26, 29, 32, 2, 34);
            Box(mesh, 27, 25, 38, 9);
            Box(mesh, 64, 28, 33, 4);
            Box(mesh, 96, 26, 4, 8);
            Polygon(mesh, 30, 10, 37, 10, 43, 26, 34, 26);
            Box(mesh, 45, 16, 11, 10);
            Box(mesh, 35, 34, 4, 5); Box(mesh, 51, 34, 4, 5);
            Box(mesh, 32, 39, 25, 6);
            Box(mesh, 27, 37, 7, 10); Box(mesh, 56, 36, 10, 12);
            Box(mesh, 43, 45, 5, 4);
            Polygon(mesh, 76, 13, 79, 13, 74, 28, 71, 28);
            Polygon(mesh, 68, 13, 71, 13, 74, 28, 71, 28);
        }
        else if (weapon == "SMG")
        {
            Polygon(mesh, 2, 24, 17, 29, 24, 29, 24, 36, 2, 39);
            Box(mesh, 21, 27, 48, 14);
            Box(mesh, 67, 30, 26, 5);
            Box(mesh, 89, 28, 8, 9);
            Polygon(mesh, 45, 5, 55, 5, 59, 27, 48, 27);
            Polygon(mesh, 26, 7, 36, 7, 42, 28, 30, 28);
            Box(mesh, 30, 41, 7, 4);
            Box(mesh, 61, 41, 4, 5);
        }
        else
        {
            Polygon(mesh, 0, 20, 15, 27, 26, 27, 26, 34, 0, 39);
            Box(mesh, 24, 27, 35, 13);
            Box(mesh, 58, 30, 22, 9);
            Box(mesh, 79, 32, 17, 4);
            Box(mesh, 95, 30, 5, 8);
            Polygon(mesh, 48, 4, 58, 7, 56, 27, 44, 27);
            Polygon(mesh, 29, 9, 37, 7, 43, 27, 33, 27);
            Box(mesh, 34, 40, 13, 4);
            Box(mesh, 75, 39, 3, 8);
            Box(mesh, 39, 18, 8, 2);
            Box(mesh, 46, 19, 2, 8);
        }
    }

    void Box(VertexHelper mesh, float x, float y, float w, float h)
        => Polygon(mesh, x, y, x + w, y, x + w, y + h, x, y + h);

    void Polygon(VertexHelper mesh, params float[] coordinates)
    {
        Rect rect = rectTransform.rect;
        int start = mesh.currentVertCount;
        for (int i = 0; i < coordinates.Length; i += 2)
        {
            var vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = new Vector3(rect.xMin + coordinates[i] * rect.width / 100,
                rect.yMin + coordinates[i + 1] * rect.height / 50);
            mesh.AddVert(vertex);
        }
        for (int i = 1; i < coordinates.Length / 2 - 1; i++) mesh.AddTriangle(start, start + i, start + i + 1);
    }
}
