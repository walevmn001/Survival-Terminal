using System.Collections.Generic;
using UnityEngine;

namespace SurvivalTerminal.World
{
    /// <summary>
    /// Environmental radiation pocket that exposes nearby players to radiation buildup.
    /// </summary>
    [DisallowMultipleComponent]
    public class RadiationZone : MonoBehaviour
    {
        public static readonly List<RadiationZone> ActiveZones = new List<RadiationZone>();

        [SerializeField, Min(1f)] private float radius = 5.5f;
        [SerializeField, Min(0.1f)] private float radiationPerSecond = 7.5f;
        [SerializeField] private Light hazardLight;
        [SerializeField] private float baseLightIntensity = 5.5f;
        [SerializeField] private float pulseSpeed = 2.4f;

        public float Radius => radius;
        public float RadiationPerSecond => radiationPerSecond;

        private void OnEnable()
        {
            if (!ActiveZones.Contains(this))
            {
                ActiveZones.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveZones.Remove(this);
        }

        private void Update()
        {
            if (hazardLight != null)
            {
                float wave = 0.72f + 0.28f * Mathf.Sin(Time.time * pulseSpeed);
                hazardLight.intensity = baseLightIntensity * wave;
            }
        }

        public bool ContainsPoint(Vector3 worldPos)
        {
            Vector3 delta = worldPos - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= radius * radius;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1.0f, 0.18f, 0.39f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
