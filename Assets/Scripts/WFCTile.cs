using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "WFC/Tile")]
public class WFCTile : ScriptableObject
{
    public TileBase tile;

    [Min(0.01f)]
    public float weight = 1f;

    // 0 = Water, 1 = Sand
    [Range(0, 1)] public int topLeft;
    [Range(0, 1)] public int topRight;
    [Range(0, 1)] public int bottomRight;
    [Range(0, 1)] public int bottomLeft;

    public bool IsCompatible(WFCTile other, int direction)
    {
        switch (direction)
        {
            case 0: // Top
                return topLeft == other.bottomLeft &&
                       topRight == other.bottomRight;

            case 1: // Right
                return topRight == other.topLeft &&
                       bottomRight == other.bottomLeft;

            case 2: // Bottom
                return bottomLeft == other.topLeft &&
                       bottomRight == other.topRight;

            case 3: // Left
                return topLeft == other.topRight &&
                       bottomLeft == other.bottomRight;

            default:
                return false;
        }
    }
}