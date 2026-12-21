// Who is signed in. The phone signs in as a guest with its install id; a username can be added later.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Ludo.Engine;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Ludo
{
    public sealed class UserInfo
    {
        public int Id;
        public string Username;
        public string Name = "You";
        public string AvatarColor = "blue";
        public string FriendCode = "";
        public int Coins, Xp, Level = 1, XpInLevel, XpForNext = 250, Games, Wins, Captures, BestStreak;
        public float WinRate;
        public List<string> Achievements = new List<string>();
        public string Dice = "dice_classic", Tokens = "tokens_classic", Board = "board_classic", Frame = "frame_none";

        public PlayerColor Color => Rules.ParseColor(AvatarColor);

        public static UserInfo From(JToken t)
        {
            var u = new UserInfo();
            if (t == null || t.Type != JTokenType.Object) return u;
            u.Id = (int?)t["id"] ?? 0;
            u.Username = (string)t["username"];
            u.Name = (string)t["display_name"] ?? "Player";
            u.AvatarColor = (string)t["avatar_color"] ?? "blue";
            u.FriendCode = (string)t["friend_code"] ?? "";
            u.Coins = (int?)t["coins"] ?? 0;
            u.Xp = (int?)t["xp"] ?? 0;
            u.Level = (int?)t["level"] ?? 1;
            u.XpInLevel = (int?)t["xp_in_level"] ?? 0;
            u.XpForNext = (int?)t["xp_for_next"] ?? 250;
            u.Games = (int?)t["games"] ?? 0;
            u.Wins = (int?)t["wins"] ?? 0;
            u.WinRate = (float?)t["win_rate"] ?? 0f;
            u.Captures = (int?)t["captures"] ?? 0;
            u.BestStreak = (int?)t["best_streak"] ?? 0;
            var ach = t["achievements"] as JArray;
            if (ach != null) foreach (var a in ach) u.Achievements.Add((string)a);
            var eq = t["equipped"];
            if (eq != null && eq.Type == JTokenType.Object)
            {
                u.Dice = (string)eq["dice"] ?? u.Dice;
                u.Tokens = (string)eq["tokens"] ?? u.Tokens;
                u.Board = (string)eq["board"] ?? u.Board;
                u.Frame = (string)eq["frame"] ?? u.Frame;
            }
            return u;
        }
    }

    public static class Session
    {
        const string TokenKey = "auth_token";
        const string UserKey = "auth_user";
        const string DeviceKey = "device_id";

        public static string Token { get; private set; }
        public static UserInfo User { get; private set; }

        /// <summary>True once the server answered this session.</summary>
        public static bool Online { get; private set; }

        public static event Action Changed;

        static Task<bool> signingIn;

        public static string DeviceId
        {
            get
            {
                var id = PlayerPrefs.GetString(DeviceKey, "");
                if (string.IsNullOrEmpty(id))
                {
                    id = Guid.NewGuid().ToString("N");
                    PlayerPrefs.SetString(DeviceKey, id);
                    PlayerPrefs.Save();
                }
                return id;
            }
        }

        public static string Name => User != null ? User.Name : Prefs.LocalName;
        public static PlayerColor Color => User != null ? User.Color : PlayerColor.Blue;
        public static int Coins => User != null ? User.Coins : 0;
        public static string DiceSkin => User != null ? User.Dice : "dice_classic";
        public static string TokenSkin => User != null ? User.Tokens : "tokens_classic";
        public static string BoardSkin => User != null ? User.Board : "board_classic";
        public static string FrameSkin => User != null ? User.Frame : "frame_none";

        /// <summary>Loads the saved token and profile so the app can show something before the server answers.</summary>
        public static void LoadCached()
        {
            Token = PlayerPrefs.GetString(TokenKey, "");
            if (string.IsNullOrEmpty(Token)) Token = null;
            var json = PlayerPrefs.GetString(UserKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { User = UserInfo.From(JToken.Parse(json)); }
                catch (Exception) { User = null; }
            }
        }

        /// <summary>Signs in: keeps a saved account sign-in if it still works, otherwise signs in as this phone's guest.</summary>
        public static Task<bool> SignIn()
        {
            if (signingIn != null && !signingIn.IsCompleted) return signingIn;
            signingIn = DoSignIn();
            return signingIn;
        }

        static async Task<bool> DoSignIn()
        {
            if (!string.IsNullOrEmpty(Token))
            {
                try
                {
                    SetUser(await Api.Send("GET", "/me", null, true, false));
                    Online = true;
                    return true;
                }
                catch (ApiException e) when (e.Status == 401)
                {
                    // fall through to guest sign-in
                }
            }
            await SignInAsGuest();
            return true;
        }

        public static async Task SignInAsGuest()
        {
            var name = User != null ? null : (Prefs.LocalName == "You" ? null : Prefs.LocalName);
            var res = await Api.Guest(DeviceId, name);
            SetToken((string)res["token"]);
            SetUser(res["user"]);
            Online = true;
        }

        public static async Task Login(string username, string password)
        {
            var res = await Api.Login(username, password);
            SetToken((string)res["token"]);
            SetUser(res["user"]);
            Online = true;
        }

        public static async Task Register(string username, string password)
        {
            SetUser(await Api.Register(username, password));
        }

        /// <summary>Forgets the account sign-in and goes back to this phone's guest player.</summary>
        public static async Task SignOut()
        {
            SetToken(null);
            await SignInAsGuest();
        }

        public static async Task<UserInfo> Refresh()
        {
            SetUser(await Api.Me());
            return User;
        }

        public static void SetToken(string token)
        {
            Token = string.IsNullOrEmpty(token) ? null : token;
            if (Token == null) PlayerPrefs.DeleteKey(TokenKey);
            else PlayerPrefs.SetString(TokenKey, Token);
            PlayerPrefs.Save();
        }

        public static void SetUser(JToken user)
        {
            if (user == null || user.Type != JTokenType.Object) return;
            User = UserInfo.From(user);
            PlayerPrefs.SetString(UserKey, user.ToString(Newtonsoft.Json.Formatting.None));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void SetCoins(int coins)
        {
            if (User == null) return;
            User.Coins = coins;
            Changed?.Invoke();
        }
    }
}
