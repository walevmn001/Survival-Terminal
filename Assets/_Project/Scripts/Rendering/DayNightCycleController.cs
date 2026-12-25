using System;
using UnityEngine;

namespace SurvivalTerminal.Rendering
{
    public enum TimePhase
    {
        Dawn = 0,
        Day = 1,
        Dusk = 2,
        Night = 3
    }

    /// <summary>
    /// Drives directional sun/moon lighting, ambient fill, and atmospheric exponential fog
    /// for the post-apocalyptic HD-2D twilight look.
    /// </summary>
    [ExecuteAlways]
    public class DayNightCycleController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Light sunLight;

        [Header("Time Settings")]
        [SerializeField, Range(0f, 24f)] private float timeOfDay = 15.5f;
        [SerializeField, Min(10f)] private float dayDurationSeconds = 480f;
        [SerializeField] private bool pauseTime = false;
        [SerializeField] private bool previewInEditMode = true;
        [SerializeField] private float sunYaw = -35f;

        [Header("Atmosphere Curves & Gradients")]
        [SerializeField] private Gradient sunGradient;
        [SerializeField] private Gradient ambientGradient;
        [SerializeField] private Gradient fogGradient;
        [SerializeField] private AnimationCurve sunIntensityCurve;
        [SerializeField] private Vector2 fogDensityRange = new Vector2(0.012f, 0.022f);

        private TimePhase _currentPhase = TimePhase.Dusk;
        private int _dayCount = 1;
        private bool _hasInitializedPhase;

        public float TimeOfDay => timeOfDay;
        public int DayCount => _dayCount;
        public TimePhase CurrentPhase => _currentPhase;
        public bool IsPaused => pauseTime;

        public event Action<float> OnTimeOfDayChanged;
        public event Action<TimePhase> OnPhaseChanged;
        public event Action<int> OnDayPassed;

        private void Reset()
        {
            sunLight = GetComponent<Light>();
            InitializeDefaultAtmosphere();
            ApplyLighting(forceNotify: false);
        }

        private void OnEnable()
        {
            if (sunLight == null)
            {
                sunLight = GetComponent<Light>();
            }

            EnsureDefaultsInitialized();
            _hasInitializedPhase = false;
            ApplyLighting(forceNotify: false);
        }

        private void Update()
        {
            if (Application.isPlaying)
            {
                if (!pauseTime && dayDurationSeconds > 0f)
                {
                    float deltaHours = (Time.deltaTime / dayDurationSeconds) * 24f;
                    AdvanceTime(deltaHours);
                }
                else
                {
                    ApplyLighting(forceNotify: false);
                }
            }
            else if (previewInEditMode)
            {
                ApplyLighting(forceNotify: false);
            }
        }

        public void SetTimeOfDay(float hour)
        {
            timeOfDay = Mathf.Repeat(hour, 24f);
            ApplyLighting(forceNotify: true);
        }

        public void TogglePause()
        {
            pauseTime = !pauseTime;
        }

        private void AdvanceTime(float deltaHours)
        {
            float next = timeOfDay + deltaHours;
            if (next >= 24f)
            {
                next -= 24f;
                _dayCount++;
                OnDayPassed?.Invoke(_dayCount);
            }

            timeOfDay = next;
            ApplyLighting(forceNotify: true);
        }

