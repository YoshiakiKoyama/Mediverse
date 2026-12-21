using UnityEngine;

/// <summary>Fits the full keyboard width in an orthographic view when the aspect ratio changes.</summary>
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(-200)]
public sealed class PcCamera : MonoBehaviour
{
    private Camera sceneCamera;
    private float lastAspect;

    private void Awake()
    {
        sceneCamera = GetComponent<Camera>();
        sceneCamera.orthographic = true;
        Update();
    }

    private void Update()
    {
        float aspect = sceneCamera.aspect;
        if (aspect <= 0 || aspect == lastAspect)
        {
            return;
        }

        lastAspect = aspect;
        // 52 white keys, bottom at -5. At 1920x1080 the half-height is 14.625.
        sceneCamera.orthographicSize = 26f / aspect;
        transform.SetPositionAndRotation(new Vector3(0, sceneCamera.orthographicSize - 5, -10), Quaternion.identity);
    }
}
