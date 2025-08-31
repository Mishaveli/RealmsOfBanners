using System.Linq;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Camera))]
public class CameraPanZoom2D : MonoBehaviour
{
    [Header("Movement")]
    public float keyPanSpeed = 10f;      // WASD/Arrow Keys
    public float dragPanSpeed = 1.0f;    // Rechte Maustaste ziehen
    public bool edgeScroll = false;
    public float edgeSize = 12f;         // Pixel vom Bildschirmrand
    public float edgeSpeed = 10f;

    [Header("Zoom")]
    public float zoomStep = 2f;
    public float minOrthoSize = 2f;      // näher ran erlauben
    public float maxOrthoSize = 60f;
    public bool invertZoomScroll = false; // Scrollrichtung umkehren
    public float zoomSensitivity = 1.0f;  // Feintuning

    [Header("Bounds / Map")]
    public SpriteRenderer mapSprite;          // Karten-SpriteRenderer hier zuweisen (kann irgendwo in der Szene liegen)
    public Rect worldBounds = new Rect(-50, -50, 100, 100); // Fallback
    public float padding = 1f;                // Rand fürs Clamp
    public float initialMargin = 1.5f;        // Rand beim ersten „Fit“
    public bool autoDetectMapIfEmpty = true;  // größte SpriteRenderer-Fläche automatisch suchen

    [Header("Focus")]
    public float focusLerp = 12f;             // Geschwindigkeit für FocusTo()
    private Vector3? _focusTarget;            // Zielposition für weiches Fokussieren

    private Camera cam;
    private Vector3 dragOriginWorld;
    private bool dragging;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;

        // Auto-Detect der Karte, falls nicht gesetzt (neue API, keine Deprecation)
        if (!mapSprite && autoDetectMapIfEmpty)
        {
            var all = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            if (all != null && all.Length > 0)
            {
                mapSprite = all
                    .OrderByDescending(sr => sr.bounds.size.x * sr.bounds.size.y)
                    .FirstOrDefault();
            }
        }

        if (mapSprite)
        {
            var b = mapSprite.bounds;
            worldBounds = new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
            FitToMap();
        }
        else
        {
            // Kein mapSprite zugewiesen: auf Fallback-Bounds zentrieren
            transform.position = new Vector3(worldBounds.center.x, worldBounds.center.y, transform.position.z);
        }

