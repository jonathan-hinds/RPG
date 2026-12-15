using System;
using System.IO;
using UnityEngine;

namespace RPGClone.Multiplayer
{
    public static class MMORealmConfiguration
    {
        public const string Address = "135.148.16.173";
        public const ushort Port = 7777;
        public const string RealmId = "rpg-virginia-v1";
        public const string WorldScene = "OrcishStarterValley";
        public const int MaximumPlayers = 5;
        public const ushort GameProtocolVersion = 3;
        public const string CertificateFingerprint = "0957c78876f7ad0e79aa845543de77c2533fafb0aa14030eedc855f1820b6ccf";
        public static bool IsServerProcess { get; } = Array.Exists(Environment.GetCommandLineArgs(), argument => argument == "-realmServer");
        public static string ApiUrl => IsServerProcess ? "https://127.0.0.1:8443" : $"https://{Address}:8443";
        public static string ConfigDirectory => Environment.GetEnvironmentVariable("RPG_CONFIG") ?? "/etc/rpg-clone";
        public static string PublicCertificate => Resources.Load<TextAsset>("RPGClone/Realm/realm-ca")?.text
            ?? throw new InvalidOperationException("The realm trust certificate is missing from this build.");
        public static string ReadServerFile(string name)
        {
            if (!IsServerProcess) throw new InvalidOperationException("Server configuration cannot be loaded by a game client.");
            return File.ReadAllText(Path.Combine(ConfigDirectory, name)).Trim();
        }
    }
}
