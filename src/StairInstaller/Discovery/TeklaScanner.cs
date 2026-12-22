using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Win32;

namespace StairInstaller.Discovery
{
    public class TeklaInstallation
    {
        public string Version;            // orn. "19.0", "2017i", "2020.0", "2024.0", "2026.0"
        public double MajorNumber;        // orn. 19.0, 2017.5, 2020.0, 2026.0
        public string ProgramDir;         // C:\Program Files\Tekla Structures\<ver>
        public string DataDir;            // C:\ProgramData\[Trimble\]Tekla Structures\<ver>
        public string PluginTargetDir;    // nt\bin\plugins\SteelStair veya Environments\common\extensions\SteelStair
        public string ExtensionsRoot;     // 2016+ icin Environments\common\extensions (root .ail icin)
        public string BitmapTargetDir;    // <DataDir>\Bitmaps
        public string LegacyBitmapDir;    // v19-21 icin <ProgramDir>\nt\bitmaps (varsa)
        public string PayloadKey;         // Fallback prebuilt paketi: TS19.0, TS2023.0, TS2025.0, TS2026.0
        public bool IsExactPrebuilt;      // 19.0, 2023.0, 2025.0, 2026.0 icin true; ara surumler icin false (otomatik yerel derleme)
        public bool IsInstalled;
        public string InstalledDate;
    }

    public static class TeklaScanner
    {
        private static readonly HashSet<string> ExactPrebuiltVersions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "19.0", "2023.0", "2025.0", "2026.0"
        };

        public static List<TeklaInstallation> ScanAll()
        {
            var map = new Dictionary<string, TeklaInstallation>(StringComparer.OrdinalIgnoreCase);

            // 1) Registry: HKLM + HKCU (64-bit ve 32-bit WOW6432Node — v19.0..2026+)
            ScanRegistryRoot(RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\Trimble\Tekla Structures", map);
            ScanRegistryRoot(RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\Tekla\Structures", map);
            ScanRegistryRoot(RegistryHive.LocalMachine, RegistryView.Registry32, @"SOFTWARE\Tekla\Structures", map);
            ScanRegistryRoot(RegistryHive.CurrentUser, RegistryView.Registry64, @"SOFTWARE\Trimble\Tekla Structures", map);

            // 2) Tum sabit suruculerdeki standart Tekla klasorleri
            try
            {
                foreach (DriveInfo drv in DriveInfo.GetDrives())
                {
                    if (!drv.IsReady || drv.DriveType != DriveType.Fixed) continue;
                    string root = drv.RootDirectory.FullName;
                    ScanStandardFolder(Path.Combine(root, @"Program Files\Tekla Structures"), map);
                    ScanStandardFolder(Path.Combine(root, @"Program Files (x86)\Tekla Structures"), map);
                    ScanStandardFolder(Path.Combine(root, "TeklaStructures"), map);
                }
            }
            catch { }

            var list = new List<TeklaInstallation>(map.Values);
            list.Sort((a, b) => a.MajorNumber.CompareTo(b.MajorNumber));
            return list;
        }

        public static TeklaInstallation CreateFromCustomFolder(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath)) return null;
            string clean = folderPath.TrimEnd('\\', '/');
            bool hasBin = Directory.Exists(Path.Combine(clean, "bin")) || Directory.Exists(Path.Combine(clean, @"nt\bin"));
            if (!hasBin) return null;

            string verName = Path.GetFileName(clean);
            double major;
            if (!TryParseVersion(verName, out major))
            {
                major = Directory.Exists(Path.Combine(clean, "bin")) ? 2022.0 : 20.0;
            }

            string dataDir = major >= 2016.0
                ? Path.Combine(@"C:\ProgramData\Trimble\Tekla Structures", verName)
                : Path.Combine(@"C:\ProgramData\Tekla Structures", verName);

            var temp = new Dictionary<string, TeklaInstallation>(StringComparer.OrdinalIgnoreCase);
            RegisterInstallation(verName, major, clean, dataDir, temp);
            foreach (var v in temp.Values) return v;
            return null;
        }

