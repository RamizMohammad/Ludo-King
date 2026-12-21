// Live room connection: /ws/rooms/{code}?token=... on the server (backend/app/routers/rooms.py).
// Messages arrive on Unity's main thread because the receive loop is awaited from it.
using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Ludo
{
    public sealed class GameSocket
    {
        public readonly string Code;

        /// <summary>Every JSON message from the server ("state", "reaction", "error").</summary>
        public event Action<JObject> Message;

        /// <summary>True when connected, false when the connection dropped (it retries by itself).</summary>
        public event Action<bool> ConnectionChanged;

        /// <summary>The server ended the connection for good: reason text for the player.</summary>
        public event Action<string> Ended;

        ClientWebSocket ws;
        CancellationTokenSource cts;
        bool closedByUs;
        bool connected;
        int attempt;
        float lastPing;

        public bool Connected => connected;

        public GameSocket(string code) { Code = code; }

        public void Open()
        {
            closedByUs = false;
            Connect();
        }

        async void Connect()
        {
            if (closedByUs) return;
            cts?.Cancel();
            cts = new CancellationTokenSource();
            var token = cts.Token;
            var socket = new ClientWebSocket();
            socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);
            ws = socket;
            try
            {
                await socket.ConnectAsync(new Uri(Api.SocketUrl(Code, Session.Token)), token);
            }
            catch (Exception e)
            {
                if (closedByUs || token.IsCancellationRequested) return;
                Debug.LogWarning("Socket connect failed: " + e.Message);
                SetConnected(false);
                Retry();
                return;
            }
            attempt = 0;
            SetConnected(true);
            await ReceiveLoop(socket, token);
        }

        async Task ReceiveLoop(ClientWebSocket socket, CancellationToken token)
        {
            var buffer = new byte[16 * 1024];
            var stream = new MemoryStream();
            try
            {
                while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
                {
                    var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        HandleClose(result.CloseStatus.HasValue ? (int)result.CloseStatus.Value : 1000);
                        return;
                    }
                    stream.Write(buffer, 0, result.Count);
                    if (!result.EndOfMessage) continue;
                    var text = Encoding.UTF8.GetString(stream.ToArray());
                    stream.SetLength(0);
                    JObject msg = null;
                    try { msg = JObject.Parse(text); }
                    catch (Exception) { Debug.LogWarning("Bad socket message: " + text); }
                    if (msg != null)
                    {
                        try { Message?.Invoke(msg); }
                        catch (Exception e) { Debug.LogException(e); }
                    }
                }
            }
            catch (Exception e)
            {
                if (closedByUs || token.IsCancellationRequested) return;
                Debug.LogWarning("Socket dropped: " + e.Message);
            }
            if (closedByUs || token.IsCancellationRequested) return;
            SetConnected(false);
            Retry();
        }

        void HandleClose(int code)
        {
            SetConnected(false);
            if (closedByUs) return;
            switch (code)
            {
                case 4000:
                    closedByUs = true;
                    Ended?.Invoke("This match was opened on another device.");
                    return;
                case 4001:
                    closedByUs = true;
                    Ended?.Invoke("You left the room.");
                    return;
                case 4401:
                    closedByUs = true;
                    Ended?.Invoke("Please sign in again.");
                    return;
                case 4404:
                    closedByUs = true;
                    Ended?.Invoke("This room is no longer available.");
                    return;
                default:
                    Retry();
                    return;
            }
        }

        void Retry()
        {
            if (closedByUs) return;
            attempt++;
            if (attempt > 8)
            {
                closedByUs = true;
                Ended?.Invoke("Lost the connection to the server.");
                return;
            }
            float wait = Mathf.Min(8f, 0.6f * attempt * attempt);
            Tween.Delay(wait, Connect);
        }

        void SetConnected(bool value)
        {
            if (connected == value) return;
            connected = value;
            ConnectionChanged?.Invoke(value);
        }

        public async void Send(JObject msg)
        {
            var socket = ws;
            if (socket == null || socket.State != WebSocketState.Open) return;
            var bytes = Encoding.UTF8.GetBytes(msg.ToString(Formatting.None));
            try
            {
                await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Socket send failed: " + e.Message);
            }
        }

        /// <summary>Call every frame; sends a ping now and then so proxies keep the connection open.</summary>
        public void Tick()
        {
            if (!connected) return;
            if (Time.realtimeSinceStartup - lastPing > 25f)
            {
                lastPing = Time.realtimeSinceStartup;
                Send(new JObject { ["type"] = "ping" });
            }
        }

        public void Close()
        {
            closedByUs = true;
            var socket = ws;
            ws = null;
            try { cts?.Cancel(); }
            catch (Exception) { }
            if (socket != null)
            {
                try
                {
                    if (socket.State == WebSocketState.Open)
                        socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None);
                }
                catch (Exception) { }
            }
            SetConnected(false);
        }
    }
}
