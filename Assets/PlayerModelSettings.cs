using UnityEngine;

[CreateAssetMenu(menuName = "FPS/Player model settings")]
public class PlayerModelSettings : ScriptableObject
{
    public GameObject model;
    [Min(.1f)] public float height = 2f;
    [Tooltip("Rotation around the character's up axis; movement faces local +Z.")]
    public float yawOffset;
}
