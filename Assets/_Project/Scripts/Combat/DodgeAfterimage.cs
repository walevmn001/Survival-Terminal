using System.Collections.Generic;
using SurvivalTerminal.Player;
using UnityEngine;

namespace SurvivalTerminal.Combat
{
    /// <summary>
    /// Spawns 3 translucent cyan pixel-sprite afterimages during a dodge roll.
    /// </summary>
    [DisallowMultipleComponent]
    public class DodgeAfterimage : MonoBehaviour
    {
        private class Ghost
        {
            public GameObject go;
            public SpriteRenderer sr;
            public float elapsed;
            public float duration;
        }

        [SerializeField] private PlayerMovementController movement;
        [SerializeField] private SpriteRenderer sourceSprite;
        [SerializeField] private Color ghostColor = new Color(0.18f, 0.94f, 1.00f, 0.65f);

        private readonly List<Ghost> _ghosts = new List<Ghost>();
        private float _spawnTimer;
        private int _spawnRemaining;

        private void Awake()
        {
            if (movement == null) movement = GetComponentInParent<PlayerMovementController>();
            if (sourceSprite == null) sourceSprite = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnEnable()
        {
            if (movement != null) movement.OnDodgeStarted += HandleDodgeStarted;
        }

        private void OnDisable()
        {
            if (movement != null) movement.OnDodgeStarted -= HandleDodgeStarted;
        }

        private void HandleDodgeStarted()
        {
            _spawnRemaining = 3;
            _spawnTimer = 0f;
        }

        private void Update()
        {
            if (_spawnRemaining > 0)
            {
                _spawnTimer -= Time.deltaTime;
                if (_spawnTimer <= 0f)
                {
                    SpawnGhost();
                    _spawnRemaining--;
                    _spawnTimer = 0.065f;
                }
            }

            for (int i = _ghosts.Count - 1; i >= 0; i--)
            {
                Ghost g = _ghosts[i];
                g.elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(g.elapsed / g.duration);
                if (t >= 1f)
                {
                    if (g.go != null) Destroy(g.go);
                    _ghosts.RemoveAt(i);
                    continue;
                }

                Color c = ghostColor;
                c.a = ghostColor.a * (1f - t);
                g.sr.color = c;
            }
        }

        private void SpawnGhost()
        {
            if (sourceSprite == null || sourceSprite.sprite == null) return;

            var go = new GameObject("DodgeGhost");
            go.transform.position = sourceSprite.transform.position;
            go.transform.rotation = sourceSprite.transform.rotation;
            go.transform.localScale = sourceSprite.transform.lossyScale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sourceSprite.sprite;
            sr.flipX = sourceSprite.flipX;
            sr.color = ghostColor;
            sr.sortingOrder = sourceSprite.sortingOrder - 1;

            _ghosts.Add(new Ghost
            {
                go = go,
                sr = sr,
                elapsed = 0f,
                duration = 0.24f
            });
        }
    }
}
