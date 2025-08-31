using UnityEngine;

// Alias, damit eindeutig die MonoBehaviour-Komponente gemeint ist:
using CityComponent = global::City;

public static class RecruitService
{
    /// <summary>
    /// Rekrutiert Einheiten direkt in die Garnison der angegebenen Stadt.
    /// Gold wird über den GameManager abgezogen.
    /// </summary>
    public static bool Recruit(CityComponent city, UnitDef def, int count = 1)
    {
        if (city == null || def == null || count <= 0) return false;

        int totalCost = def.cost * count;

        // Gold abziehen
        if (GameManager.I == null)
        {
            Debug.LogWarning("[RecruitService] Kein GameManager vorhanden.");
            return false;
        }

        if (!GameManager.I.TrySpendGold(city.ownerPlayerId, totalCost))
        {
            Debug.Log($"[RecruitService] Spieler {city.ownerPlayerId} hat nicht genug Gold ({totalCost}).");
            return false;
        }

        // Einheit(en) zur Garnison hinzufügen (City.AddToGarrison muss vorhanden sein)
        city.AddToGarrison(def, count);

        Debug.Log($"[RecruitService] {count} {def.unitName} in {city.cityName} rekrutiert (Kosten {totalCost}).");
        return true;
    }
}
