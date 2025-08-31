// UIStateController.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum UIState { MainHUD, CityHUD }

public class UIStateController : MonoBehaviour
{
    [Header("Roots")]
    [SerializeField] GameObject mainHUDRoot;   // MainUI/BaseHUD
    [SerializeField] GameObject cityHUDRoot;   // MainUI/CityHUD

    [Header("CityHUD Refs")]
    [SerializeField] TextMeshProUGUI cityNameText; 
    [SerializeField] Image factionCrestImage;

    [Header("Build Menu")]
    [SerializeField] GameObject buildMenuRoot;           // CityHUDRoot/BuildMenuRoot
    [SerializeField] BuildMenuController buildMenu;      // Komponente auf BuildMenuRoot

    [Header("Behavior")]
    [Tooltip("ESC schaltet aus CityHUD zurück ins MainHUD.")]
    [SerializeField] bool enableEscapeToMain = true;

    private UIState state = UIState.MainHUD;

    // Merkt sich die aktuell ausgewählte City für das Build-Menü
    private City _currentCity;

    void OnEnable()
    {
        Debug.Log("[UI] UIStateController aktiviert, abonniere City.OnCitySelected");
        City.OnCitySelected += OnCitySelected;

        // Auf Map-Klicks (leere Karte) reagieren -> zurück ins MainHUD
        MapInputRouter.OnMapClicked += OnMapClicked;
    }

    void OnDisable()
    {
        Debug.Log("[UI] UIStateController deaktiviert, entferne Abo");
        City.OnCitySelected -= OnCitySelected;
        MapInputRouter.OnMapClicked -= OnMapClicked;
    }

    void Start() => ShowMainHUD();

    void Update()
    {
        // Optional: ESC / Rechtsklick kehren aus CityHUD zurück
        if (enableEscapeToMain && state == UIState.CityHUD)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var ms = UnityEngine.InputSystem.Mouse.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) ShowMainHUD();
            if (ms != null && ms.rightButton.wasPressedThisFrame) ShowMainHUD();
#else
            if (Input.GetKeyDown(KeyCode.Escape)) ShowMainHUD();
            if (Input.GetMouseButtonDown(1)) ShowMainHUD();
#endif
        }
    }

    public void ShowMainHUD()
    {
        if (state == UIState.MainHUD) return;
        state = UIState.MainHUD;
        Debug.Log("[UI] -> ShowMainHUD()");

        // (Optional) Auswahl zentral zurücksetzen, falls vorhanden
        try { CityRegistry.SetSelected(null); } catch { /* optional */ }

        // Build-Menü sicher schließen
        if (buildMenu != null) buildMenu.Hide();
        if (buildMenuRoot) buildMenuRoot.SetActive(false);

        SetRoot(mainHUDRoot, true);
        SetRoot(cityHUDRoot, false);
    }

    public void ShowCityHUD(City c)
    {
        state = UIState.CityHUD;
        _currentCity = c; // <- WICHTIG: aktuelle Stadt merken
        Debug.Log($"[UI] -> ShowCityHUD({c.cityName})");

        if (cityNameText) cityNameText.text = c.cityName;
        if (factionCrestImage)
        {
            var s = c.owner ? c.owner.crest : null;
            factionCrestImage.sprite = s;
            factionCrestImage.enabled = s != null;
        }

        // Beim Öffnen der City: Build-Menü vorerst schließen
        if (buildMenu != null) buildMenu.Hide();
        if (buildMenuRoot) buildMenuRoot.SetActive(false);

        SetRoot(mainHUDRoot, false);
        SetRoot(cityHUDRoot, true);
    }

    void OnCitySelected(City c) => ShowCityHUD(c);

    // Wird von MapInputRouter ausgelöst, wenn auf „leere“ Weltkarte geklickt wurde
    void OnMapClicked(Vector2 worldPos)
    {
        if (state == UIState.CityHUD)
            ShowMainHUD();
    }

    static void SetRoot(GameObject go, bool on)
    {
        if (!go) return;

        var cg = go.GetComponent<CanvasGroup>();
        if (cg)
        {
            cg.alpha = on ? 1f : 0f;
            cg.interactable = on;
            cg.blocksRaycasts = on;
        }
        go.SetActive(on);
    }

    // Button „Zurück“ im CityHUD ruft das hier:
    public void OnBackToMain() => ShowMainHUD();

    // Fallback, damit City.cs im Notfall direkt umschalten kann
    public void ForceShowCityHUD(City c)
    {
        Debug.Log($"[UI] ForceShowCityHUD({c.cityName}) (Fallback-Aufruf aus City.cs)");
        ShowCityHUD(c);
    }

    // ---------- UI BUTTON HOOKS (NEU) ----------

    // CityHUD → Button „Bauen“ ruft das hier auf
    public void OnClick_Bauen()
    {
        if (state != UIState.CityHUD)
        {
            Debug.LogWarning("[UI] OnClick_Bauen: Nicht im CityHUD-State.");
            return;
        }
        if (_currentCity == null || buildMenu == null || buildMenuRoot == null)
        {
            Debug.LogWarning("[UI] OnClick_Bauen: Referenzen fehlen (_currentCity/buildMenu/buildMenuRoot).");
            return;
        }

        buildMenuRoot.SetActive(true);
        buildMenu.ShowForCity(_currentCity); // Listen füllen (baubar / vorhanden)
    }

    // BuildMenu → Button „Schließen“ ruft das hier auf
    public void OnClick_Bauen_Close()
    {
        if (buildMenu != null) buildMenu.Hide();
        if (buildMenuRoot != null) buildMenuRoot.SetActive(false);
    }
}