        private void ApplyLighting(bool forceNotify)
        {
            EnsureDefaultsInitialized();

            float t = Mathf.Clamp01(timeOfDay / 24f);
            float intensity = Mathf.Max(0f, sunIntensityCurve.Evaluate(t));

            if (sunLight != null)
            {
                float sunPitch;
                if (timeOfDay >= 5.5f && timeOfDay <= 19.5f)
                {
                    float dayT = Mathf.InverseLerp(5.5f, 19.5f, timeOfDay);
                    sunPitch = Mathf.Lerp(12f, 168f, dayT);
                }
                else
                {
                    // Gentle moonlight angle during night.
                    float nightT = timeOfDay > 19.5f
                        ? Mathf.InverseLerp(19.5f, 29.5f, timeOfDay)
                        : Mathf.InverseLerp(-4.5f, 5.5f, timeOfDay);
                    sunPitch = Mathf.Lerp(28f, 152f, nightT);
                }

                sunLight.transform.rotation = Quaternion.Euler(sunPitch, sunYaw, 0f);
                sunLight.color = sunGradient.Evaluate(t);
                sunLight.intensity = intensity;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambientGradient.Evaluate(t);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogGradient.Evaluate(t);

            float normalizedDaylight = Mathf.Clamp01(intensity / 1.8f);
            RenderSettings.fogDensity = Mathf.Lerp(fogDensityRange.y, fogDensityRange.x, normalizedDaylight);

            TimePhase nextPhase = ComputePhase(timeOfDay);
            if (!_hasInitializedPhase || nextPhase != _currentPhase)
            {
                _currentPhase = nextPhase;
                _hasInitializedPhase = true;
                if (Application.isPlaying)
                {
                    OnPhaseChanged?.Invoke(_currentPhase);
                }
            }

            if (forceNotify && Application.isPlaying)
            {
                OnTimeOfDayChanged?.Invoke(timeOfDay);
            }
        }

        private static TimePhase ComputePhase(float hour)
        {
            if (hour >= 5f && hour < 8f) return TimePhase.Dawn;
            if (hour >= 8f && hour < 17f) return TimePhase.Day;
            if (hour >= 17f && hour < 20f) return TimePhase.Dusk;
            return TimePhase.Night;
        }

        private void EnsureDefaultsInitialized()
        {
            bool gradientMissing = sunGradient == null || sunGradient.colorKeys == null || sunGradient.colorKeys.Length < 2;
            bool ambientMissing = ambientGradient == null || ambientGradient.colorKeys == null || ambientGradient.colorKeys.Length < 2;
            bool fogMissing = fogGradient == null || fogGradient.colorKeys == null || fogGradient.colorKeys.Length < 2;
            bool curveMissing = sunIntensityCurve == null || sunIntensityCurve.length < 2;

            if (gradientMissing || ambientMissing || fogMissing || curveMissing)
            {
                InitializeDefaultAtmosphere();
            }
        }

        private void InitializeDefaultAtmosphere()
        {
            sunGradient = CreateGradient(
                new[]
                {
                    new GradientColorKey(new Color(0.28f, 0.42f, 0.68f), 0.00f),
                    new GradientColorKey(new Color(0.32f, 0.45f, 0.72f), 0.21f),
                    new GradientColorKey(new Color(0.98f, 0.58f, 0.32f), 0.29f),
                    new GradientColorKey(new Color(1.00f, 0.90f, 0.76f), 0.50f),
                    new GradientColorKey(new Color(0.98f, 0.52f, 0.24f), 0.73f),
                    new GradientColorKey(new Color(0.36f, 0.46f, 0.74f), 0.83f),
                    new GradientColorKey(new Color(0.28f, 0.42f, 0.68f), 1.00f)
                });

            ambientGradient = CreateGradient(
                new[]
                {
                    new GradientColorKey(new Color(0.22f, 0.27f, 0.38f), 0.00f),
                    new GradientColorKey(new Color(0.24f, 0.29f, 0.40f), 0.22f),
                    new GradientColorKey(new Color(0.36f, 0.34f, 0.42f), 0.30f),
                    new GradientColorKey(new Color(0.48f, 0.52f, 0.58f), 0.52f),
                    new GradientColorKey(new Color(0.34f, 0.33f, 0.42f), 0.74f),
                    new GradientColorKey(new Color(0.24f, 0.29f, 0.40f), 0.84f),
                    new GradientColorKey(new Color(0.22f, 0.27f, 0.38f), 1.00f)
                });

            fogGradient = CreateGradient(
                new[]
                {
                    new GradientColorKey(new Color(0.09f, 0.14f, 0.22f), 0.00f),
                    new GradientColorKey(new Color(0.11f, 0.16f, 0.24f), 0.22f),
                    new GradientColorKey(new Color(0.26f, 0.24f, 0.29f), 0.30f),
                    new GradientColorKey(new Color(0.32f, 0.38f, 0.44f), 0.52f),
                    new GradientColorKey(new Color(0.16f, 0.20f, 0.27f), 0.74f),
                    new GradientColorKey(new Color(0.10f, 0.15f, 0.23f), 0.84f),
                    new GradientColorKey(new Color(0.09f, 0.14f, 0.22f), 1.00f)
                });

            sunIntensityCurve = new AnimationCurve(
                new Keyframe(0.00f, 0.88f),
                new Keyframe(0.22f, 0.85f),
                new Keyframe(0.29f, 1.30f),
                new Keyframe(0.50f, 1.95f),
                new Keyframe(0.74f, 1.18f),
                new Keyframe(0.83f, 0.92f),
                new Keyframe(1.00f, 0.88f));
        }

        private static Gradient CreateGradient(GradientColorKey[] colorKeys)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                colorKeys,
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                });
            return gradient;
        }
    }
}
