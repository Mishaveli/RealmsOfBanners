using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class CityBuildings : MonoBehaviour
{
    [Header("Startzustand")]
    public List<BuildingData> owned = new();   // bereits vorhanden

    public bool IsOwned(BuildingData b) => owned.Contains(b);

    public bool CanBuild(BuildingData b)
    {
        if (!b) return false;
        if (IsOwned(b)) return false;
        if (b.requiredBuilding && !IsOwned(b.requiredBuilding)) return false;
        // hier später: Gold prüfen, Bau-Slot, etc.
        return true;
    }

    public bool Build(BuildingData b)
    {
        if (!CanBuild(b)) return false;
        owned.Add(b);
        // hier später: Gold abziehen, Bauzeit starten …
        return true;
    }
}
