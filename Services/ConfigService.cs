using NewtonCardPrinting.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using NewtonCardPrinting.Models;

namespace NewtonCardPrinting.Services
{
    /// <summary>
    /// Saves and loads layout configurations as JSON files.
    /// Each layout is one .json file inside the /layouts folder next to the .exe
    /// </summary>
    public static class ConfigService
    {
        private static readonly string LayoutsFolder =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "layouts");

        static ConfigService()
        {
            Directory.CreateDirectory(LayoutsFolder);
        }

        public static void SaveLayout(LayoutConfig config)
        {
            if (string.IsNullOrWhiteSpace(config.LayoutName))
                throw new ArgumentException("Layout name cannot be empty.");

            // Sanitize filename
            string safeName = string.Concat(config.LayoutName.Split(Path.GetInvalidFileNameChars()));
            string filePath = Path.Combine(LayoutsFolder, safeName + ".json");

            string json = JsonConvert.SerializeObject(config, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(filePath, json);
        }

        public static LayoutConfig? LoadLayout(string layoutName)
        {
            string safeName = string.Concat(layoutName.Split(Path.GetInvalidFileNameChars()));
            string filePath = Path.Combine(LayoutsFolder, safeName + ".json");

            if (!File.Exists(filePath)) return null;

            string json = File.ReadAllText(filePath);
            return JsonConvert.DeserializeObject<LayoutConfig>(json);
        }

        public static List<string> GetAllLayoutNames()
        {
            var names = new List<string>();
            foreach (var file in Directory.GetFiles(LayoutsFolder, "*.json"))
            {
                names.Add(Path.GetFileNameWithoutExtension(file));
            }
            return names;
        }

        public static void DeleteLayout(string layoutName)
        {
            string safeName = string.Concat(layoutName.Split(Path.GetInvalidFileNameChars()));
            string filePath = Path.Combine(LayoutsFolder, safeName + ".json");
            if (File.Exists(filePath))
                File.Delete(filePath);
        }

        public static void RenameLayout(string oldName, string newName)
        {
            var config = LoadLayout(oldName);
            if (config == null) return;
            DeleteLayout(oldName);
            config.LayoutName = newName;
            SaveLayout(config);
        }
    }
}