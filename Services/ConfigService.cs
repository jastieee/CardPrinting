using NewtonCardPrinting.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;

namespace NewtonCardPrinting.Services
{
    /// <summary>
    /// Saves and loads layout configurations as JSON files.
    /// Each layout is one .json file inside the /layouts folder next to the .exe.
    ///
    /// KEY RULE: The filename is always derived from LayoutConfig.LayoutName via
    /// Sanitize(). LayoutName inside the JSON and the filename are always kept in
    /// sync by SaveLayout. GetAllLayoutNames() returns the LayoutName stored
    /// *inside* each JSON (not the raw filename) so the display name always
    /// matches what LoadLayout expects.
    /// </summary>
    public static class ConfigService
    {
        private static readonly string LayoutsFolder =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "layouts");

        static ConfigService()
        {
            Directory.CreateDirectory(LayoutsFolder);
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        /// <summary>Strips characters that are illegal in file names.</summary>
        private static string Sanitize(string name)
            => string.Concat(name.Split(Path.GetInvalidFileNameChars())).Trim();

        private static string FilePath(string layoutName)
            => Path.Combine(LayoutsFolder, Sanitize(layoutName) + ".json");

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Saves the layout. The file name is derived from config.LayoutName.
        /// Always call this after changing LayoutName so the file stays in sync.
        /// </summary>
        public static void SaveLayout(LayoutConfig config)
        {
            if (string.IsNullOrWhiteSpace(config.LayoutName))
                throw new ArgumentException("Layout name cannot be empty.");

            string json = JsonConvert.SerializeObject(config, Formatting.Indented);
            File.WriteAllText(FilePath(config.LayoutName), json);
        }

        /// <summary>
        /// Loads a layout by the name shown in the UI (== LayoutConfig.LayoutName).
        /// Returns null if the file does not exist.
        /// </summary>
        public static LayoutConfig? LoadLayout(string layoutName)
        {
            string path = FilePath(layoutName);
            if (!File.Exists(path)) return null;

            string json = File.ReadAllText(path);
            var config = JsonConvert.DeserializeObject<LayoutConfig>(json);

            // Guard: if the JSON LayoutName drifted from the filename, fix it so
            // a subsequent Save writes to the correct file.
            if (config != null && config.LayoutName != layoutName)
                config.LayoutName = layoutName;

            return config;
        }

        /// <summary>
        /// Returns all layout names in the order they appear on disk.
        /// Reads LayoutName from *inside* each JSON so the value is always
        /// identical to what LoadLayout() expects — no filename/display-name drift.
        /// Falls back to the sanitized filename if the JSON is unreadable.
        /// </summary>
        public static List<string> GetAllLayoutNames()
        {
            var names = new List<string>();

            foreach (var file in Directory.GetFiles(LayoutsFolder, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var config = JsonConvert.DeserializeObject<LayoutConfig>(json);

                    // Use the name stored inside the JSON; fall back to filename
                    string name = !string.IsNullOrWhiteSpace(config?.LayoutName)
                        ? config!.LayoutName
                        : Path.GetFileNameWithoutExtension(file);

                    names.Add(name);
                }
                catch
                {
                    // Unreadable JSON — show the filename so the user can delete it
                    names.Add(Path.GetFileNameWithoutExtension(file));
                }
            }

            return names;
        }

        /// <summary>Deletes the layout file for the given name.</summary>
        public static void DeleteLayout(string layoutName)
        {
            string path = FilePath(layoutName);
            if (File.Exists(path))
                File.Delete(path);
        }

        /// <summary>
        /// Renames a layout: deletes the old file and saves under the new name.
        /// Updates LayoutName inside the JSON to match.
        /// </summary>
        public static void RenameLayout(string oldName, string newName)
        {
            if (string.IsNullOrWhiteSpace(newName))
                throw new ArgumentException("New name cannot be empty.");

            var config = LoadLayout(oldName);
            if (config == null) return;

            DeleteLayout(oldName);          // remove old file
            config.LayoutName = newName;    // update internal name
            SaveLayout(config);             // write new file
        }
    }
}