using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using StairInstaller.Discovery;

namespace StairInstaller.Deployment
{
    public static class PluginDeployer
    {
        public static bool IsTeklaRunning()
        {
            try { return Process.GetProcessesByName("TeklaStructures").Length > 0; }
            catch { return false; }
        }

        public static void Install(TeklaInstallation target, Action<string> log)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "SteelStair_Install_" + Guid.NewGuid().ToString("N"));
            try
            {
                ExtractPayload(tempDir);
                Directory.CreateDirectory(target.PluginTargetDir);

                string modeUsed;
                if (target.IsExactPrebuilt)
                {
                    CopyPrebuiltBundle(tempDir, target.PayloadKey, target.PluginTargetDir);
                    modeUsed = "Exact Prebuilt: " + target.PayloadKey;
                }
                else
                {
                    // Ara veya yeni surum (19.1, 20.x, 21.x, 2016..2022, 2024, 2027+): once yerel API'ye karsi derle
                    bool built = DynamicPluginBuilder.TryBuildForTarget(target, tempDir, target.PluginTargetDir, log);
                    if (built)
                    {
                        modeUsed = "Native Auto-Compiled (" + target.Version + ")";
                    }
                    else
                    {
                        CopyPrebuiltBundle(tempDir, target.PayloadKey, target.PluginTargetDir);
                        modeUsed = "Compatible Fallback: " + target.PayloadKey;
                    }
                }

                // .ail yerellestirme dosyalari
                string ailSrc = Path.Combine(tempDir, "common", "SteelStair.ail");
                if (File.Exists(ailSrc))
                {
                    File.Copy(ailSrc, Path.Combine(target.PluginTargetDir, "SteelStair.ail"), true);
                    File.Copy(ailSrc, Path.Combine(target.PluginTargetDir, "StairPlugin.ail"), true);
                    if (!string.IsNullOrEmpty(target.ExtensionsRoot) && Directory.Exists(target.ExtensionsRoot))
                        File.Copy(ailSrc, Path.Combine(target.ExtensionsRoot, "SteelStair.ail"), true);
                }

                // Tekla katalog ikonu (et_element_SteelStair.bmp)
                string bmpSrc = Path.Combine(tempDir, "common", "et_element_SteelStair.bmp");
                if (File.Exists(bmpSrc))
                {
                    Directory.CreateDirectory(target.BitmapTargetDir);
                    File.Copy(bmpSrc, Path.Combine(target.BitmapTargetDir, "et_element_SteelStair.bmp"), true);
                    if (!string.IsNullOrEmpty(target.LegacyBitmapDir) && Directory.Exists(target.LegacyBitmapDir))
                        File.Copy(bmpSrc, Path.Combine(target.LegacyBitmapDir, "et_element_SteelStair.bmp"), true);
                }

                log("OK [" + target.Version + "] -> " + target.PluginTargetDir + "  [" + modeUsed + "]");
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static void CopyPrebuiltBundle(string tempDir, string payloadKey, string destDir)
        {
            string bundleDir = Path.Combine(tempDir, payloadKey);
            if (!Directory.Exists(bundleDir))
                throw new DirectoryNotFoundException("Payload bundle not found for " + payloadKey);
            foreach (string file in Directory.GetFiles(bundleDir))
            {
                string name = Path.GetFileName(file);
                File.Copy(file, Path.Combine(destDir, name), true);
            }
        }

        public static void Uninstall(TeklaInstallation target, Action<string> log)
        {
            if (Directory.Exists(target.PluginTargetDir))
                Directory.Delete(target.PluginTargetDir, true);

            if (!string.IsNullOrEmpty(target.ExtensionsRoot))
            {
                string rootAil = Path.Combine(target.ExtensionsRoot, "SteelStair.ail");
                if (File.Exists(rootAil)) File.Delete(rootAil);
            }

            string bmp = Path.Combine(target.BitmapTargetDir, "et_element_SteelStair.bmp");
            if (File.Exists(bmp)) File.Delete(bmp);
            if (!string.IsNullOrEmpty(target.LegacyBitmapDir))
            {
                string lbmp = Path.Combine(target.LegacyBitmapDir, "et_element_SteelStair.bmp");
                if (File.Exists(lbmp)) File.Delete(lbmp);
            }

            log("REMOVED [" + target.Version + "] <- " + target.PluginTargetDir);
        }

        public static void ExtractPayload(string destDir)
        {
            Directory.CreateDirectory(destDir);
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("StairInstaller.Payload.zip"))
            {
                if (s != null)
                {
                    string zipPath = Path.Combine(destDir, "_payload.zip");
                    using (var fs = File.Create(zipPath)) s.CopyTo(fs);
                    ZipFile.ExtractToDirectory(zipPath, destDir);
                    File.Delete(zipPath);
                    return;
                }
            }
            string nextZip = Path.Combine(Path.GetDirectoryName(asm.Location), "Payload.zip");
            if (File.Exists(nextZip))
            {
                ZipFile.ExtractToDirectory(nextZip, destDir);
                return;
            }
            throw new FileNotFoundException("Embedded Payload.zip not found in installer.");
        }
    }
}
