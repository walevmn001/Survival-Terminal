using UnityEngine;

namespace SurvivalTerminal.Combat
{
    /// <summary>
    /// Crisp hit-stop (impact freeze-frame) using unscaled time so combat feels weighty.
    /// Automatically restores Time.timeScale = 1f on expiry or disable.
    /// </summary>
    [DisallowMultipleComponent]
    public class HitStopController : MonoBehaviour
    {
        private static HitStopController _instance;
        private float _remainingUnscaled;
        private bool _isActive;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }
            _instance = this;
        }

        private void OnDisable()
        {
            if (_isActive)
            {
                Time.timeScale = 1f;
                _isActive = false;
                _remainingUnscaled = 0f;
            }
        }

        private void Update()
        {
            if (!_isActive) return;

            _remainingUnscaled -= Time.unscaledDeltaTime;
            if (_remainingUnscaled <= 0f)
            {
                Time.timeScale = 1f;
                _isActive = false;
                _remainingUnscaled = 0f;
            }
        }

        public static void Trigger(float durationSeconds)
        {
            if (durationSeconds <= 0.005f) return;

            if (_instance == null)
            {
                var go = new GameObject("HitStopController");
                _instance = go.AddComponent<HitStopController>();
            }

            _instance._remainingUnscaled = Mathf.Max(_instance._remainingUnscaled, Mathf.Min(durationSeconds, 0.12f));
            _instance._isActive = true;
            Time.timeScale = 0.08f;
        }
    }
}
