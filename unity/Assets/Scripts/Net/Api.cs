// REST client for the FastAPI server on the backend branch (backend/app/routers).
using System;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace Ludo
{
    public class ApiException : Exception
    {
        public readonly long Status;

        public ApiException(long status, string message) : base(message) { Status = status; }

        /// <summary>The server could not be reached at all.</summary>
        public bool Offline => Status == 0;
    }

    public static class Api
    {
        public static string BaseUrl => Prefs.ServerUrl.TrimEnd('/');

        /// <summary>WebSocket address for a room, e.g. ws://host:8000/ws/rooms/LUDO-1234?token=...</summary>
        public static string SocketUrl(string code, string token)
        {
            var b = BaseUrl;
            if (b.StartsWith("https://")) b = "wss://" + b.Substring(8);
            else if (b.StartsWith("http://")) b = "ws://" + b.Substring(7);
            return b + "/ws/rooms/" + Uri.EscapeDataString(code) + "?token=" + Uri.EscapeDataString(token ?? "");
        }

        public static Task<JToken> Get(string path) => Send("GET", path, null, true);
        public static Task<JToken> Post(string path, JToken body = null) => Send("POST", path, body ?? new JObject(), true);
        public static Task<JToken> Patch(string path, JToken body) => Send("PATCH", path, body, true);
        public static Task<JToken> Delete(string path) => Send("DELETE", path, null, true);

        public static async Task<JToken> Send(string method, string path, JToken body, bool auth, bool retryAuth = true)
        {
            using (var req = new UnityWebRequest(BaseUrl + path, method))
            {
                req.downloadHandler = new DownloadHandlerBuffer();
                if (body != null)
                {
                    var bytes = Encoding.UTF8.GetBytes(body.ToString(Formatting.None));
                    req.uploadHandler = new UploadHandlerRaw(bytes);
                    req.SetRequestHeader("Content-Type", "application/json");
                }
                req.SetRequestHeader("Accept", "application/json");
                if (auth && !string.IsNullOrEmpty(Session.Token))
                    req.SetRequestHeader("Authorization", "Bearer " + Session.Token);
                req.timeout = 15;

                var op = req.SendWebRequest();
                var done = new TaskCompletionSource<bool>();
                op.completed += _ => done.TrySetResult(true);
                if (op.isDone) done.TrySetResult(true);
                await done.Task;

                long status = req.responseCode;
                string text = req.downloadHandler != null ? req.downloadHandler.text : null;

                if (req.result == UnityWebRequest.Result.ConnectionError || status == 0)
                    throw new ApiException(0, "Can't reach the server. Check your connection.");

                if (status == 401 && auth && retryAuth && path != "/auth/guest")
                {
                    // The saved sign-in expired: sign in again as this phone's guest, then retry once.
                    await Session.SignInAsGuest();
                    return await Send(method, path, body, auth, false);
                }

                if (status >= 200 && status < 300)
                {
                    if (string.IsNullOrWhiteSpace(text)) return new JObject();
                    try { return JToken.Parse(text); }
                    catch (Exception) { throw new ApiException(status, "The server sent something unexpected."); }
                }
                throw new ApiException(status, Detail(text, status));
            }
        }

        static string Detail(string text, long status)
        {
            try
            {
                var j = JToken.Parse(text ?? "");
                var detail = j["detail"];
                if (detail != null)
                {
                    if (detail.Type == JTokenType.String) return (string)detail;
                    if (detail.Type == JTokenType.Array && detail.HasValues)
                    {
                        var first = detail[0];
                        var msg = (string)first["msg"] ?? "Please check what you typed.";
                        return msg.Replace("String should", "It should");
                    }
                }
            }
            catch (Exception) { }
            if (status >= 500) return "The server had a problem. Try again in a moment.";
            return "Something went wrong (" + status + ").";
        }

        // ---------------------------------------------------------- endpoints

        public static Task<JToken> Health() => Send("GET", "/health", null, false, false);

        public static Task<JToken> Guest(string deviceId, string name)
        {
            var body = new JObject { ["device_id"] = deviceId };
            if (!string.IsNullOrEmpty(name)) body["display_name"] = name;
            return Send("POST", "/auth/guest", body, false, false);
        }

        public static Task<JToken> Login(string username, string password)
            => Send("POST", "/auth/login", new JObject { ["username"] = username, ["password"] = password }, false, false);

        public static Task<JToken> Register(string username, string password)
            => Post("/auth/register", new JObject { ["username"] = username, ["password"] = password });

        public static Task<JToken> Me() => Get("/me");

        public static Task<JToken> UpdateMe(string name, string avatarColor)
        {
            var body = new JObject();
            if (name != null) body["display_name"] = name;
            if (avatarColor != null) body["avatar_color"] = avatarColor;
            return Patch("/me", body);
        }

        public static Task<JToken> Home() => Get("/home");
        public static Task<JToken> Matches(int limit = 20) => Get("/me/matches?limit=" + limit);
        public static Task<JToken> Achievements() => Get("/achievements");

        public static Task<JToken> Leaderboard(string scope, string period)
            => Get("/leaderboard?scope=" + scope + "&period=" + period + "&limit=50");

        public static Task<JToken> Friends() => Get("/friends");
        public static Task<JToken> AddFriend(string code) => Post("/friends/requests", new JObject { ["friend_code"] = code });
        public static Task<JToken> AcceptFriend(int id) => Post("/friends/" + id + "/accept");
        public static Task<JToken> RemoveFriend(int id) => Delete("/friends/" + id);

        public static Task<JToken> StoreItems() => Get("/store/items");
        public static Task<JToken> Buy(string itemId) => Post("/store/items/" + itemId + "/buy");
        public static Task<JToken> Equip(string itemId) => Post("/store/items/" + itemId + "/equip");

        public static Task<JToken> Daily() => Get("/rewards/daily");
        public static Task<JToken> ClaimDaily() => Post("/rewards/daily/claim");
        public static Task<JToken> Spin() => Post("/rewards/spin");
        public static Task<JToken> ClaimQuest() => Post("/rewards/quest/claim");

        public static JObject RoomBody(MatchSetup s) => new JObject
        {
            ["max_players"] = s.Players,
            ["mode"] = Engine.Rules.Key(s.Mode),
            ["tokens_per_player"] = s.Tokens,
            ["entry_coins"] = s.EntryCoins,
        };

        public static Task<JToken> QuickMatch(MatchSetup s) => Post("/matchmaking/quick", RoomBody(s));
        public static Task<JToken> CreateRoom(MatchSetup s) => Post("/rooms", RoomBody(s));
        public static Task<JToken> Room(string code) => Get("/rooms/" + Uri.EscapeDataString(code));
        public static Task<JToken> JoinRoom(string code) => Post("/rooms/" + Uri.EscapeDataString(code) + "/join");
        public static Task<JToken> LeaveRoom(string code) => Post("/rooms/" + Uri.EscapeDataString(code) + "/leave");
        public static Task<JToken> Invite(string code, int friendId) => Post("/rooms/" + Uri.EscapeDataString(code) + "/invite/" + friendId);

        /// <summary>Message for a failed call, for toasts.</summary>
        public static string Explain(Exception e)
        {
            if (e is ApiException a) return a.Message;
            Debug.LogException(e);
            return "Something went wrong. Try again.";
        }
    }
}
