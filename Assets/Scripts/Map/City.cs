using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;

#if UNITY_EDITOR
using UnityEditor;
#endif

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem; // Neues Input System
#endif

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))] // z. B. BoxCollider2D/CircleCollider2D am Root
public class City : MonoBehaviour
{
    // --- EVENTS ---
    public static event Action<City> OnCitySelected;

    // --- SPIELLOGIK ---
    [Header("Ownership & Economy")]
    [Tooltip("0 = neutral, 1 = Spieler, 2+ = KI-Fraktionen")]
    public int ownerPlayerId = 1;

    [Tooltip("Zuständige Fraktion (für Wappen/Name im UI)")]
    public FactionData owner; // ScriptableObject: factionName, crest

    [Tooltip("Gold-Einkommen je Runde aus dieser Stadt (ohne Gebäude/Unterhalt)")]
    public int baseIncome = 20;

    [Tooltip("Einfacher Verteidigungsbonus der Stadtmauer (wirkt auf GarrisonStrength)")]
    public int wallBonus = 2;

    [Header("Garnison (UnitStacks)")]
    public List<UnitStack> garrison = new();

    public int GarrisonStrength
    {
        get
        {
            int def = 0;
            if (garrison != null)
            {
                foreach (var s in garrison)
                    def += s != null ? s.PowerDefense : 0;
            }
            return def + wallBonus * 5;
        }
    }

    // --- VISUALS / LABEL ---
    [Header("City Info")]
    public string cityName = "Neue Stadt";
    public int population = 0;

    [Header("UI (World Label)")]
    public TMP_Text nameLabel;
    public bool keepUpright = true;

    [Header("Visual")]
    public Transform highlight;
    public SpriteRenderer citySpriteRenderer;

    public enum CityType { Inland, Harbor, Fortress, Capital, Village, Metropolis }
    [Header("Type & Sprites")]
    public CityType cityType = CityType.Inland;
    public Sprite inlandSprite;
    public Sprite harborSprite;
    public Sprite fortressSprite;
    public Sprite capitalSprite;
    public Sprite villageSprite;
    public Sprite metropolisSprite;

    // intern
    bool _isSelected = false;
    CityType _lastAppliedType;

    // --- INTERACTION / INPUT ---
    [Header("Interaction")]
    [Tooltip("Geschwindigkeit für Kamera-Fokus (wird an CameraPanZoom2D übergeben)")]
    public float clickFocusLerp = 12f;

    [Tooltip("Wenn true, werden Klicks ignoriert, wenn der Mauszeiger über UI liegt.")]
    public bool ignoreClickWhenPointerOverUI = true;

    [Tooltip("Wenn true, wird zusätzlich per Physics2D.Raycast in Update geklickt.")]
    public bool useRaycastClick = true;

    public LayerMask clickMask = default;

    [Header("Optional UI Hook")]
    public CityManagerUI cityUI;

    // ---------------- LEBENSZYKLUS ----------------

    void OnEnable()
    {
        ApplyNameToUI();
        ApplySpriteByType();
        if (highlight) highlight.gameObject.SetActive(false);

        if (nameLabel && keepUpright)
            nameLabel.transform.rotation = Quaternion.identity;
    }

    void Start()
    {
        ApplySpriteByType();
    }

