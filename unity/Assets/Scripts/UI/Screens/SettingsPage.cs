// Settings: sound, vibration, server address, how to play, about.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public class SettingsPage : Page
    {
        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.AppBg);
            var f = Frame.Build(root, "Settings", () => App.I.Nav.Pop(), -1, false);
            var c = f.Content;

            UI.SectionTitle(c, "Sound & Feel");
            var sound = UI.Card(c, 4, UI.Pad(16, 16, 8, 8), 20);
            Toggle(sound.transform, "music", "Game Music", "Plays Assets/Resources/Audio/music if you add one", Prefs.Music, v => Prefs.Music = v);
            Toggle(sound.transform, "volume_on", "Dice & Token Sounds", null, Prefs.Sound, v => Prefs.Sound = v);
            Toggle(sound.transform, "vibration", "Vibration", "Buzz on captures", Prefs.Vibration, v => Prefs.Vibration = v);

            UI.SectionTitle(c, "Server");
            var server = UI.Card(c, 10, UI.Pad(16), 20);
            UI.Label(server.transform, "Address of the Ludo server (the backend branch).", Theme.Semi, 14, Theme.OnSurfaceVariant);
            var input = UI.Input(server.transform, Prefs.DefaultServerUrl, Prefs.ServerOverridden ? Prefs.ServerUrl : "", 200,
                InputField.ContentType.Standard, true);
            input.characterValidation = InputField.CharacterValidation.None;
            input.textComponent.fontSize = 14;
            var status = UI.Label(server.transform, "In use: " + Prefs.ServerUrl, Theme.Semi, 13, Theme.Outline);
            var row = UI.Row(server.transform, 10, UI.Pad(0), TextAnchor.MiddleLeft);
            row.childForceExpandWidth = true;
            var test = UI.Button3D(row.transform, "Test", Btn.Light, () => Test(input.text, status), "link", 46, 15);
            UI.Size(test, -1, 46, 1);
            var save = UI.Button3D(row.transform, "Save", Btn.Primary, () => Save(input.text, status), "check", 46, 15);
            UI.Size(save, -1, 46, 1);
            var reset = UI.Label(server.transform, "Use the default address", Theme.Bold, 14, Theme.Primary, TextAnchor.MiddleCenter);
            UI.Size(reset, -1, 30);
            UI.Tappable(reset, () =>
            {
                input.text = "";
                Save("", status);
            });

            UI.SectionTitle(c, "Help");
            var help = UI.Card(c, 4, UI.Pad(16, 16, 8, 8), 20);
            Link(help.transform, "help", "How to Play", Widgets.HowToPlay);
            Link(help.transform, "dice", "Watch the Intro Again", () => { Prefs.OnboardingSeen = false; App.I.Nav.SetRoot(new OnboardingPage()); });

            UI.SectionTitle(c, "About");
            var about = UI.Card(c, 6, UI.Pad(16), 20);
            UI.Label(about.transform, "Ludo " + Application.version, Theme.Bold, 16, Theme.Navy);
            UI.Label(about.transform, "Fonts: Boogaloo, Fredoka and Source Code Pro (SIL Open Font License).", Theme.Semi, 13, Theme.Outline);
            UI.Label(about.transform, "Player id: " + (Session.User != null ? Session.User.Id.ToString() : "offline"), Theme.Mono, 12, Theme.Outline);
        }

        static void Toggle(Transform parent, string icon, string title, string sub, bool value, Action<bool> onChange)
        {
            var row = UI.Row(parent, 12, UI.Pad(0, 0, 8, 8), TextAnchor.MiddleLeft);
            var badge = UI.Box(row.transform, Theme.BlueTint, 12, "badge");
            UI.Size(badge, 40, 40);
            var ic = UI.Icon(badge.transform, icon, Theme.Blue, 22);
            UI.At(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22, 22));
            UI.Ignore(ic);
            var col = UI.Column(row.transform, 2, UI.Pad(0), TextAnchor.MiddleLeft);
            UI.Size(col, -1, -1, 1);
            UI.Label(col.transform, title, Theme.Bold, 16, Theme.Navy);
            if (sub != null) UI.Label(col.transform, sub, Theme.Semi, 12, Theme.Outline);
            UI.Switch(row.transform, value, onChange);
        }

        static void Link(Transform parent, string icon, string title, Action onTap)
        {
            var row = UI.Row(parent, 12, UI.Pad(0, 0, 8, 8), TextAnchor.MiddleLeft, "link");
            var badge = UI.Box(row.transform, Theme.BlueTint, 12, "badge");
            UI.Size(badge, 40, 40);
            var ic = UI.Icon(badge.transform, icon, Theme.Blue, 22);
            UI.At(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22, 22));
            UI.Ignore(ic);
            var t = UI.Label(row.transform, title, Theme.Bold, 16, Theme.Navy);
            UI.Size(t, -1, -1, 1);
            UI.Icon(row.transform, "chevron_right", Theme.Outline, 22);
            UI.Tappable(row, onTap);
        }

        static string Clean(string url)
        {
            url = (url ?? "").Trim().TrimEnd('/');
            if (url.Length > 0 && !url.StartsWith("http://") && !url.StartsWith("https://")) url = "http://" + url;
            return url;
        }

        async void Test(string url, Text status)
        {
            url = Clean(url);
            if (url.Length == 0) url = Prefs.DefaultServerUrl;
            var previous = PlayerPrefs.GetString("server_url", "");
            status.text = "Checking " + url + "…";
            Prefs.ServerUrl = url;
            try
            {
                var res = await Api.Health();
                if (status != null) status.text = (string)res["status"] == "ok" ? "Connected to " + url : "Answered, but not a Ludo server";
            }
            catch (Exception e)
            {
                if (status != null) status.text = "Can't reach " + url + ": " + Api.Explain(e);
            }
            finally
            {
                Prefs.ServerUrl = previous;
            }
        }

        async void Save(string url, Text status)
        {
            url = Clean(url);
            Prefs.ServerUrl = url;
            Session.SetToken(null);
            status.text = "In use: " + Prefs.ServerUrl + " • signing in…";
            try
            {
                await Session.SignIn();
                if (status != null) status.text = "In use: " + Prefs.ServerUrl + " • signed in as " + Session.Name;
                Toast.Show("Server saved", false, "check_circle");
            }
            catch (Exception e)
            {
                if (status != null) status.text = "In use: " + Prefs.ServerUrl + " • " + Api.Explain(e);
            }
        }
    }
}
