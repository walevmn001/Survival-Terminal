using SurvivalTerminal.Core;
using UnityEngine;

namespace SurvivalTerminal.Rendering
{
    /// <summary>
    /// Harmonic sci-fi cyan pulse for Terminal Obelisks, beacons, and crystal pylons.
    /// </summary>
    public class TerminalObeliskPulse : MonoBehaviour
    {
        [Header("Light Pulse")]
        [SerializeField] private Light targetLight;
        [SerializeField] private float minLightIntensity = 5.5f;
        [SerializeField] private float maxLightIntensity = 10.5f;

        [Header("Emission Pulse")]
        [SerializeField] private Renderer targetRenderer;
        [SerializeField, ColorUsage(true, true)] private Color baseEmissionColor = new Color(0.13f, 0.90f, 1.00f, 1f);
        [SerializeField] private float minEmissionMultiplier = 2.0f;
        [SerializeField] private float maxEmissionMultiplier = 4.6f;

        [Header("Wave Settings")]
        [SerializeField] private float pulseSpeed = 1.6f;
        [SerializeField] private Transform floatingCrystal;
        [SerializeField] private float floatAmplitude = 0.22f;
        [SerializeField] private float rotateSpeed = 35f;

        private MaterialPropertyBlock _propertyBlock;
        private Vector3 _crystalBaseLocalPos;

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            if (targetLight == null)
            {
                targetLight = GetComponentInChildren<Light>();
            }
            if (floatingCrystal != null)
            {
                _crystalBaseLocalPos = floatingCrystal.localPosition;
            }
        }

        private void Update()
        {
            float wave = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;

            if (targetLight != null)
            {
                targetLight.intensity = Mathf.Lerp(minLightIntensity, maxLightIntensity, wave);
            }

            if (targetRenderer != null)
            {
                float mult = Mathf.Lerp(minEmissionMultiplier, maxEmissionMultiplier, wave);
                targetRenderer.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(GameConstants.EmissionColorId, baseEmissionColor * mult);
                targetRenderer.SetPropertyBlock(_propertyBlock);
            }

            if (floatingCrystal != null)
            {
                float offsetY = Mathf.Sin(Time.time * pulseSpeed * 1.15f) * floatAmplitude;
                floatingCrystal.localPosition = _crystalBaseLocalPos + Vector3.up * offsetY;
                floatingCrystal.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.Self);
            }
        }
    }
}
