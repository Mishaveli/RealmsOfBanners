using UnityEngine;

[CreateAssetMenu(menuName = "RoB/Faction")]
public class FactionData : ScriptableObject
{
    [Header("Fraktion")]
    public string factionName;  // Name der Fraktion (z. B. England)
    public Sprite crest;        // Wappen-Sprite
}
