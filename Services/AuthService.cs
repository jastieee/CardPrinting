using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;

namespace NewtonCardPrinting.Services
{
    public static class AuthService
    {
        private static readonly string _path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "NewtonCardPrinting", "auth.json");

        private class AuthData
        {
            public List<string> ActivationKeys { get; set; } = new();
        }

        // ── Pre-built NSSI keys ───────────────────────────────────────────
        private static readonly List<string> _defaultKeys = new()
        {
            "NSSI-2024-NEWTON",
            "NSSI-CARD-PRINT01",
            "NSSI-SCANNING-SYS",
            "NEWTON-NSSI-ADMIN",
            "NSSI-CARDPRINT-PRO",
            "NEWTON-SCAN-MASTER",
            "NSSI-2024-PRINTKEY",
            "NEWTON-SYSTEM-NSSI",
            "NSSI-ADMIN-ACCESS1",
            "NEWTON-PRINT-NSSI0",
        };

        public static bool IsKeyConfigured()
        {
            if (!File.Exists(_path)) return false;
            var data = Load();
            return data?.ActivationKeys?.Count > 0;
        }

        /// <summary>
        /// Call this once on first run to seed the default NSSI keys.
        /// </summary>
        public static void SeedDefaultKeys()
        {
            if (IsKeyConfigured()) return; // already seeded
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var data = new AuthData { ActivationKeys = _defaultKeys };
            File.WriteAllText(_path, JsonConvert.SerializeObject(data, Formatting.Indented));
        }

        public static void SetActivationKey(string key)
        {
            var data = Load() ?? new AuthData();
            if (!data.ActivationKeys.Contains(key))
                data.ActivationKeys.Add(key);
            Save(data);
        }

        public static bool ValidateKey(string enteredKey)
        {
            var data = Load();
            return data?.ActivationKeys?.Contains(enteredKey) ?? false;
        }

        private static AuthData? Load()
        {
            try { return JsonConvert.DeserializeObject<AuthData>(File.ReadAllText(_path)); }
            catch { return null; }
        }

        private static void Save(AuthData data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonConvert.SerializeObject(data, Formatting.Indented));
        }
    }
}