    void Update()
    {
        // Label in 2D begradigen
        if (nameLabel && keepUpright && nameLabel.transform.rotation != Quaternion.identity)
            nameLabel.transform.rotation = Quaternion.identity;

        // Laufzeit-Typwechsel anwenden
        if (_lastAppliedType != cityType)
            ApplySpriteByType();

        // Raycast-Klick
        bool clicked =
#if ENABLE_INPUT_SYSTEM
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
#else
            Input.GetMouseButtonDown(0);
#endif

        if (useRaycastClick && clicked)
        {
            if (ignoreClickWhenPointerOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            var cam = Camera.main;
            if (cam != null)
            {
#if ENABLE_INPUT_SYSTEM
                Vector3 screenPos = (Mouse.current != null) ? (Vector3)Mouse.current.position.ReadValue() : Vector3.zero;
#else
                Vector3 screenPos = Input.mousePosition;
#endif
                Vector2 worldPos = cam.ScreenToWorldPoint(screenPos);

                RaycastHit2D hit = (clickMask.value != 0)
                    ? Physics2D.Raycast(worldPos, Vector2.zero, 0f, clickMask)
                    : Physics2D.Raycast(worldPos, Vector2.zero);

                if (hit.collider && hit.collider.gameObject == gameObject)
                {
                    Debug.Log("### Raycast-Klick erkannt bei " + cityName, this);
                    HandleClicked();
                }
            }
        }
    }

    void OnValidate()
    {
        ApplyNameToUI();

#if UNITY_EDITOR
        EditorApplication.delayCall += () =>
        {
            if (this == null) return;
            if (!gameObject) return;
            ApplySpriteByType();
        };
#endif

        if (nameLabel && keepUpright)
            nameLabel.transform.rotation = Quaternion.identity;
    }

    // ---------------- PUBLIC API ----------------

    public void Rename(string newName)
    {
        if (!string.IsNullOrWhiteSpace(newName))
            cityName = newName.Trim();

        gameObject.name = $"City_{cityName}";
        ApplyNameToUI();
    }

    public void SetType(CityType newType)
    {
        cityType = newType;
        ApplySpriteByType();
    }

    public void SetSelected(bool isSelected)
    {
        _isSelected = isSelected;
        if (highlight) highlight.gameObject.SetActive(isSelected);
    }

    public void AddToGarrison(UnitDef def, int count)
    {
        if (def == null || count <= 0) return;

        var stack = garrison.Find(s => s != null && s.def == def);
        if (stack == null)
        {
            stack = new UnitStack { def = def, count = 0 };
            garrison.Add(stack);
        }

        stack.count += count;
    }

    public void Select() => HandleClicked();

    // ---------------- INPUT ----------------

    void OnMouseEnter()
    {
        if (highlight) highlight.gameObject.SetActive(true);
    }

    void OnMouseExit()
    {
        if (highlight && !_isSelected) highlight.gameObject.SetActive(false);
    }

    void OnMouseDown()
    {
        if (ignoreClickWhenPointerOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            Debug.Log("[City] Klick ignoriert (Pointer über UI): " + cityName, this);
            return;
        }

        Debug.Log("### OnMouseDown ausgelöst bei " + cityName, this);
        HandleClicked();
    }

    // ---------------- KLICK-HANDLER ----------------

    void HandleClicked()
    {
        try { CityRegistry.SetSelected(this); } catch { /* optional */ }

        if (cityUI) cityUI.Show(this);

        int subs = OnCitySelected?.GetInvocationList()?.Length ?? 0;
        Debug.Log($"[City] OnCitySelected-Subscriber: {subs}");
        OnCitySelected?.Invoke(this);

        if (subs == 0)
        {
            var ui = UnityEngine.Object.FindFirstObjectByType<UIStateController>(FindObjectsInactive.Include);
            if (ui != null)
            {
                Debug.LogWarning("[City] Kein Subscriber – Fallback: UIStateController.ForceShowCityHUD(this)");
                ui.ForceShowCityHUD(this);
            }
            else
            {
                Debug.LogError("[City] Kein UIStateController in Szene gefunden.");
            }
        }

        // Kamera auf diese Stadt fokussieren
        FocusCamera();
    }

    void FocusCamera()
    {
        var cam = Camera.main;
        if (!cam) return;

        var panZoom = cam.GetComponent<CameraPanZoom2D>();
        if (panZoom != null)
        {
            // sanftes Fokussieren mit konfigurierbarem Lerp-Speed
            panZoom.FocusTo(transform.position, clickFocusLerp);
        }
        else
        {
            // Fallback: sofortige Positionierung
            Vector3 target = new Vector3(transform.position.x, transform.position.y, cam.transform.position.z);
            cam.transform.position = target;
        }
    }

    // ---------------- HILFSMETHODEN ----------------

    void ApplyNameToUI()
    {
        if (nameLabel) nameLabel.text = cityName;
    }

    void ApplySpriteByType()
    {
        _lastAppliedType = cityType;

        if (!citySpriteRenderer)
        {
            Debug.LogWarning($"[City] Kein SpriteRenderer zugewiesen bei '{name}'.", this);
            return;
        }

        Sprite s = null;
        switch (cityType)
        {
            case CityType.Inland:     s = inlandSprite;     break;
            case CityType.Harbor:     s = harborSprite;     break;
            case CityType.Fortress:   s = fortressSprite;   break;
            case CityType.Capital:    s = capitalSprite;    break;
            case CityType.Village:    s = villageSprite;    break;
            case CityType.Metropolis: s = metropolisSprite; break;
        }

        if (!s)
        {
            Debug.LogWarning($"[City] Für Typ '{cityType}' ist kein Sprite zugewiesen bei '{name}'.", this);
            return;
        }

        if (citySpriteRenderer.sprite != s)
            citySpriteRenderer.sprite = s;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        var col = GetComponent<Collider2D>();
        if (!col) return;
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.35f);
        Gizmos.matrix = transform.localToWorldMatrix;
        var bounds = col.bounds;
        Gizmos.DrawCube(transform.InverseTransformPoint(bounds.center), bounds.size);
    }

    [ContextMenu("Fit Collider to Sprite (rough)")]
    void FitColliderToSprite()
    {
        var col = GetComponent<Collider2D>();
        if (!col || !citySpriteRenderer || !citySpriteRenderer.sprite) return;

        var b = citySpriteRenderer.sprite.bounds;
        if (col is BoxCollider2D bc)
        {
            bc.offset = b.center;
            bc.size   = b.size;
        }
        else if (col is CircleCollider2D cc)
        {
            cc.offset = b.center;
            cc.radius = Mathf.Max(b.extents.x, b.extents.y);
        }
        Debug.Log("[City] Collider grob an Sprite angepasst: " + cityName, this);
    }
#endif
}
