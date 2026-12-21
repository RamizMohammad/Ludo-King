// 12 Rewards & store: daily login streak, lucky spin wheel and the cosmetic shop.
// All purchases use in-game coins; the server has no real-money purchases.
using System;
using System.Collections;
using System.Collections.Generic;
using Ludo.Engine;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public class StorePage : Page
    {
        RectTransform dailyArea, spinArea, shopArea;
        RectTransform wheel;
        Button spinButton;
        bool spinning;
        JToken daily;

        static readonly int[] DefaultPrizes = { 100, 250, 500, 1000, 2500, 5000 };

        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.AppBg);
            var f = Frame.Build(root, "Rewards & Store", () => App.I.Nav.Pop());
            var c = f.Content;
            dailyArea = UI.Column(c, 10, UI.Pad(0), TextAnchor.UpperLeft, "daily").GetComponent<RectTransform>();
            spinArea = UI.Column(c, 10, UI.Pad(0), TextAnchor.UpperLeft, "spin").GetComponent<RectTransform>();
            UI.SectionTitle(c, "Cosmetic Shop");
            shopArea = UI.Column(c, 12, UI.Pad(0), TextAnchor.UpperLeft, "shop").GetComponent<RectTransform>();
            Widgets.Spinner(shopArea);
            BuildDaily();
            BuildSpin(true);
        }

        public override void OnShown()
        {
            LoadDaily();
            LoadShop();
        }

        async void LoadDaily()
        {
            try
            {
                if (!Session.Online) await Session.SignIn();
                daily = await Api.Daily();
                if (!Alive) return;
                BuildDaily();
                BuildSpin((bool?)daily["spin_available"] ?? false);
            }
            catch (Exception e) { Debug.Log("Daily: " + e.Message); }
        }

        void BuildDaily()
        {
            UI.Clear(dailyArea);
            int day = (int?)daily?["day"] ?? 1;
            bool claimable = (bool?)daily?["claimable"] ?? false;
            var schedule = daily?["schedule"] as JArray;
            var card = UI.Card(dailyArea, 12, UI.Pad(16), 22);
            var head = UI.Row(card.transform, 8, UI.Pad(0), TextAnchor.MiddleLeft);
            var t = UI.Label(head.transform, "Daily Login Streak", Theme.Bold, 18, Theme.Navy);
            UI.Size(t, -1, -1, 1);
            UI.Pill(head.transform, daily == null ? "Offline" : claimable ? "Day " + day + " Ready" : "Day " + day + " Done",
                claimable ? Theme.YellowTint : Theme.SurfaceMid, claimable ? Theme.YellowDeep : Theme.Outline, 12, Theme.Bold, null, 26);
            var days = UI.Row(card.transform, 6, UI.Pad(0), TextAnchor.MiddleCenter, "days");
            days.childForceExpandWidth = true;
            for (int i = 1; i <= 7; i++)
            {
                int amount = schedule != null && schedule.Count >= i ? (int)schedule[i - 1] : new[] { 100, 200, 300, 400, 500, 750, 1000 }[i - 1];
                bool done = i < day || (i == day && !claimable && daily != null);
                bool today = i == day && claimable;
                var cell = UI.Column(days.transform, 2, UI.Pad(2, 2, 8, 8), TextAnchor.MiddleCenter, "day");
                UI.Size(cell, -1, 84, 1);
                var bg = UI.Box(cell.transform, today ? Theme.Yellow : done ? Theme.GreenTint : Theme.SurfaceLow, 14, "bg");
                UI.Fill(bg.rectTransform);
                UI.Ignore(bg);
                if (today) bg.gameObject.AddComponent<Pulse>().Amount = 0.04f;
                cell.childForceExpandWidth = false;
                var dl = UI.Label(cell.transform, "D" + i, Theme.Bold, 12, today ? Theme.Navy : Theme.Outline, TextAnchor.MiddleCenter);
                UI.Size(dl, 30, 16);
                if (done) UI.Icon(cell.transform, "check_circle", Theme.Green, 24);
                else
                {
                    var coin = UI.Img(cell.transform, Art.Coin, Color.white, "coin");
                    UI.Size(coin, 24, 24);
                }
                var al = UI.Label(cell.transform, Fmt.Short(amount), Theme.Bold, 12, Theme.Navy, TextAnchor.MiddleCenter);
                UI.Size(al, 40, 16);
            }
            if (claimable)
            {
                Button b = null;
                b = UI.Button3D(card.transform, "Claim Day " + day, Btn.Gold, () => Claim(b), "gift", 54, 18);
            }
        }

        async void Claim(Button b)
        {
            if (b != null) b.interactable = false;
            try
            {
                var res = await Api.ClaimDaily();
                Session.SetCoins((int?)res["coins"] ?? Session.Coins);
                if (b != null) Widgets.CoinBurst((RectTransform)b.transform, 12);
                Toast.Show("+" + Fmt.Num((int?)res["amount"] ?? 0) + " coins collected!", false, "gift");
                if (Alive) LoadDaily();
            }
            catch (Exception e)
            {
                if (b != null) b.interactable = true;
                Toast.Show(Api.Explain(e), true);
            }
        }

        void BuildSpin(bool available)
        {
            if (spinning) return;
            UI.Clear(spinArea);
            var card = UI.GradientCard(spinArea, Theme.Hex("#2A3470"), Theme.Navy, 12, UI.Pad(16), 24, "spin");
            card.childAlignment = TextAnchor.UpperCenter;
            var head = UI.Row(card.transform, 8, UI.Pad(0), TextAnchor.MiddleLeft);
            UI.Icon(head.transform, "spin", Theme.Yellow, 24);
            var t = UI.Label(head.transform, "Lucky Spin Wheel", Theme.Bold, 18, Color.white);
            UI.Size(t, -1, -1, 1);
            UI.Pill(head.transform, available ? "1 Free Spin!" : "Back tomorrow", available ? Theme.Yellow : new Color(1, 1, 1, 0.15f),
                available ? Theme.Navy : Color.white, 12, Theme.Bold, null, 26);

            var stage = UI.Node(card.transform, "stage");
            UI.Size(stage, -1, 270);
            var holder = UI.Node(stage, "wheel");
            UI.At(holder, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250, 250));
            wheel = holder;
            var w = UI.Img(holder, Art.Get("wheel"), Color.white, "wheel-image");
            UI.Fill(w.rectTransform);
            for (int i = 0; i < DefaultPrizes.Length; i++)
            {
                var label = UI.Node(holder, "prize");
                UI.At(label, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 30));
                float angle = -i * 60f;
                label.localRotation = Quaternion.Euler(0, 0, angle);
                label.anchoredPosition = (Vector2)(Quaternion.Euler(0, 0, angle) * new Vector3(0, 78, 0));
                var lt = UI.Label(label, Fmt.Short(DefaultPrizes[i]), Theme.Display, 26, Color.white, TextAnchor.MiddleCenter);
                UI.Fill(lt.rectTransform);
                UI.TextShadow(lt, new Color(0, 0, 0, 0.35f), 0, -2);
            }
            var hub = UI.Img(stage, Art.Get("wheel_hub"), Color.white, "hub");
            UI.At(hub.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
            var pointer = UI.Img(stage, Art.Get("wheel_pointer"), Color.white, "pointer");
            UI.At(pointer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 122), new Vector2(40, 46));

            spinButton = UI.Button3D(card.transform, available ? "Spin" : "Come back tomorrow", available ? Btn.Gold : Btn.Dark, DoSpin,
                available ? "play" : "timer", 54, 18);
            spinButton.interactable = available;
            if (!available) spinButton.GetComponent<PressFx>().enabled = false;
        }

        async void DoSpin()
        {
            if (spinning) return;
            spinning = true;
            spinButton.interactable = false;
            try
            {
                var res = await Api.Spin();
                int index = (int?)res["index"] ?? 0;
                int amount = (int?)res["amount"] ?? 0;
                int coins = (int?)res["coins"] ?? Session.Coins;
                if (!Alive) return;
                var runner = Root.GetComponent<GameRunner>();
                if (runner == null) runner = Root.gameObject.AddComponent<GameRunner>();
                runner.StartCoroutine(SpinTo(index, amount, coins));
            }
            catch (Exception e)
            {
                spinning = false;
                if (Alive && spinButton != null) spinButton.interactable = true;
                Toast.Show(Api.Explain(e), true);
            }
        }

        IEnumerator SpinTo(int index, int amount, int coins)
        {
            // Segment i is centred at -i*60 degrees; land it under the pointer at the top.
            float start = wheel.localEulerAngles.z;
            float target = 360f * 6 + index * 60f + UnityEngine.Random.Range(-20f, 20f);
            float dur = 4.2f;
            float lastTick = start;
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                float k = Tween.Evaluate(Ease.OutCubic, e / dur);
                float z = Mathf.Lerp(start, target, k);
                wheel.localRotation = Quaternion.Euler(0, 0, z);
                if (z - lastTick >= 30f)
                {
                    lastTick = z;
                    AudioFx.Play(Sfx.Tick, 0.5f);
                }
                yield return null;
            }
            wheel.localRotation = Quaternion.Euler(0, 0, target);
            AudioFx.Play(Sfx.Win, 0.8f);
            Session.SetCoins(coins);
            Widgets.CoinBurst(wheel, 14);
            spinning = false;
            var m = Modal.Show("You won " + Fmt.Num(amount) + " coins!", "spin", Theme.Yellow);
            var coinImg = UI.Img(m.Body.transform, Art.Coin, Color.white, "coin");
            UI.Size(coinImg, -1, 90);
            coinImg.gameObject.AddComponent<Bob>().Height = 4;
            m.Message("Your next free spin is ready tomorrow.");
            m.AddButton("Collect", Btn.Gold, null, "check");
            if (Alive) BuildSpin(false);
        }

        // ------------------------------------------------------------- shop

        async void LoadShop()
        {
            try
            {
                if (!Session.Online) await Session.SignIn();
                var items = await Api.StoreItems() as JArray;
                if (!Alive) return;
                DrawShop(items);
            }
            catch (Exception e)
            {
                if (!Alive) return;
                UI.Clear(shopArea);
                Widgets.ErrorState(shopArea, Api.Explain(e), LoadShop);
            }
        }

        void DrawShop(JArray items)
        {
            UI.Clear(shopArea);
            if (items == null) return;
            string[] slots = { "dice", "tokens", "board", "frame" };
            string[] titles = { "Dice Skins", "Tokens", "Boards", "Avatar Frames" };
            for (int s = 0; s < slots.Length; s++)
            {
                var list = new List<JToken>();
                foreach (var it in items) if ((string)it["slot"] == slots[s]) list.Add(it);
                if (list.Count == 0) continue;
                var head = UI.Label(shopArea, titles[s], Theme.Bold, 16, Theme.OnSurfaceVariant);
                UI.Size(head, -1, 24);
                HorizontalLayoutGroup row = null;
                for (int i = 0; i < list.Count; i++)
                {
                    if (i % 2 == 0)
                    {
                        row = UI.Row(shopArea, 12, UI.Pad(0), TextAnchor.UpperLeft);
                        row.childForceExpandWidth = true;
                    }
                    Item(row.transform, list[i]);
                }
                if (list.Count % 2 == 1)
                {
                    var pad = UI.Node(row.transform, "pad");
                    UI.Size(pad, -1, 10, 1);
                }
            }
            var note = UI.Label(shopArea, "Items are bought with coins you win in matches and rewards.", Theme.Semi, 13, Theme.Outline, TextAnchor.MiddleCenter);
            UI.Size(note, -1, 36);
        }

        void Item(Transform parent, JToken it)
        {
            string id = (string)it["id"];
            string slot = (string)it["slot"];
            int price = (int?)it["price"] ?? 0;
            bool owned = (bool?)it["owned"] ?? false;
            bool equipped = (bool?)it["equipped"] ?? false;
            var card = UI.Card(parent, 6, UI.Pad(12), 20, Color.white, "item", true);
            UI.Size(card, -1, 238, 1);
            if (equipped) UI.Outline(card.transform, Theme.Green, 20, 2.5f);
            card.childAlignment = TextAnchor.UpperCenter;
            var preview = UI.Box(card.transform, Theme.SurfaceLow, 16, "preview");
            UI.Size(preview, -1, 104);
            Preview(preview.rectTransform, slot, id);
            var name = UI.Label(card.transform, (string)it["name"], Theme.Bold, 15, Theme.Navy, TextAnchor.MiddleCenter);
            UI.Fit(name, 10);
            UI.Size(name, -1, 20);
            var desc = UI.Label(card.transform, (string)it["description"], Theme.Semi, 12, Theme.Outline, TextAnchor.MiddleCenter);
            UI.Fit(desc, 9);
            UI.Size(desc, -1, 18);
            if (equipped)
            {
                var p = UI.Pill(card.transform, "Equipped", Theme.GreenTint, Theme.GreenDeep, 13, Theme.Bold, "check", 40);
                p.GetComponent<LayoutElement>().preferredHeight = 40;
            }
            else if (owned)
            {
                UI.Button3D(card.transform, "Equip", Btn.Success, () => Equip(id), null, 44, 15);
            }
            else
            {
                Button b = null;
                b = UI.Button3D(card.transform, Fmt.Num(price), Session.Coins >= price ? Btn.Gold : Btn.Light, () => Buy(id, price, (string)it["name"], b), null, 44, 15);
                var row = b.GetComponentInChildren<HorizontalLayoutGroup>();
                if (row != null)
                {
                    var coin = UI.Img(row.transform, Art.Coin, Color.white, "coin");
                    UI.Size(coin, 20, 20);
                    coin.transform.SetAsFirstSibling();
                }
            }
        }

        static void Preview(RectTransform box, string slot, string id)
        {
            switch (slot)
            {
                case "dice":
                {
                    var a = UI.Img(box, Art.Dice(id, 6), Color.white, "d1");
                    UI.At(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-24, 4), new Vector2(66, 66));
                    a.transform.localRotation = Quaternion.Euler(0, 0, 12);
                    var b = UI.Img(box, Art.Dice(id, 5), Color.white, "d2");
                    UI.At(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(26, -4), new Vector2(56, 56));
                    b.transform.localRotation = Quaternion.Euler(0, 0, -14);
                    break;
                }
                case "tokens":
                {
                    PlayerColor[] cs = { PlayerColor.Red, PlayerColor.Green, PlayerColor.Yellow, PlayerColor.Blue };
                    for (int i = 0; i < 4; i++)
                    {
                        var t = UI.Img(box, Art.Token(id, cs[i]), Color.white, "t");
                        UI.At(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-48 + i * 32, i % 2 == 0 ? 4 : -6), new Vector2(46, 58));
                    }
                    break;
                }
                case "board":
                {
                    var b = UI.Img(box, Art.Board(id), Color.white, "board");
                    UI.At(b.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92, 92));
                    b.transform.localRotation = Quaternion.Euler(0, 0, -6);
                    break;
                }
                default:
                {
                    var av = UI.Avatar(box, Session.Name, Session.Color, 64, id);
                    UI.At(av, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
                    break;
                }
            }
        }

        void Buy(string id, int price, string name, Button b)
        {
            if (Session.Coins < price)
            {
                Toast.Show("You need " + Fmt.Num(price - Session.Coins) + " more coins. Win matches or spin the wheel!", true, "wallet");
                return;
            }
            Modal.Confirm("Buy " + name + "?", "This costs " + Fmt.Num(price) + " coins. You have " + Fmt.Num(Session.Coins) + ".", "Buy", async () =>
            {
                try
                {
                    Session.SetUser(await Api.Buy(id));
                    AudioFx.Play(Sfx.Coin);
                    Toast.Show(name + " is yours!", false, "check_circle");
                    if (Alive) LoadShop();
                }
                catch (Exception e) { Toast.Show(Api.Explain(e), true); }
            }, "Cancel", Btn.Gold, "wallet", Theme.Yellow);
        }

        async void Equip(string id)
        {
            try
            {
                Session.SetUser(await Api.Equip(id));
                AudioFx.Play(Sfx.Pop);
                if (Alive) LoadShop();
            }
            catch (Exception e) { Toast.Show(Api.Explain(e), true); }
        }
    }
}
