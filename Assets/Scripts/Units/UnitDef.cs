using UnityEngine;

[CreateAssetMenu(menuName="RoB/UnitDef", fileName="UnitDef")]
public class UnitDef : ScriptableObject
{
    public string unitName = "Infantry";
    public int cost = 50;
    public int upkeep = 2;
    public int attack = 6;
    public int defense = 6;

    [Tooltip("optionale Tags für Konterlogik (z.B. 'Spear','Cav','Archer')")]
    public string[] tags;
}
