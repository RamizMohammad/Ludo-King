// 06 Dice rolling: one die that travels to the player whose turn it is, tumbles when rolled
// and glows when it can be tapped.
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public class DiceView : MonoBehaviour
    {
        public Action Tapped;

        RectTransform rt, body, glowRt;
        Image face, glow;
        string skin = "dice_classic";
        int value = 6;
        bool canTap;
        bool spinning;
        Coroutine travel;

        public RectTransform Rect => rt;
        public bool Rolling { get; private set; }

        public static DiceView Create(RectTransform parent, string skin, float size = 64)
        {
            var holder = UI.Node(parent, "dice");
            holder.sizeDelta = new Vector2(size, size);
            var view = holder.gameObject.AddComponent<DiceView>();
            view.skin = skin;
            view.rt = holder;
            view.glow = UI.Img(holder, Art.Get("glow"), Theme.A(Theme.Yellow, 0.9f), "glow");
            view.glowRt = view.glow.rectTransform;
            UI.At(view.glowRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 2.2f, size * 2.2f));
            view.glow.enabled = false;
            view.body = UI.Node(holder, "body");
            UI.Fill(view.body);
            view.face = UI.Img(view.body, Art.Dice(skin, 6), Color.white, "face", true);
            UI.Fill(view.face.rectTransform);
            var btn = view.face.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
            btn.onClick.AddListener(view.OnTap);
            return view;
        }

        void OnTap()
        {
            if (!canTap || Rolling) return;
            Tween.Punch(body, 0.15f, 0.25f);
            Tapped?.Invoke();
        }

        public void SetSkin(string s)
        {
            skin = s;
            face.sprite = Art.Dice(skin, value);
        }

        public void SetTappable(bool on)
        {
            canTap = on;
            glow.enabled = on;
            if (!on && !Rolling && !spinning) body.localScale = Vector3.one;
        }

        public void Show(int v)
        {
            value = Mathf.Clamp(v <= 0 ? value : v, 1, 6);
            face.sprite = Art.Dice(skin, value);
        }

        /// <summary>Moves the die over a target (a player's dice slot).</summary>
        public void MoveTo(RectTransform target, bool instant = false)
        {
            if (target == null) return;
            if (travel != null) StopCoroutine(travel);
            if (instant || !gameObject.activeInHierarchy)
            {
                rt.position = target.position;
                return;
            }
            travel = StartCoroutine(Travel(target));
        }

        IEnumerator Travel(RectTransform target)
        {
            Vector3 start = rt.position;
            float dur = 0.35f;
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                float k = Tween.Evaluate(Ease.OutCubic, e / dur);
                rt.position = Vector3.Lerp(start, target.position, k);
                body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI) * 40f);
                yield return null;
            }
            rt.position = target.position;
            body.localRotation = Quaternion.identity;
            travel = null;
        }

        /// <summary>Starts tumbling right away (online: while waiting for the server's number).</summary>
        public void StartSpin()
        {
            if (spinning) return;
            spinning = true;
            StartCoroutine(SpinLoop());
        }

        public void StopSpin() { spinning = false; }

        IEnumerator SpinLoop()
        {
            float swap = 0;
            float timeout = 4f;
            AudioFx.Play(Sfx.Dice, 0.7f);
            while (spinning && timeout > 0)
            {
                timeout -= Time.unscaledDeltaTime;
                swap -= Time.unscaledDeltaTime;
                if (swap <= 0)
                {
                    swap = 0.07f;
                    face.sprite = Art.Dice(skin, UnityEngine.Random.Range(1, 7));
                }
                body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 22f) * 18f);
                body.localScale = Vector3.one * (1.1f + Mathf.Sin(Time.unscaledTime * 30f) * 0.05f);
                yield return null;
            }
            spinning = false;
            body.localRotation = Quaternion.identity;
            body.localScale = Vector3.one;
            face.sprite = Art.Dice(skin, value);
        }

        /// <summary>The full roll: tumble, then land on the number.</summary>
        public IEnumerator Roll(int result, bool quick)
        {
            Rolling = true;
            bool wasSpinning = spinning;
            spinning = false;
            glow.enabled = false;
            if (!wasSpinning) AudioFx.Play(Sfx.Dice);
            float dur = quick || wasSpinning ? 0.3f : 0.6f;
            float swap = 0;
            float spin = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                float k = e / dur;
                swap -= Time.unscaledDeltaTime;
                if (swap <= 0)
                {
                    swap = Mathf.Lerp(0.05f, 0.12f, k);
                    face.sprite = Art.Dice(skin, UnityEngine.Random.Range(1, 7));
                }
                body.localRotation = Quaternion.Euler(0, 0, spin * (1f - k) * 540f * k);
                float hop = Mathf.Sin(k * Mathf.PI);
                body.localScale = Vector3.one * (1f + hop * 0.35f);
                body.anchoredPosition = new Vector2(0, hop * 18f);
                yield return null;
            }
            body.localRotation = Quaternion.identity;
            body.localScale = Vector3.one;
            body.anchoredPosition = Vector2.zero;
            Show(result);
            Tween.Punch(body, 0.25f, 0.35f);
            if (result == 6)
            {
                AudioFx.Play(Sfx.Six);
                glow.enabled = true;
                glow.color = Theme.A(Theme.Yellow, 1f);
                Tween.Run(0.6f, t =>
                {
                    glowRt.localScale = Vector3.one * (0.6f + t * 0.8f);
                    glow.color = Theme.A(Theme.Yellow, 1f - t);
                }, Ease.OutCubic, 0, () =>
                {
                    glowRt.localScale = Vector3.one;
                    glow.color = Theme.A(Theme.Yellow, 0.9f);
                    glow.enabled = canTap;
                }, glow);
            }
            yield return new WaitForSecondsRealtime(0.18f);
            Rolling = false;
        }

        void Update()
        {
            if (canTap && !Rolling && !spinning)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.06f;
                body.localScale = Vector3.one * s;
                glowRt.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * 30f);
            }
        }
    }
}
