using UnityEngine;

/// <summary>대상을 부드럽게 따라가는 2D 카메라. 맵 경계 밖은 보이지 않게 제한한다.</summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothing = 10f;
    public bool useBounds = true;
    public Vector2 boundsMin = new Vector2(-14f, -8f);
    public Vector2 boundsMax = new Vector2(14f, 8f);

    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 pos = Vector3.Lerp(transform.position, target.position, 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime));
        pos.z = transform.position.z;

        if (useBounds)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            pos.x = boundsMax.x - boundsMin.x <= halfW * 2f ? (boundsMin.x + boundsMax.x) * 0.5f : Mathf.Clamp(pos.x, boundsMin.x + halfW, boundsMax.x - halfW);
            pos.y = boundsMax.y - boundsMin.y <= halfH * 2f ? (boundsMin.y + boundsMax.y) * 0.5f : Mathf.Clamp(pos.y, boundsMin.y + halfH, boundsMax.y - halfH);
        }

        transform.position = pos;
    }
}
