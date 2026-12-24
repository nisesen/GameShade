using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GameShade
{
    // Only inspect the executable that owns the foreground window.
    internal sealed class GameRules
    {
        private readonly HashSet<string> roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> games = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly string directory;

        private static readonly HashSet<string> tools = new HashSet<string>(new string[] {
            "Steamworks Shared", "Steam Controller Configs", "SteamVR", "3DMark", "VRMark",
            "Wallpaper Engine", "wallpaper_engine", "Lossless Scaling", "LosslessScaling",
            "ShareX", "OBS Studio", "obs-studio", "Blender", "Soundpad", "DisplayFusion",
            "Steam Link", "SteamLinuxRuntime", "Aseprite", "Borderless Gaming", "DSX",
            "OVR Toolkit", "fpsVR", "Virtual Desktop", "Steam Controller"
        }, StringComparer.OrdinalIgnoreCase);

        private static readonly Regex helper = new Regex(
            @"launcher|crash(report|pad|handler|sender)|unins(tall|\d)|^setup$|^install(er)?$|^updater$|^eadesktop$|^eabackgroundservice$|^steam(webhelper)?$|^battle\.net$|^origin$|^uplay$|^ubisoftconnect$|anticheat|^start_protected_game$|^vc_redist|^dxsetup$|^redprelauncher$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        internal GameRules(string folder)
        {
            directory = folder;
            ReadPaths("Games.txt", games);
            ReadPaths("Ignore.txt", ignored);
            string programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string x86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            AddRoot(Path.Combine(programs, "EA Games"));
            AddRoot(Path.Combine(x86, "Origin Games"));
            AddSteam(Path.Combine(x86, "Steam"));
            try {
                string steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
                if (String.IsNullOrWhiteSpace(steam)) steam = Path.Combine(x86, "Steam");
                AddSteam(steam);
                string file = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
                if (File.Exists(file)) {
                    foreach (string line in File.ReadLines(file)) {
                        Match m = Regex.Match(line, "^\\s*\"path\"\\s+\"([^\"]+)\"");
                        if (m.Success) AddSteam(m.Groups[1].Value.Replace(@"\\", @"\"));
                    }
                }
            } catch (IOException) { } catch (UnauthorizedAccessException) { }
              catch (ArgumentException) { } catch (System.Security.SecurityException) { }
        }

        private void AddSteam(string library) { AddRoot(Path.Combine(library, @"steamapps\common")); }
        private void AddRoot(string path) { roots.Add(Path.GetFullPath(path).TrimEnd('\\') + "\\"); }

        private void ReadPaths(string name, HashSet<string> paths)
        {
            string file = Path.Combine(directory, name);
            if (!File.Exists(file)) return;
            foreach (string line in File.ReadLines(file)) {
                string path = line.Trim().Trim('"');
                if (path.Length != 0 && path[0] != '#') paths.Add(path);
            }
        }

        internal void SetGame(string file, bool isGame)
        {
            string path = Path.GetFullPath(file);
            if (isGame) { ignored.Remove(path); games.Add(path); }
            else { games.Remove(path); ignored.Add(path); }
            File.WriteAllLines(Path.Combine(directory, "Games.txt"), games);
            File.WriteAllLines(Path.Combine(directory, "Ignore.txt"), ignored);
        }

        internal bool Matches(string path)
        {
            if (String.IsNullOrEmpty(path) || ignored.Contains(path)) return false;
            if (games.Contains(path)) return true;
            if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return false;
            foreach (string root in roots) {
                if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue;
                string relative = path.Substring(root.Length);
                int split = relative.IndexOf('\\');
                if (split <= 0 || tools.Contains(relative.Substring(0, split))) return false;
                return !helper.IsMatch(Path.GetFileNameWithoutExtension(path));
            }
            return false;
        }
    }
}
