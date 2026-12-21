// A tiny tween runner: no packages, unscaled time, tweens die with their owner object.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public enum Ease { Linear, InQuad, OutQuad, InOutQuad, OutCubic, InOutCubic, OutBack, OutBackStrong, OutElastic, OutBounce, InOutSine }

    public sealed class TweenHandle
    {
        internal float Duration, Delay, Elapsed;
        internal Action<float> Step;
        internal Action Done;
        internal Ease Ease;
        internal UnityEngine.Object Owner;
        internal bool HasOwner;
        internal int Loops; // 0 = once, -1 = forever
        public bool Alive = true;

        public void Kill() { Alive = false; }
    }

    public class TweenRunner : MonoBehaviour
    {
        internal static TweenRunner Instance;
        readonly List<TweenHandle> items = new List<TweenHandle>();
        readonly List<TweenHandle> adding = new List<TweenHandle>();

        void Awake() { Instance = this; }

        internal void Add(TweenHandle h) { adding.Add(h); }

        void Update()
        {
            if (adding.Count > 0)
            {
                items.AddRange(adding);
                adding.Clear();
            }
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < items.Count; i++)
            {
                var h = items[i];
                if (!h.Alive) continue;
                if (h.HasOwner && h.Owner == null) { h.Alive = false; continue; }
                if (h.Delay > 0) { h.Delay -= dt; if (h.Delay > 0) continue; }
                h.Elapsed += dt;
                float t = h.Duration <= 0 ? 1f : Mathf.Clamp01(h.Elapsed / h.Duration);
                try
                {
                    h.Step?.Invoke(Tween.Evaluate(h.Ease, t));
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    h.Alive = false;
                    continue;
                }
                if (t >= 1f)
                {
                    if (h.Loops != 0)
                    {
                        h.Elapsed = 0;
                        if (h.Loops > 0) h.Loops--;
                        continue;
                    }
                    h.Alive = false;
                    try { h.Done?.Invoke(); }
                    catch (Exception e) { Debug.LogException(e); }
                }
            }
            items.RemoveAll(x => !x.Alive);
        }
    }

    public static class Tween
    {
        public static TweenHandle Run(float duration, Action<float> step, Ease ease = Ease.OutCubic, float delay = 0f,
            Action done = null, UnityEngine.Object owner = null, int loops = 0)
        {
            var h = new TweenHandle
            {
                Duration = duration, Step = step, Ease = ease, Delay = delay, Done = done,
                Owner = owner, HasOwner = owner != null, Loops = loops,
            };
            if (TweenRunner.Instance == null)
            {
                // No runner yet (should not happen after App boots): finish at once.
                step?.Invoke(1f);
                done?.Invoke();
                h.Alive = false;
                return h;
            }
            TweenRunner.Instance.Add(h);
            return h;
        }

        public static TweenHandle Delay(float seconds, Action done, UnityEngine.Object owner = null)
            => Run(0f, null, Ease.Linear, seconds, done, owner);

        public static TweenHandle Move(RectTransform rt, Vector2 to, float duration, Ease ease = Ease.OutCubic, float delay = 0f, Action done = null)
        {
            Vector2 from = rt.anchoredPosition;
            bool started = false;
            return Run(duration, t =>
            {
                if (!started) { from = rt.anchoredPosition; started = true; }
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, t);
            }, ease, delay, done, rt);
        }

        public static TweenHandle Scale(Transform tr, float to, float duration, Ease ease = Ease.OutBack, float delay = 0f, Action done = null)
        {
            Vector3 from = tr.localScale;
            bool started = false;
            return Run(duration, t =>
            {
                if (!started) { from = tr.localScale; started = true; }
                tr.localScale = Vector3.LerpUnclamped(from, Vector3.one * to, t);
            }, ease, delay, done, tr);
        }

        public static TweenHandle Fade(CanvasGroup g, float to, float duration, Ease ease = Ease.OutQuad, float delay = 0f, Action done = null)
        {
            float from = g.alpha;
            bool started = false;
            return Run(duration, t =>
            {
                if (!started) { from = g.alpha; started = true; }
                g.alpha = Mathf.LerpUnclamped(from, to, t);
            }, ease, delay, done, g);
        }

        public static TweenHandle Tint(Graphic g, Color to, float duration, Ease ease = Ease.OutQuad, float delay = 0f, Action done = null)
        {
            Color from = g.color;
            bool started = false;
            return Run(duration, t =>
            {
                if (!started) { from = g.color; started = true; }
                g.color = Color.LerpUnclamped(from, to, t);
            }, ease, delay, done, g);
        }

        public static TweenHandle Rotate(Transform tr, float toZ, float duration, Ease ease = Ease.OutCubic, float delay = 0f, Action done = null)
        {
            float from = tr.localEulerAngles.z;
            bool started = false;
            return Run(duration, t =>
            {
                if (!started) { from = tr.localEulerAngles.z; started = true; }
                tr.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(from, toZ, t));
            }, ease, delay, done, tr);
        }

        /// <summary>A quick squash and stretch, used when something is tapped or lands.</summary>
        public static TweenHandle Punch(Transform tr, float amount = 0.15f, float duration = 0.35f)
        {
            return Run(duration, t =>
            {
                float s = 1f + amount * Mathf.Sin(t * Mathf.PI) * (1f - t);
                tr.localScale = new Vector3(s, 2f - s, 1f);
            }, Ease.Linear, 0f, () => tr.localScale = Vector3.one, tr);
        }

        public static void KillAll(List<TweenHandle> list)
        {
            if (list == null) return;
            foreach (var h in list) h?.Kill();
            list.Clear();
        }

        public static float Evaluate(Ease ease, float t)
        {
            switch (ease)
            {
                case Ease.Linear: return t;
                case Ease.InQuad: return t * t;
                case Ease.OutQuad: return 1f - (1f - t) * (1f - t);
                case Ease.InOutQuad: return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
                case Ease.OutCubic: return 1f - Mathf.Pow(1f - t, 3f);
                case Ease.InOutCubic: return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
                case Ease.OutBack:
                {
                    const float c1 = 1.70158f, c3 = c1 + 1f;
                    return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                }
                case Ease.OutBackStrong:
                {
                    const float c1 = 3.0f, c3 = c1 + 1f;
                    return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                }
                case Ease.OutElastic:
                {
                    if (t <= 0f || t >= 1f) return t;
                    const float c4 = 2f * Mathf.PI / 3f;
                    return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
                }
                case Ease.OutBounce:
                {
                    const float n1 = 7.5625f, d1 = 2.75f;
                    if (t < 1f / d1) return n1 * t * t;
                    if (t < 2f / d1) { t -= 1.5f / d1; return n1 * t * t + 0.75f; }
                    if (t < 2.5f / d1) { t -= 2.25f / d1; return n1 * t * t + 0.9375f; }
                    t -= 2.625f / d1;
                    return n1 * t * t + 0.984375f;
                }
                case Ease.InOutSine: return -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;
                default: return t;
            }
        }
    }

    /// <summary>Gentle endless scale pulse (glowing tokens, call-to-action buttons).</summary>
    public class Pulse : MonoBehaviour
    {
        public float Amount = 0.06f;
        public float Speed = 2.2f;
        public float Phase;
        Vector3 baseScale = Vector3.one;

        void OnEnable() { baseScale = Vector3.one; }

        void Update()
        {
            float s = 1f + Amount * Mathf.Sin((Time.unscaledTime + Phase) * Speed * Mathf.PI);
            transform.localScale = baseScale * s;
        }

        void OnDisable() { transform.localScale = baseScale; }
    }

    /// <summary>Endless rotation.</summary>
    public class Spin : MonoBehaviour
    {
        public float DegreesPerSecond = -90f;

        void Update() { transform.Rotate(0, 0, DegreesPerSecond * Time.unscaledDeltaTime); }
    }

    /// <summary>Endless up and down float.</summary>
    public class Bob : MonoBehaviour
    {
        public float Height = 6f;
        public float Speed = 1.2f;
        public float Phase;
        RectTransform rt;
        Vector2 basePos;

        void Start() { rt = (RectTransform)transform; basePos = rt.anchoredPosition; }

        void Update()
        {
            if (rt == null) return;
            rt.anchoredPosition = basePos + new Vector2(0, Height * Mathf.Sin((Time.unscaledTime + Phase) * Speed * Mathf.PI));
        }
    }

    /// <summary>Endless alpha shimmer on a Graphic.</summary>
    public class Blink : MonoBehaviour
    {
        public float Min = 0.35f, Max = 1f, Speed = 1.6f;
        Graphic g;

        void Awake() { g = GetComponent<Graphic>(); }

        void Update()
        {
            if (g == null) return;
            var c = g.color;
            c.a = Mathf.Lerp(Min, Max, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Speed * Mathf.PI));
            g.color = c;
        }
    }
}
