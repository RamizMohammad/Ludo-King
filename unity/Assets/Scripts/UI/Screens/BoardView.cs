// The board and its tokens. Tokens are laid out every frame from their logical square plus any
// running animation, so stacking, rotation and hops stay consistent on every screen size.
using System;
using System.Collections;
using System.Collections.Generic;
using Ludo.Engine;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public class BoardView : MonoBehaviour
    {
        sealed class TokenVis
        {
            public int Seat, Index;
            public PlayerColor Color;
            public int Progress = Rules.Base; // logical square
            public Vector2 Pos;               // displayed position in cell units
            public float Lift;                // hop height in cells
            public float Scale = 1f;
            public bool Animating;
            public bool Highlight;
            public RectTransform Rt;
            public Image Img;
            public RectTransform Ring;
            public Image RingImg;
            public Vector2 StackOffset;
            public float StackScale = 1f;
        }

        public Action<int, int> TokenTapped; // seat, token

        RectTransform rotor, ringLayer, tokenLayer, shake;
        Image boardImage;
        readonly List<TokenVis> tokens = new List<TokenVis>();
        int turns;
        string tokenSkin = "tokens_classic";
        float counterRotation;

        public RectTransform Rotor => rotor;

        public static BoardView Create(RectTransform parent, string boardSkin)
        {
            var holder = UI.Node(parent, "board-holder");
            var fitter = holder.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1f;
            var view = holder.gameObject.AddComponent<BoardView>();
            view.Build(holder, boardSkin);
            return view;
        }

        void Build(RectTransform holder, string boardSkin)
        {
            shake = UI.Fill(UI.Node(holder, "shake"));
            bool night = Art.Skin(boardSkin, "board", "classic") == "night";
            bool gold = Art.Skin(boardSkin, "board", "classic") == "golden_palace";
            var glow = UI.Img(shake, Art.Get("glow"), Theme.A(gold ? Theme.Yellow : Theme.Blue, 0.35f), "glow");
            UI.Fill(glow.rectTransform, -70, -70, -70, -70);
            glow.preserveAspect = false;
            UI.ShadowFor(shake, 30, 16, -10, 0.5f);
            var bezel = UI.Box(shake, gold ? Theme.Hex("#C8962B") : night ? Theme.Hex("#0B0F22") : Theme.Hex("#E4E8F7"), 30, "bezel");
            UI.Fill(bezel.rectTransform, -8, -8, -8, -8);
            var lip = UI.Box(bezel.transform, Color.white, 30, "lip");
            UI.Fill(lip.rectTransform, 0, 0, 0, 0);
            lip.color = gold ? Theme.Hex("#F5D57A") : night ? Theme.Hex("#2A3364") : Color.white;
            UI.Fill(lip.rectTransform, 2, 2, 2, 6);

            rotor = UI.Fill(UI.Node(shake, "rotor"));
            boardImage = UI.Img(rotor, Art.Board(boardSkin), Color.white, "board");
            boardImage.preserveAspect = false;
            UI.Fill(boardImage.rectTransform);
            ringLayer = UI.Fill(UI.Node(rotor, "rings"));
            tokenLayer = UI.Fill(UI.Node(rotor, "tokens"));
        }

        /// <summary>Creates the tokens for a match and turns the board so viewColor sits bottom-left.</summary>
        public void Setup(MatchSnapshot s, string skin)
        {
            tokenSkin = skin;
            turns = BoardGeometry.TurnsToBottomLeft(s.ViewColor);
            counterRotation = turns * 90f;
            rotor.localRotation = Quaternion.Euler(0, 0, -counterRotation);
            UI.Clear(tokenLayer);
            UI.Clear(ringLayer);
            tokens.Clear();
            foreach (var seat in s.Seats)
            {
                for (int i = 0; i < seat.Tokens.Length; i++)
                {
                    var tv = new TokenVis { Seat = seat.Seat, Index = i, Color = seat.Color, Progress = seat.Tokens[i] };
                    tv.Pos = BoardGeometry.TokenPoint(seat.Color, tv.Progress, i);

                    var ring = UI.Img(ringLayer, Art.Get("glow_ring"), Color.white, "ring");
                    tv.Ring = ring.rectTransform;
                    tv.RingImg = ring;
                    ring.preserveAspect = false;
                    ring.enabled = false;

                    var img = UI.Img(tokenLayer, Art.Token(skin, seat.Color), Color.white, "token-" + seat.Seat + "-" + i, true);
                    img.preserveAspect = true;
                    img.alphaHitTestMinimumThreshold = 0f;
                    tv.Img = img;
                    tv.Rt = img.rectTransform;
                    tv.Rt.anchorMin = tv.Rt.anchorMax = new Vector2(0.5f, 0.5f);
                    tv.Rt.pivot = new Vector2(0.5f, 0.175f);
                    tv.Rt.localRotation = Quaternion.Euler(0, 0, counterRotation);
                    var captured = tv;
                    var btn = img.gameObject.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    var nav = btn.navigation;
                    nav.mode = Navigation.Mode.None;
                    btn.navigation = nav;
                    btn.onClick.AddListener(() => OnTap(captured));
                    tokens.Add(tv);
                }
            }
            Restack();
        }

        public int Turns => turns;

        void OnTap(TokenVis tv)
        {
            if (tv.Highlight)
            {
                TokenTapped?.Invoke(tv.Seat, tv.Index);
                return;
            }
            // Tapped a token stacked on a square where a movable token of the same seat sits.
            int key = BoardGeometry.SquareKey(tv.Color, tv.Progress, tv.Index);
            foreach (var o in tokens)
            {
                if (o.Highlight && o.Seat == tv.Seat && BoardGeometry.SquareKey(o.Color, o.Progress, o.Index) == key)
                {
                    TokenTapped?.Invoke(o.Seat, o.Index);
                    return;
                }
            }
        }

        TokenVis Find(int seat, int index)
        {
            foreach (var t in tokens) if (t.Seat == seat && t.Index == index) return t;
            return null;
        }

        /// <summary>Snaps every token to the snapshot (after animations, or when joining a running match).</summary>
        public void Sync(MatchSnapshot s)
        {
            foreach (var seat in s.Seats)
            {
                for (int i = 0; i < seat.Tokens.Length; i++)
                {
                    var tv = Find(seat.Seat, i);
                    if (tv == null) continue;
                    if (tv.Progress != seat.Tokens[i] && !tv.Animating)
                    {
                        tv.Progress = seat.Tokens[i];
                        tv.Pos = BoardGeometry.TokenPoint(tv.Color, tv.Progress, i);
                    }
                }
            }
            Restack();
        }

        public void SetHighlights(int seat, IList<int> moves)
        {
            foreach (var t in tokens)
            {
                bool on = t.Seat == seat && moves != null && moves.Contains(t.Index);
                t.Highlight = on;
                t.RingImg.enabled = on;
                t.RingImg.color = Theme.Main(t.Color);
            }
            Restack();
        }

        public void ClearHighlights() => SetHighlights(-1, null);

        /// <summary>Works out offsets for tokens sharing a square.</summary>
        void Restack()
        {
            var groups = new Dictionary<int, List<TokenVis>>();
            foreach (var t in tokens)
            {
                t.StackOffset = Vector2.zero;
                t.StackScale = 1f;
                if (t.Animating || t.Progress == Rules.Base) continue;
                int key = BoardGeometry.SquareKey(t.Color, t.Progress, t.Index);
                if (t.Progress == Rules.Finish) continue;
                List<TokenVis> list;
                if (!groups.TryGetValue(key, out list)) groups[key] = list = new List<TokenVis>();
                list.Add(t);
            }
            foreach (var list in groups.Values)
            {
                if (list.Count < 2) continue;
                float scale = list.Count == 2 ? 0.82f : 0.7f;
                for (int i = 0; i < list.Count; i++)
                {
                    float a = (i / (float)list.Count) * Mathf.PI * 2f + Mathf.PI * 0.25f;
                    float r = list.Count == 2 ? 0.2f : 0.24f;
                    // offsets are in screen orientation (cells, y up)
                    list[i].StackOffset = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                    list[i].StackScale = scale;
                }
            }
            foreach (var t in tokens)
            {
                if (t.Progress == Rules.Finish && !t.Animating) t.StackScale = 0.62f;
            }
        }

        static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        void Update()
        {
            if (rotor == null) return;
            float size = rotor.rect.width;
            if (size <= 1) return;
            float cell = size / BoardGeometry.Size;
            float t = Time.unscaledTime;
            foreach (var tv in tokens)
            {
                // board point (cell units, y down) -> rotor-local units (y up)
                var basePos = new Vector2((tv.Pos.x / BoardGeometry.Size - 0.5f) * size, (0.5f - tv.Pos.y / BoardGeometry.Size) * size);
                basePos += RotateUnits(tv.StackOffset * cell);
                float bob = tv.Highlight ? Mathf.Abs(Mathf.Sin(t * 5f + tv.Index)) * 0.18f : 0f;
                // lifts and the seat offset are "up the screen", so turn them into board space
                tv.Rt.anchoredPosition = basePos + RotateUnits(new Vector2(0, (tv.Lift + bob - 0.12f) * cell));
                float sc = tv.Scale * tv.StackScale;
                tv.Rt.sizeDelta = new Vector2(1.12f * cell, 1.4f * cell) * sc;
                if (tv.RingImg.enabled)
                {
                    float pulse = 1f + 0.12f * Mathf.Sin(t * 6f);
                    tv.Ring.anchoredPosition = basePos;
                    tv.Ring.sizeDelta = new Vector2(1.35f * cell, 1.35f * cell) * pulse * sc;
                }
            }
            SortByDepth();
        }

        /// <summary>A vector given in screen orientation, expressed in the rotated board's space.</summary>
        Vector2 RotateUnits(Vector2 screen) => Rotate(screen, counterRotation);

        readonly List<TokenVis> order = new List<TokenVis>();

        void SortByDepth()
        {
            order.Clear();
            order.AddRange(tokens);
            // Lower on screen draws later. Screen y = board y rotated back.
            order.Sort((a, b) =>
            {
                if (a.Animating != b.Animating) return a.Animating ? 1 : -1;
                float ya = ScreenY(a), yb = ScreenY(b);
                return yb.CompareTo(ya);
            });
            for (int i = 0; i < order.Count; i++)
                if (order[i].Rt.GetSiblingIndex() != i) order[i].Rt.SetSiblingIndex(i);
        }

        float ScreenY(TokenVis t)
        {
            var v = Rotate(new Vector2(t.Pos.x - 7.5f, 7.5f - t.Pos.y), -counterRotation);
            return v.y;
        }

        // ------------------------------------------------------------ animations

        public IEnumerator AnimateMove(int seat, int token, int from, int to, List<Capture> captured, bool reachedHome)
        {
            var tv = Find(seat, token);
            if (tv == null) yield break;
            tv.Animating = true;
            Restack();
            var path = BoardGeometry.Path(tv.Color, from, to, token);
            if (from == Rules.Base)
            {
                // pop out of the yard onto the start square
                var start = tv.Pos;
                var end = path[path.Count - 1];
                AudioFx.Play(Sfx.Pop);
                float dur = 0.32f;
                for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
                {
                    float k = Tween.Evaluate(Ease.OutCubic, e / dur);
                    tv.Pos = Vector2.Lerp(start, end, k);
                    tv.Lift = Mathf.Sin(k * Mathf.PI) * 1.2f;
                    tv.Scale = 1f + Mathf.Sin(k * Mathf.PI) * 0.25f;
                    yield return null;
                }
            }
            else
            {
                Vector2 prev = tv.Pos;
                for (int i = 0; i < path.Count; i++)
                {
                    var next = path[i];
                    float dur = 0.13f;
                    for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
                    {
                        float k = e / dur;
                        tv.Pos = Vector2.Lerp(prev, next, Tween.Evaluate(Ease.InOutQuad, k));
                        tv.Lift = Mathf.Sin(k * Mathf.PI) * 0.55f;
                        tv.Scale = 1f + Mathf.Sin(k * Mathf.PI) * 0.12f;
                        yield return null;
                    }
                    tv.Pos = next;
                    tv.Lift = 0;
                    prev = next;
                    AudioFx.Play(Sfx.Hop, 0.8f, 0.9f + i * 0.04f);
                }
            }
            tv.Pos = BoardGeometry.TokenPoint(tv.Color, to, token);
            tv.Lift = 0;
            tv.Scale = 1;
            tv.Progress = to;
            // landing squash
            Tween.Punch(tv.Rt, 0.18f, 0.3f);

            if (captured != null && captured.Count > 0)
            {
                AudioFx.Play(Sfx.Capture);
                AudioFx.Vibrate();
                Widgets.Sparkle(tv.Rt, Theme.Main(tv.Color), 12, 70);
                StartCoroutine(Shake(0.3f, 9f));
                foreach (var c in captured)
                {
                    var victim = Find(c.Seat, c.Token);
                    if (victim != null) StartCoroutine(FlyHome(victim));
                }
                yield return new WaitForSecondsRealtime(0.55f);
            }
            if (reachedHome)
            {
                AudioFx.Play(Sfx.Home);
                Widgets.Sparkle(tv.Rt, Theme.Yellow, 14, 80);
                yield return new WaitForSecondsRealtime(0.3f);
            }
            tv.Animating = false;
            Restack();
        }

        IEnumerator FlyHome(TokenVis v)
        {
            v.Animating = true;
            var start = v.Pos;
            var end = BoardGeometry.TokenPoint(v.Color, Rules.Base, v.Index);
            float dur = 0.5f;
            var rt = v.Rt;
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                float k = Tween.Evaluate(Ease.InOutCubic, e / dur);
                v.Pos = Vector2.Lerp(start, end, k);
                v.Lift = Mathf.Sin(k * Mathf.PI) * 2.5f;
                rt.localRotation = Quaternion.Euler(0, 0, counterRotation + k * 360f);
                yield return null;
            }
            rt.localRotation = Quaternion.Euler(0, 0, counterRotation);
            v.Pos = end;
            v.Lift = 0;
            v.Progress = Rules.Base;
            v.Animating = false;
            Tween.Punch(rt, 0.2f, 0.3f);
            Restack();
        }

        IEnumerator Shake(float duration, float strength)
        {
            for (float e = 0; e < duration; e += Time.unscaledDeltaTime)
            {
                float k = 1f - e / duration;
                shake.anchoredPosition = new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)) * strength * k;
                yield return null;
            }
            shake.anchoredPosition = Vector2.zero;
        }

        /// <summary>World position of a board point (cell units), for effects.</summary>
        public Vector3 WorldOf(Vector2 cellPoint)
        {
            float size = rotor.rect.width;
            var local = new Vector3((cellPoint.x / BoardGeometry.Size - 0.5f) * size, (0.5f - cellPoint.y / BoardGeometry.Size) * size, 0);
            return rotor.TransformPoint(local);
        }
    }
}
