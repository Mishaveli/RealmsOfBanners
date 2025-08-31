using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro; // Für Textfelder (Inspector zuweisen)

public class CityManagerUI : MonoBehaviour
{
    [Header("UI Layout (Städte-Liste)")]
    public RectTransform listContainer;      // Inhalt der ScrollView
    public CityListItem listItemPrefab;      // Prefab für einen Eintrag

    [Header("Kamera-Fokus")]
    public CameraFocus cameraFocus;          // optional: Kamera-Helfer

    // ---------- Detail-Panel für ausgewählte Stadt ----------
    [Header("City Detail Panel")]
    public GameObject panelRoot;             // WURZEL des CityHUD-Panels (nicht das BG-Image!)
    public TMP_Text txtTitle;
    public TMP_Text txtOwner;
    public TMP_Text txtIncome;
    public TMP_Text txtGarrison;
    public TMP_Text txtGold;

    [Header("Rekrutierung (UnitDefs)")]
    public UnitDef spear;    // Speerkämpfer
    public UnitDef sword;    // Schwertkämpfer
    public UnitDef archer;   // Bogenschütze
    public UnitDef cav;      // Reiter

    // ---------- NEU: HUD-Umschalter ----------
    [Header("HUD-Umschalter")]
    [Tooltip("Wurzelobjekt des Standard-HUDs (BaseHUD). Wird ausgeblendet, wenn CityHUD angezeigt wird.")]
    public GameObject baseHUDRoot;           // Canvas/BaseHUD hier zuweisen

    private City _current;

    // -------------------------------- LIFECYCLE --------------------------------

    void OnEnable()
    {
        CityRegistry.ListChanged += Rebuild;
        CityRegistry.SelectedChanged += OnSelectedChanged;
        Rebuild();

        if (panelRoot) panelRoot.SetActive(false); // CityHUD beim Start aus
        // BaseHUD bleibt an (falls zugewiesen)
        if (baseHUDRoot) baseHUDRoot.SetActive(true);
    }

    void OnDisable()
    {
        CityRegistry.ListChanged -= Rebuild;
        CityRegistry.SelectedChanged -= OnSelectedChanged;
    }

#if UNITY_EDITOR
    // Kleine Editor-Hilfe, um versehentliche Zuweisungen zu erkennen
    void OnValidate()
    {
        if (panelRoot != null && panelRoot.name == "BG")
        {
            Debug.LogWarning("CityManagerUI: 'panelRoot' zeigt auf 'BG' (Hintergrund-Image). " +
                             "Bitte die WURZEL des CityHUD (z. B. 'CityHUD') zuweisen.");
        }
    }
#endif

    // -------------------------------- LISTE --------------------------------

    void Rebuild()
    {
        if (!listContainer || !listItemPrefab) return;

        // alte Items löschen
        for (int i = listContainer.childCount - 1; i >= 0; i--)
            Destroy(listContainer.GetChild(i).gameObject);

        // neue Items
        foreach (var c in CityRegistry.Cities)
        {
            var item = Instantiate(listItemPrefab, listContainer);
            item.Bind(c);
        }
    }

    void OnSelectedChanged(City c)
    {
        if (cameraFocus && c) cameraFocus.Focus(c.transform);

        // Bei Auswahl automatisch Detail-Panel zeigen
        if (c) Show(c);
    }

    // ------------------------------ DETAIL-PANEL ------------------------------

    /// <summary>
    /// Zeigt das Stadt-Panel und füllt es mit den Daten der übergebenen City.
    /// Blendet gleichzeitig das BaseHUD aus (falls zugewiesen).
    /// </summary>
    public void Show(City city)
    {
        _current = city;

        if (baseHUDRoot) baseHUDRoot.SetActive(false); // NEU: BaseHUD aus
        if (panelRoot)   panelRoot.SetActive(true);    // CityHUD an

        Refresh();
    }

    /// <summary>
    /// Blendet das Stadt-Panel aus und das BaseHUD wieder ein.
    /// </summary>
    public void Hide()
    {
        _current = null;

        if (panelRoot)   panelRoot.SetActive(false);   // CityHUD aus
        if (baseHUDRoot) baseHUDRoot.SetActive(true);  // NEU: BaseHUD an
    }

    /// <summary>
    /// Aktualisiert die Inhalte des Stadt-Panels (Texte, Garnison, Gold).
    /// </summary>
    public void Refresh()
    {
        if (!_current || !panelRoot || !panelRoot.activeInHierarchy) return;

        if (txtTitle)  txtTitle.text  = _current.cityName;
        if (txtOwner)  txtOwner.text  = $"Besitzer: Player #{_current.ownerPlayerId}";
        if (txtIncome) txtIncome.text = $"Einkommen: +{_current.baseIncome}/Runde";

        if (txtGarrison)
        {
            if (_current.garrison == null || _current.garrison.Count == 0)
            {
                txtGarrison.text = "Garnison: (leer)";
            }
            else
            {
                var sb = new StringBuilder();
                sb.AppendLine("Garnison:");
                foreach (var s in _current.garrison)
                {
                    if (s?.def == null) continue;
                    sb.AppendLine($"• {s.def.unitName} x{s.count}");
                }
                txtGarrison.text = sb.ToString();
            }
        }

        // Goldanzeige: hier beispielhaft für Spieler 1
        if (txtGold)
        {
            int gold = GameManager.I != null ? GameManager.I.GetGold(1) : 0;
            txtGold.text = $"Gold: {gold}";
        }
    }

    // ------------------------------ BUTTON-HOOKS ------------------------------

    // Diese Methoden im Inspector an Buttons hängen (OnClick)

    public void BtnRecruitSpear()  => Recruit(spear);
    public void BtnRecruitSword()  => Recruit(sword);
    public void BtnRecruitArcher() => Recruit(archer);
    public void BtnRecruitCav()    => Recruit(cav);

    public void BtnEndTurn()
    {
        if (GameManager.I != null)
        {
            GameManager.I.EndTurn();
            // Nach Rundenende Anzeige aktualisieren (Einkommen verrechnet)
            Refresh();
        }
        else
        {
            Debug.LogWarning("[CityManagerUI] Kein GameManager in Szene gefunden.");
        }
    }

    public void BtnBackToBaseHUD()
    {
        // Optionaler "Zurück"-Button im CityHUD
        Hide();
    }

    // -------------------------------- HELPERS --------------------------------

    private void Recruit(UnitDef def)
    {
        if (!_current)
        {
            Debug.LogWarning("[CityManagerUI] Keine Stadt ausgewählt.");
            return;
        }
        if (!def)
        {
            Debug.LogWarning("[CityManagerUI] UnitDef nicht zugewiesen.");
            return;
        }
        if (RecruitService.Recruit(_current, def, 1))
        {
            Refresh();
        }
        else
        {
            Debug.Log("[CityManagerUI] Rekrutierung fehlgeschlagen (vermutlich zu wenig Gold).");
        }
    }
}
