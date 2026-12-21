// 11 Leaderboard: global or friends, weekly / monthly / all time, podium for the top three.
using System;
using Ludo.Engine;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public class LeaderboardPage : Page
    {
        string scope = "global", period = "weekly";
        RectTransform listArea, pinned;
        int loadId;

        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.AppBg);
            var f = Frame.Build(root, "Leaderboard", null, 3, false);
            UI.Pill(f.HeaderRow.transform, "SEASON 1", Theme.YellowTint, Theme.YellowDeep, 12, Theme.Bold, "trophy", 30);
            var c = f.Content;
            UI.Segments(c, new[] { "Global", "Friends" }, scope == "global" ? 0 : 1, i => { scope = i == 0 ? "global" : "friends"; Load(); }, 46);
            UI.Segments(c, new[] { "Weekly", "Monthly", "All Time" }, period == "weekly" ? 0 : period == "monthly" ? 1 : 2,
                i => { period = i == 0 ? "weekly" : i == 1 ? "monthly" : "all"; Load(); }, 42, Theme.NavySoft);
            listArea = UI.Column(c, 10, UI.Pad(0), TextAnchor.UpperLeft, "list").GetComponent<RectTransform>();

            pinned = UI.Node(root, "me");
            pinned.anchorMin = new Vector2(0, 0);
            pinned.anchorMax = new Vector2(1, 0);
            pinned.pivot = new Vector2(0.5f, 0);
            pinned.sizeDelta = new Vector2(-24, 64);
            pinned.anchoredPosition = new Vector2(0, Frame.TabHeight + 8);
            pinned.gameObject.SetActive(false);
        }

        public override void OnShown() { Load(); }

        async void Load()
        {
            int id = ++loadId;
            UI.Clear(listArea);
            Widgets.Spinner(listArea);
            try
            {
                if (!Session.Online) await Session.SignIn();
                var res = await Api.Leaderboard(scope, period);
                if (!Alive || id != loadId) return;
                Draw(res);
            }
            catch (Exception e)
            {
                if (!Alive || id != loadId) return;
                UI.Clear(listArea);
                Widgets.ErrorState(listArea, Api.Explain(e), Load);
            }
        }

        void Draw(JToken res)
        {
            UI.Clear(listArea);
            var entries = res["entries"] as JArray ?? new JArray();
            if (entries.Count == 0)
            {
                Widgets.Empty(listArea, "leaderboard", scope == "friends"
                    ? "No ranked matches among your friends yet."
                    : "No ranked matches yet. Win an online match to top the board!");
            }
            else
            {
                Podium(entries);
                for (int i = 3; i < entries.Count; i++) Row(listArea, entries[i], false);
            }
            var me = res["me"];
            UI.Clear(pinned);
            if (me != null && me.Type == JTokenType.Object && ((int?)me["rank"] ?? 0) > 3)
            {
                pinned.gameObject.SetActive(true);
                Row(pinned, me, true);
                var first = (RectTransform)pinned.GetChild(0);
                UI.Fill(first);
                UI.Gap(listArea, 70);
            }
            else pinned.gameObject.SetActive(false);
        }

        void Podium(JArray entries)
        {
            var row = UI.Row(listArea, 8, UI.Pad(0, 0, 10, 0), TextAnchor.LowerCenter, "podium");
            row.childForceExpandWidth = true;
            UI.Size(row, -1, 236);
            int[] order = { 1, 0, 2 };
            float[] heights = { 92, 120, 74 };
            Color[] colors = { Theme.Hex("#B8C2E0"), Theme.Yellow, Theme.Hex("#E9A36B") };
            for (int k = 0; k < 3; k++)
            {
                int idx = order[k];
                var col = UI.Column(row.transform, 6, UI.Pad(0), TextAnchor.LowerCenter, "place");
                UI.Size(col, -1, -1, 1);
                col.childForceExpandWidth = false;
                if (idx >= entries.Count)
                {
                    UI.Spacer(col.transform);
                    continue;
                }
                var e = entries[idx];
                if (idx == 0)
                {
                    var crown = UI.Icon(col.transform, "crown", Theme.Yellow, 30);
                    crown.gameObject.AddComponent<Bob>().Height = 3;
                }
                var av = UI.Avatar(col.transform, (string)e["name"], Rules.ParseColor((string)e["avatar_color"]), idx == 0 ? 72 : 58, null, (int?)e["level"] ?? 0);
                var n = UI.Label(col.transform, (string)e["name"], Theme.Bold, 14, Theme.Navy, TextAnchor.MiddleCenter);
                UI.Size(n, 100, 18);
                UI.Fit(n, 9);
                var p = UI.Label(col.transform, Fmt.Num((int?)e["points"] ?? 0) + " pts", Theme.Semi, 12, Theme.Outline, TextAnchor.MiddleCenter);
                UI.Size(p, 100, 16);
                var block = UI.Box(col.transform, colors[k], 16, "block");
                UI.Size(block, 96, heights[k]);
                var rank = UI.Label(block.transform, "#" + (idx + 1), Theme.Display, idx == 0 ? 36 : 28, idx == 0 ? Theme.Navy : Color.white, TextAnchor.MiddleCenter);
                UI.Fill(rank.rectTransform);
                UI.TextShadow(rank, new Color(0, 0, 0, 0.15f), 0, -2);
                var cg = col.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0;
                Tween.Fade(cg, 1, 0.3f, Ease.OutQuad, 0.1f * k);
            }
        }

        static void Row(Transform parent, JToken e, bool me)
        {
            var card = UI.Card(parent, 0, UI.Pad(12, 14, 10, 10), 18, me ? Theme.BlueTint : Color.white, "row", true);
            if (me) UI.Outline(card.transform, Theme.Blue, 18, 2);
            var row = UI.Row(card.transform, 12, UI.Pad(0), TextAnchor.MiddleLeft);
            var r = UI.Label(row.transform, ((int?)e["rank"] ?? 0).ToString(), Theme.Display, 22, Theme.Outline, TextAnchor.MiddleCenter);
            UI.Size(r, 36, 36);
            UI.Avatar(row.transform, (string)e["name"], Rules.ParseColor((string)e["avatar_color"]), 42);
            var col = UI.Column(row.transform, 2, UI.Pad(0), TextAnchor.MiddleLeft);
            UI.Size(col, -1, -1, 1);
            var n = UI.Label(col.transform, (string)e["name"] + (me ? " (You)" : ""), Theme.Bold, 15, Theme.Navy);
            UI.Fit(n, 10);
            UI.Size(n, -1, 20);
            float rate = (float?)e["win_rate"] ?? 0;
            UI.Label(col.transform, Fmt.Num((int?)e["wins"] ?? 0) + " Wins • " + rate.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "% Rate",
                Theme.Semi, 12, Theme.Outline);
            var pts = UI.Label(row.transform, Fmt.Num((int?)e["points"] ?? 0), Theme.Mono, 16, Theme.Navy, TextAnchor.MiddleRight);
            pts.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        public override bool OnBack()
        {
            Widgets.OpenTab(0);
            return true;
        }
    }
}
