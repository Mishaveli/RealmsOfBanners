using UnityEngine;

public class CameraFocus : MonoBehaviour
{
    public Camera cam;
    public float moveSpeed = 5f;   // Je kleiner, desto langsamer schwingt die Kamera
    public float stopDistance = 0.01f;

    Vector3? target;

    void Reset()
    {
        if (!cam) cam = Camera.main;
    }

    public void Focus(Transform t)
    {
        if (!cam || !t) return;
        var camPos = cam.transform.position;
        target = new Vector3(t.position.x, t.position.y, camPos.z);
    }

    void Update()
    {
        if (!target.HasValue) return;

        var p = cam.transform.position;
        var to = target.Value;

        // Sanftes Hinschwingen
        p = Vector3.Lerp(p, to, moveSpeed * Time.deltaTime);

        cam.transform.position = p;

        if ((p - to).sqrMagnitude <= stopDistance * stopDistance)
            target = null;
    }
}
