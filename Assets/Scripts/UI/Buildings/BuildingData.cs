using UnityEngine;

[CreateAssetMenu(menuName = "RoB/Building Data", fileName = "BuildingData")]
public class BuildingData : ScriptableObject
{
    public string id;                 // z.B. "smithy_t1"
    public string displayName;        // "Schmiede"
    public Sprite portrait;           // Hochkant-Bild
    public int goldCost = 100;
    [TextArea] public string description;

    // einfache Voraussetzung (optional, für später)
    public BuildingData requiredBuilding;
}
