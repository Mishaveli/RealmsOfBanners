using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MapInputRouter : MonoBehaviour
{
    public static event Action<Vector2> OnMapClicked; // world pos

    [Header("Click Settings")]
    public bool ignoreClickWhenPointerOverUI = true;

    [Tooltip("Welche UI-Layer blocken Klicks (z. B. nur 'UI')? 0 = ignorieren")]
    public LayerMask uiBlockLayers = 0;

    [Header("Raycast Filter")]
    [Tooltip("Layer, auf denen City-Collider liegen. Wenn dort nichts getroffen wird, gilt der Klick als 'Map'.")]
    public LayerMask cityLayers = ~0; // standard: alles

    Camera cam;

    void Awake()
    {
        cam = Camera.main;
    }

    void Update()
    {
        if (!ClickedThisFrame()) return;

        if (ignoreClickWhenPointerOverUI && EventSystem.current != null && IsPointerOverBlockingUI())
            return;

        if (cam == null) cam = Camera.main;
        if (!cam) return;

        Vector2 worldPos = cam.ScreenToWorldPoint(GetPointerScreenPosition());

        // Prüfe, ob wir eine City getroffen haben
        RaycastHit2D hit = Physics2D.Raycast(worldPos, Vector2.zero, 0f, cityLayers);
        if (hit.collider != null)
        {
            // City übernimmt den Klick selbst (City.OnMouseDown/Raycast in City.cs)
            return;
        }

        // -> Leere Karte angeklickt
        OnMapClicked?.Invoke(worldPos);
    }

    bool ClickedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    Vector2 GetPointerScreenPosition()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }

    bool IsPointerOverBlockingUI()
    {
        var pos = GetPointerScreenPosition();
        var data = new PointerEventData(EventSystem.current) { position = pos };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, results);

        foreach (var r in results)
        {
            var go = r.gameObject;
            if (!go) continue;

            // nur bestimmte Layer blocken (wenn gesetzt)
            if (uiBlockLayers.value != 0 && ((1 << go.layer) & uiBlockLayers.value) == 0)
                continue;

            // nur echte UI, die Raycasts annimmt
            var graphic = go.GetComponent<UnityEngine.UI.Graphic>();
            if (graphic != null && graphic.raycastTarget)
                return true;

            var maskable = go.GetComponent<UnityEngine.UI.MaskableGraphic>();
            if (maskable != null && maskable.raycastTarget)
                return true;
        }
        return false;
    }
}
