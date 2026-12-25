using UnityEngine;

namespace SurvivalTerminal.Rendering
{
    /// <summary>
    /// Lightweight, zero-allocation frame-by-frame sprite animation driver used by both
    /// PlayerSpriteAnimator and DinoController for Idle, Move, Attack, Eat, Dodge, Hurt,
    /// Unconscious, Faint, and Dead sprite sequences.
    /// </summary>
    public sealed class SpriteFrameAnimator
    {
        private SpriteRenderer _target;

        private Sprite[] _loopFrames;
        private float _loopFps = 6f;
        private string _loopKey;

        private Sprite[] _actionFrames;
        private float _actionFps = 10f;
        private float _actionTimer;
        private float _actionDuration;
        private bool _actionHoldLast;
        private int _actionPriority;
        private string _actionKey;

        private float _frameTimer;
        private int _frameIndex;

        public bool IsPlayingAction => _actionFrames != null && _actionFrames.Length > 0 && (_actionHoldLast || _actionTimer < _actionDuration);
        public string CurrentKey => IsPlayingAction ? _actionKey : _loopKey;
        public bool HasLoopFrames => _loopFrames != null && _loopFrames.Length > 0;

        public void SetTarget(SpriteRenderer target)
        {
            _target = target;
        }

        public void PlayLoop(Sprite[] frames, float fps, string key)
        {
            if (frames == null || frames.Length == 0) return;

            bool changed = _loopKey != key || !ReferenceEquals(_loopFrames, frames);
            _loopFrames = frames;
            _loopFps = Mathf.Max(0.5f, fps);
            _loopKey = key;

            if (changed && !IsPlayingAction)
            {
                _frameIndex = 0;
                _frameTimer = 0f;
                ApplyCurrentSprite(frames, 0);
            }
        }

        public void PlayAction(Sprite[] frames, float fps, float duration, string key, int priority = 1, bool holdLastFrame = false)
        {
            if (frames == null || frames.Length == 0) return;

            if (IsPlayingAction && priority < _actionPriority)
            {
                return;
            }

            bool sameHeldAction = _actionKey == key && holdLastFrame && IsPlayingAction;
            if (sameHeldAction)
            {
                return;
            }

            _actionFrames = frames;
            _actionFps = Mathf.Max(0.5f, fps);
            _actionDuration = Mathf.Max(0.05f, duration);
            _actionTimer = 0f;
            _actionHoldLast = holdLastFrame;
            _actionPriority = priority;
            _actionKey = key;

            _frameIndex = 0;
            _frameTimer = 0f;
            ApplyCurrentSprite(frames, 0);
        }

        public void ClearAction()
        {
            if (_actionFrames == null) return;
            _actionFrames = null;
            _actionKey = null;
            _actionPriority = 0;
            _actionHoldLast = false;
            _actionTimer = 0f;
            _actionDuration = 0f;
            _frameIndex = 0;
            _frameTimer = 0f;
            if (_loopFrames != null && _loopFrames.Length > 0)
            {
                ApplyCurrentSprite(_loopFrames, 0);
            }
        }

        public void Tick(float deltaTime)
        {
            if (_target == null) return;

            if (_actionFrames != null && _actionFrames.Length > 0)
            {
                _actionTimer += deltaTime;
                if (!_actionHoldLast && _actionTimer >= _actionDuration)
                {
                    ClearAction();
                    return;
                }

                float frameStep = 1f / _actionFps;
                _frameTimer += deltaTime;
                while (_frameTimer >= frameStep)
                {
                    _frameTimer -= frameStep;
                    if (_frameIndex < _actionFrames.Length - 1)
                    {
                        _frameIndex++;
                    }
                    else if (!_actionHoldLast)
                    {
                        _frameIndex = 0;
                    }
                }

                ApplyCurrentSprite(_actionFrames, _frameIndex);
                return;
            }

            if (_loopFrames == null || _loopFrames.Length == 0) return;

            if (_loopFrames.Length == 1)
            {
                ApplyCurrentSprite(_loopFrames, 0);
                return;
            }

            float loopStep = 1f / _loopFps;
            _frameTimer += deltaTime;
            while (_frameTimer >= loopStep)
            {
                _frameTimer -= loopStep;
                _frameIndex = (_frameIndex + 1) % _loopFrames.Length;
            }

            ApplyCurrentSprite(_loopFrames, _frameIndex);
        }

        private void ApplyCurrentSprite(Sprite[] frames, int index)
        {
            if (_target == null || frames == null || frames.Length == 0) return;
            int safe = Mathf.Clamp(index, 0, frames.Length - 1);
            Sprite s = frames[safe];
            if (s != null && _target.sprite != s)
            {
                _target.sprite = s;
            }
        }
    }
}
