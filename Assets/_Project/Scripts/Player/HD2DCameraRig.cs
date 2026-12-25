using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SurvivalTerminal.Player
{
    /// <summary>
    /// Smooth tilted top-down HD-2D camera rig with scroll zoom and hit-shake support.
    /// Automatically yields transform control if a CinemachineBrain component is present.
    /// </summary>
    [DisallowMultipleComponent]
    public class HD2DCameraRig : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Framing")]
        [SerializeField] private float fieldOfView = 35f;
        [SerializeField] private float pitchDegrees = 38f;
        [SerializeField] private float yawDegrees = 0f;
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 11.5f, -14.5f);
        [SerializeField, Min(0.01f)] private float smoothTime = 0.14f;

        [Header("Zoom")]
        [SerializeField] private bool allowScrollZoom = true;
        [SerializeField] private float minZoomMultiplier = 0.75f;
        [SerializeField] private float maxZoomMultiplier = 1.40f;
        [SerializeField] private float zoomStep = 0.08f;

        private Camera _camera;
        private Vector3 _velocity;
        private float _zoomMultiplier = 1f;
        private float _shakeAmplitude;
        private float _shakeDuration;
        private float _shakeTimer;
        private bool _yieldToCinemachine;

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _yieldToCinemachine = GetComponent("CinemachineBrain") != null;

            if (_camera != null)
            {
                _camera.orthographic = false;
                _camera.fieldOfView = fieldOfView;
            }

            if (!_yieldToCinemachine && target != null)
            {
                transform.position = target.position + followOffset * _zoomMultiplier;
                transform.rotation = Quaternion.Euler(pitchDegrees, yawDegrees, 0f);
            }
        }

        private void LateUpdate()
        {
            if (_yieldToCinemachine || target == null)
            {
                return;
            }

            if (allowScrollZoom)
            {
                float scroll = ReadScrollDelta();
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    _zoomMultiplier = Mathf.Clamp(
                        _zoomMultiplier - Mathf.Sign(scroll) * zoomStep,
                        minZoomMultiplier,
                        maxZoomMultiplier);
                }
            }

            Vector3 desiredPos = target.position + followOffset * _zoomMultiplier;
            Vector3 smoothedPos = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, smoothTime);

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTimer > 0f && _shakeDuration > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                float damping = Mathf.Clamp01(_shakeTimer / _shakeDuration);
                Vector2 rand = Random.insideUnitCircle * (_shakeAmplitude * damping);
                shakeOffset = transform.right * rand.x + transform.up * rand.y;
            }

            transform.position = smoothedPos + shakeOffset;
            transform.rotation = Quaternion.Euler(pitchDegrees, yawDegrees, 0f);

            if (_camera != null && !Mathf.Approximately(_camera.fieldOfView, fieldOfView))
            {
                _camera.fieldOfView = fieldOfView;
            }
        }

        public void Shake(float amplitude, float duration)
        {
            if (amplitude <= 0f || duration <= 0f)
            {
                return;
            }

            _shakeAmplitude = Mathf.Max(_shakeAmplitude, amplitude);
            _shakeDuration = Mathf.Max(_shakeDuration, duration);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void AdjustZoom(float delta)
        {
            _zoomMultiplier = Mathf.Clamp(_zoomMultiplier + delta, minZoomMultiplier, maxZoomMultiplier);
        }

        private static float ReadScrollDelta()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
#else
            return Input.mouseScrollDelta.y;
#endif
        }
    }
}
