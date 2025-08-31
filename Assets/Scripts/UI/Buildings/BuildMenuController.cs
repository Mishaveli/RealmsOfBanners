using UnityEngine;

public class BuildMenuController : MonoBehaviour
{
    [Header("Data")]
    public BuildingCatalog catalog;

    [Header("Spawn Targets")]
    public Transform buildablesContent;  // Row_Buildables/Viewport/Content
    public Transform ownedContent;       // Row_Owned/Viewport/Content

    [Header("Prefabs")]
    public BuildingCardUI cardPrefab;

    City currentCity;
    CityBuildings cityBuildings;

    public void ShowForCity(City c)
    {
        currentCity = c;
        cityBuildings = c ? c.GetComponent<CityBuildings>() : null;
        if (!cityBuildings) cityBuildings = c.gameObject.AddComponent<CityBuildings>(); // falls vergessen

        gameObject.SetActive(true);
        RebuildLists();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
        Clear(buildablesContent);
        Clear(ownedContent);
        currentCity = null;
        cityBuildings = null;
    }

    void RebuildLists()
    {
        Clear(buildablesContent);
        Clear(ownedContent);

        if (!catalog || catalog.buildings == null) return;

        foreach (var b in catalog.buildings)
        {
            if (!b) continue;

            if (cityBuildings.IsOwned(b))
            {
                var card = Instantiate(cardPrefab, ownedContent);
                card.Bind(b, false, null); // kein Build-Button nötig / disabled
            }
            else
            {
                bool canBuild = cityBuildings.CanBuild(b);
                var card = Instantiate(cardPrefab, buildablesContent);
                card.Bind(b, canBuild, OnClickBuild);
            }
        }
    }

    void OnClickBuild(BuildingData b)
    {
        if (cityBuildings.Build(b))
        {
            Debug.Log($"[Build] {b.displayName} in {currentCity.cityName} gebaut.");
            // später: Gold abziehen, Sounds, Animation, Close?
            RebuildLists(); // sofort aktualisieren
        }
        else
        {
            Debug.LogWarning($"[Build] Kann {b.displayName} nicht bauen.");
        }
    }

    void Clear(Transform t)
    {
        if (!t) return;
        for (int i = t.childCount - 1; i >= 0; i--)
            Destroy(t.GetChild(i).gameObject);
    }
}