        ClampToBounds();
    }

    void Update()
    {
        HandleKeyboardPan();
        HandleEdgeScroll();
        HandleMouseDragPan();
        HandleZoom();
        ClampToBounds();

        // Hotkey: F → FitToMap
        #if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) FitToMap();
        #else
        if (Input.GetKeyDown(KeyCode.F)) FitToMap();
        #endif
    }

    void LateUpdate()
    {
        if (_focusTarget.HasValue)
        {
            var to = _focusTarget.Value;
            to.z = transform.position.z; // Z beibehalten

            transform.position = Vector3.Lerp(transform.position, to, Time.deltaTime * Mathf.Max(0.01f, focusLerp));

            if ((transform.position - to).sqrMagnitude < 0.0001f)
            {
                transform.position = to;
                _focusTarget = null;
            }
            ClampToBounds();
        }
    }

    // --- Eingaben ---

    void HandleKeyboardPan()
    {
        float h = 0f, v = 0f;

        #if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  h -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  v -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    v += 1f;
        }
        #else
        h = Input.GetAxisRaw("Horizontal");
        v = Input.GetAxisRaw("Vertical");
        #endif

        if (h != 0f || v != 0f)
        {
            float speed = keyPanSpeed * Time.deltaTime * Mathf.Lerp(
                0.5f, 1.5f,
                Mathf.InverseLerp(minOrthoSize, maxOrthoSize, cam.orthographicSize)
            );
            transform.position += new Vector3(h, v, 0f) * speed;
            _focusTarget = null; // manuelle Eingabe bricht Fokus ab
        }
    }

    void HandleEdgeScroll()
    {
        if (!edgeScroll) return;

        Vector2 mp;
        #if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return;
        mp = Mouse.current.position.ReadValue();
        #else
        mp = Input.mousePosition;
        #endif

        Vector3 delta = Vector3.zero;
        if (mp.x <= edgeSize)                 delta.x -= 1f;
        if (mp.x >= Screen.width - edgeSize)  delta.x += 1f;
        if (mp.y <= edgeSize)                 delta.y -= 1f;
        if (mp.y >= Screen.height - edgeSize) delta.y += 1f;

        if (delta.sqrMagnitude > 0f)
        {
            float speed = edgeSpeed * Time.deltaTime * Mathf.Lerp(
                0.5f, 1.5f,
                Mathf.InverseLerp(minOrthoSize, maxOrthoSize, cam.orthographicSize)
            );
            transform.position += delta.normalized * speed;
            _focusTarget = null;
        }
    }

    void HandleMouseDragPan()
    {
        #if ENABLE_INPUT_SYSTEM
        var ms = Mouse.current;
        if (ms == null) return;

        if (ms.rightButton.wasPressedThisFrame)
        {
            dragging = true;
            var p = ms.position.ReadValue();
            dragOriginWorld = cam.ScreenToWorldPoint(new Vector3(p.x, p.y, 0f));
            _focusTarget = null;
        }
        if (ms.rightButton.wasReleasedThisFrame) dragging = false;

        if (dragging)
        {
            var p = ms.position.ReadValue();
            Vector3 current = cam.ScreenToWorldPoint(new Vector3(p.x, p.y, 0f));
            Vector3 diff = dragOriginWorld - current;
            transform.position += diff * dragPanSpeed;
        }
        #else
        if (Input.GetMouseButtonDown(1))
        {
            dragging = true;
            dragOriginWorld = cam.ScreenToWorldPoint(Input.mousePosition);
            _focusTarget = null;
        }
        if (Input.GetMouseButtonUp(1)) dragging = false;

        if (dragging)
        {
            Vector3 current = cam.ScreenToWorldPoint(Input.mousePosition);
            Vector3 diff = dragOriginWorld - current;
            transform.position += diff * dragPanSpeed;
        }
        #endif
    }

    void HandleZoom()
    {
        float scroll = 0f;

        #if ENABLE_INPUT_SYSTEM
        var ms = Mouse.current;
        if (ms != null) scroll = ms.scroll.ReadValue().y; // kann +/- sein
        #else
        scroll = Input.mouseScrollDelta.y;
        #endif

        if (Mathf.Abs(scroll) < 0.0001f) return;

        // Standard: Mausrad nach vorn = reinzoomen
        float sign = invertZoomScroll ? 1f : -1f;
        float delta = sign * scroll * zoomStep * zoomSensitivity;

        float before = cam.orthographicSize;
        float target = Mathf.Clamp(before + delta, minOrthoSize, maxOrthoSize);

        // Zoom auf die aktuelle Mausposition
        Vector3 mouseWorldBefore;
        #if ENABLE_INPUT_SYSTEM
        Vector2 mp = (Mouse.current != null) ? Mouse.current.position.ReadValue() : Vector2.zero;
        mouseWorldBefore = cam.ScreenToWorldPoint(new Vector3(mp.x, mp.y, 0f));
        #else
        mouseWorldBefore = cam.ScreenToWorldPoint(Input.mousePosition);
        #endif

        cam.orthographicSize = target;

        Vector3 mouseWorldAfter;
        #if ENABLE_INPUT_SYSTEM
        Vector2 mp2 = (Mouse.current != null) ? Mouse.current.position.ReadValue() : Vector2.zero;
        mouseWorldAfter = cam.ScreenToWorldPoint(new Vector3(mp2.x, mp2.y, 0f));
        #else
        mouseWorldAfter = cam.ScreenToWorldPoint(Input.mousePosition);
        #endif

        transform.position += (mouseWorldBefore - mouseWorldAfter);
        _focusTarget = null; // manueller Zoom bricht Fokus ab
    }

    // --- Helpers ---

    public void FitToMap()
    {
        if (worldBounds.width <= 0f || worldBounds.height <= 0f) return;

        // OrthoSize wählen, damit die Map (minus Margin) in den View passt
        float halfH = worldBounds.height * 0.5f - initialMargin;
        float halfW = (worldBounds.width * 0.5f - initialMargin) / cam.aspect;
        float size = Mathf.Clamp(Mathf.Min(halfH, halfW), minOrthoSize, maxOrthoSize);
        cam.orthographicSize = size;

        // Kamera aufs Map-Zentrum setzen
        transform.position = new Vector3(worldBounds.center.x, worldBounds.center.y, transform.position.z);
    }

    void ClampToBounds()
    {
        float camHalfH = cam.orthographicSize;
        float camHalfW = camHalfH * cam.aspect;

        // Wenn die Kamera größer als die Map ist → Zentrieren statt clampen (verhindert Flippen)
        bool tooWide = (camHalfW * 2f + padding * 2f) >= worldBounds.width;
        bool tooTall = (camHalfH * 2f + padding * 2f) >= worldBounds.height;
        if (tooWide || tooTall)
        {
            transform.position = new Vector3(worldBounds.center.x, worldBounds.center.y, transform.position.z);
            return;
        }

        float minX = worldBounds.xMin + camHalfW + padding;
        float maxX = worldBounds.xMax - camHalfW - padding;
        float minY = worldBounds.yMin + camHalfH + padding;
        float maxY = worldBounds.yMax - camHalfH - padding;

        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, minX, maxX);
        p.y = Mathf.Clamp(p.y, minY, maxY);
        transform.position = p;
    }

    // --- Public API ---

    /// <summary>
    /// Fokussiert die Kamera sanft auf eine Weltposition (Z bleibt Kamera-Z).
    /// </summary>
    public void FocusTo(Vector3 worldPosition, float lerpSpeed = -1f)
    {
        _focusTarget = new Vector3(worldPosition.x, worldPosition.y, transform.position.z);
        if (lerpSpeed > 0f) focusLerp = lerpSpeed;
    }
}
