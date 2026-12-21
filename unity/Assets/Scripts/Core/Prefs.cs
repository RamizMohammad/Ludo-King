// Local settings kept on the device.
using System;
using UnityEngine;

namespace Ludo
{
    public static class Prefs
    {
        const string ServerKey = "server_url";

        [Serializable]
        public class ConfigFile
        {
            public string serverUrl = "";
            public string editorServerUrl = "";
        }

        static ConfigFile config;

        static ConfigFile Config
        {
            get
            {
                if (config != null) return config;
                var asset = Resources.Load<TextAsset>("ludo_config");
                config = asset != null ? JsonUtility.FromJson<ConfigFile>(asset.text) : new ConfigFile();
                if (config == null) config = new ConfigFile();
                return config;
            }
        }

        /// <summary>Address from Assets/Resources/ludo_config.json (editorServerUrl inside the Unity Editor).</summary>
        public static string DefaultServerUrl
        {
            get
            {
#if UNITY_EDITOR
                if (!string.IsNullOrEmpty(Config.editorServerUrl)) return Config.editorServerUrl;
#endif
                return string.IsNullOrEmpty(Config.serverUrl) ? "http://10.0.2.2:8000" : Config.serverUrl;
            }
        }

        /// <summary>The server address in use: the one typed in Settings, else the default.</summary>
        public static string ServerUrl
        {
            get
            {
                var s = PlayerPrefs.GetString(ServerKey, "");
                return string.IsNullOrWhiteSpace(s) ? DefaultServerUrl : s.Trim();
            }
            set
            {
                if (string.IsNullOrWhiteSpace(value)) PlayerPrefs.DeleteKey(ServerKey);
                else PlayerPrefs.SetString(ServerKey, value.Trim().TrimEnd('/'));
                PlayerPrefs.Save();
            }
        }

        public static bool ServerOverridden => !string.IsNullOrWhiteSpace(PlayerPrefs.GetString(ServerKey, ""));

        public static bool Sound
        {
            get => PlayerPrefs.GetInt("sound", 1) == 1;
            set { PlayerPrefs.SetInt("sound", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool Music
        {
            get => PlayerPrefs.GetInt("music", 1) == 1;
            set { PlayerPrefs.SetInt("music", value ? 1 : 0); PlayerPrefs.Save(); AudioFx.RefreshMusic(); }
        }

        public static bool Vibration
        {
            get => PlayerPrefs.GetInt("vibration", 1) == 1;
            set { PlayerPrefs.SetInt("vibration", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool OnboardingSeen
        {
            get => PlayerPrefs.GetInt("onboarding_seen", 0) == 1;
            set { PlayerPrefs.SetInt("onboarding_seen", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Name used offline and for pass-and-play when no account is loaded.</summary>
        public static string LocalName
        {
            get => PlayerPrefs.GetString("local_name", "You");
            set { PlayerPrefs.SetString("local_name", value); PlayerPrefs.Save(); }
        }

        public static string LastSetup
        {
            get => PlayerPrefs.GetString("last_setup", "");
            set { PlayerPrefs.SetString("last_setup", value); PlayerPrefs.Save(); }
        }
    }
}