        private static void ScanRegistryRoot(RegistryHive hive, RegistryView view, string subPath, Dictionary<string, TeklaInstallation> map)
        {
            try
            {
                using (var baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (var root = baseKey.OpenSubKey(subPath))
                {
                    if (root == null) return;
                    foreach (string verName in root.GetSubKeyNames())
                    {
                        double major;
                        if (!TryParseVersion(verName, out major) || major < 19.0) continue;
                        using (var setup = root.OpenSubKey(verName + @"\setup"))
                        {
                            if (setup == null) continue;
                            string mainDir = Convert.ToString(setup.GetValue("MainDir") ?? "").TrimEnd('\\');
                            string envDir = Convert.ToString(setup.GetValue("EnvDir") ?? "").TrimEnd('\\');
                            string tsVerDir = Convert.ToString(setup.GetValue("TSVersionDir") ?? verName);
                            string progDir = string.IsNullOrEmpty(mainDir) ? "" : Path.Combine(mainDir, tsVerDir);
                            string dataDir = string.IsNullOrEmpty(envDir) ? "" : Path.Combine(envDir, tsVerDir);
                            if (Directory.Exists(progDir))
                                RegisterInstallation(verName, major, progDir, dataDir, map);
                        }
                    }
                }
            }
            catch { }
        }

        private static void ScanStandardFolder(string parentDir, Dictionary<string, TeklaInstallation> map)
        {
            try
            {
                if (!Directory.Exists(parentDir)) return;
                foreach (string dir in Directory.GetDirectories(parentDir))
                {
                    string verName = Path.GetFileName(dir);
                    double major;
                    if (!TryParseVersion(verName, out major) || major < 19.0) continue;
                    bool hasBin = Directory.Exists(Path.Combine(dir, "bin")) || Directory.Exists(Path.Combine(dir, @"nt\bin"));
                    if (!hasBin) continue;

                    string dataDir = major >= 2016.0
                        ? Path.Combine(@"C:\ProgramData\Trimble\Tekla Structures", verName)
                        : Path.Combine(@"C:\ProgramData\Tekla Structures", verName);
                    RegisterInstallation(verName, major, dir, dataDir, map);
                }
            }
            catch { }
        }

        private static void RegisterInstallation(string verName, double major, string progDir, string dataDir, Dictionary<string, TeklaInstallation> map)
        {
            if (map.ContainsKey(verName)) return;

            if (string.IsNullOrEmpty(dataDir) || !Directory.Exists(dataDir))
            {
                string trimbleData = Path.Combine(@"C:\ProgramData\Trimble\Tekla Structures", verName);
                string teklaData = Path.Combine(@"C:\ProgramData\Tekla Structures", verName);
                if (Directory.Exists(trimbleData)) dataDir = trimbleData;
                else if (Directory.Exists(teklaData)) dataDir = teklaData;
                else dataDir = progDir;
            }

            // Hedef eklenti dizini (Tekla mimari donemine gore):
            // - v19.0..v21.1 (<2016): <ProgramDir>\nt\bin\plugins\SteelStair
            // - 2016..2021: Environments\common\extensions varsa orasi, yoksa nt\bin\plugins\SteelStair
            // - 2022..2026+: <DataDir>\Environments\common\extensions\SteelStair
            string extRoot = Path.Combine(dataDir, @"Environments\common\extensions");
            string legacyPlugins = Path.Combine(progDir, @"nt\bin\plugins");
            bool useLegacyDir = (major < 2016.0) || (major < 2022.0 && !Directory.Exists(extRoot) && Directory.Exists(legacyPlugins));

            string pluginTarget = useLegacyDir
                ? Path.Combine(legacyPlugins, "SteelStair")
                : Path.Combine(extRoot, "SteelStair");
            string bitmapTarget = Path.Combine(dataDir, "Bitmaps");
            string legacyBmp = Path.Combine(progDir, @"nt\bitmaps");
            if (!Directory.Exists(legacyBmp)) legacyBmp = null;

            string installedDll = Path.Combine(pluginTarget, "StairPlugin.dll");
            bool isInstalled = File.Exists(installedDll);
            string instDate = isInstalled ? File.GetLastWriteTime(installedDll).ToString("yyyy-MM-dd HH:mm") : "-";

            map[verName] = new TeklaInstallation
            {
                Version = verName,
                MajorNumber = major,
                ProgramDir = progDir,
                DataDir = dataDir,
                PluginTargetDir = pluginTarget,
                ExtensionsRoot = useLegacyDir ? null : extRoot,
                BitmapTargetDir = bitmapTarget,
                LegacyBitmapDir = legacyBmp,
                PayloadKey = MapPayloadKey(major),
                IsExactPrebuilt = ExactPrebuiltVersions.Contains(verName),
                IsInstalled = isInstalled,
                InstalledDate = instDate
            };
        }

        private static string MapPayloadKey(double major)
        {
            if (major < 2019.0) return "TS19.0";
            if (major < 2025.0) return "TS2023.0";
            if (major < 2026.0) return "TS2025.0";
            return "TS2026.0";
        }

        public static bool TryParseVersion(string name, out double val)
        {
            val = 0;
            if (string.IsNullOrEmpty(name)) return false;
            string s = name.Trim();
            bool isInterim = s.EndsWith("i", StringComparison.OrdinalIgnoreCase);
            if (isInterim) s = s.Substring(0, s.Length - 1);
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                return false;
            if (isInterim) val += 0.5;
            return true;
        }
    }
}
