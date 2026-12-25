using UnityEngine;

namespace SurvivalTerminal.Rendering
{
    public enum BillboardMode
    {
        YAxisOnly = 0,
        CameraPitchTilt = 1,
        FullCameraFacing = 2
    }

    /// <summary>
    /// Keeps 2D pixel-art sprites properly oriented toward the HD-2D perspective camera
    /// while preserving ground contact and crisp silhouette height.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class HD2DBillboard : MonoBehaviour
    {
        [SerializeField] private BillboardMode mode = BillboardMode.CameraPitchTilt;
        [SerializeField, Range(-45f, 60f)] private float pitchTiltDegrees = 12f;
        [SerializeField] private Camera targetCamera;

        private void LateUpdate()
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 camEuler = cam.transform.eulerAngles;
            switch (mode)
            {
                case BillboardMode.YAxisOnly:
                    transform.rotation = Quaternion.Euler(0f, camEuler.y, 0f);
                    break;
                case BillboardMode.CameraPitchTilt:
                    transform.rotation = Quaternion.Euler(pitchTiltDegrees, camEuler.y, 0f);
                    break;
                case BillboardMode.FullCameraFacing:
                    transform.rotation = cam.transform.rotation;
                    break;
            }
        }
    }
}
