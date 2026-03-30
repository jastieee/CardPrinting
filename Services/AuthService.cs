using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace NewtonCardPrinting.Services
{
    /// <summary>
    /// Manages the admin activation key. The key is stored as a SHA256 hash
    /// in a local config file so the plaintext key is never saved on disk.
    /// On first run, your team sets the key. After that, Ctrl+K prompts for it.
    /// </summary>
    public static class AuthService
    {
        private static readonly string KeyFilePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "auth.dat");

        // Returns true if an activation key has already been set up
        public static bool IsKeyConfigured()
        {
            return File.Exists(KeyFilePath);
        }

        // Called once by your team to set the activation key
        public static void SetActivationKey(string plainKey)
        {
            if (string.IsNullOrWhiteSpace(plainKey))
                throw new ArgumentException("Activation key cannot be empty.");

            string hash = Hash(plainKey);
            File.WriteAllText(KeyFilePath, hash);
        }

        // Returns true if the entered key matches the stored hash
        public static bool ValidateKey(string plainKey)
        {
            if (!IsKeyConfigured()) return false;
            string stored = File.ReadAllText(KeyFilePath).Trim();
            return stored == Hash(plainKey);
        }

        private static string Hash(string input)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes).ToLower();
        }
    }
}
