using UnityEngine;

namespace SurvivalTerminal.Rendering
{
    /// <summary>
    /// Applies smooth Perlin noise intensity, range, and optional micro-position flicker
    /// for campfires, torches, and damaged industrial lamps.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public class LightFlicker : MonoBehaviour
    {
        [SerializeField] private float baseIntensity = 6.0f;
        [SerializeField] private float intensityVariance = 1.4f;
        [SerializeField] private float baseRange = 11.0f;
        [SerializeField] private float rangeVariance = 0.8f;
        [SerializeField] private float flickerSpeed = 6.5f;
        [SerializeField] private float positionJitter = 0.05f;

        private Light _light;
        private Vector3 _initialLocalPos;
        private float _noiseOffset;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _initialLocalPos = transform.localPosition;
            _noiseOffset = Random.Range(0f, 100f);

            if (baseIntensity <= 0f) baseIntensity = _light.intensity;
            if (baseRange <= 0f) baseRange = _light.range;
        }

        private void Update()
        {
            float t = Time.time * flickerSpeed + _noiseOffset;
            float n1 = Mathf.PerlinNoise(t, 0.37f) * 2f - 1f;
            float n2 = Mathf.PerlinNoise(t * 0.7f, 1.91f) * 2f - 1f;

            _light.intensity = Mathf.Max(0.1f, baseIntensity + n1 * intensityVariance);
            _light.range = Mathf.Max(0.5f, baseRange + n2 * rangeVariance);

            if (positionJitter > 0f)
            {
                float jx = (Mathf.PerlinNoise(t * 1.1f, 3.1f) - 0.5f) * 2f * positionJitter;
                float jy = (Mathf.PerlinNoise(t * 1.3f, 5.7f) - 0.5f) * 2f * positionJitter;
                transform.localPosition = _initialLocalPos + new Vector3(jx, jy, 0f);
            }
        }
    }
}
