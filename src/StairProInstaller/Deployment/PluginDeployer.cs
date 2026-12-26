using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using StairProInstaller.Discovery;

namespace StairProInstaller.Deployment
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
            string tempDir = Path.Combine(Path.GetTempPath(), "SteelStairPro_Install_" + Guid.NewGuid().ToString("N"));
            try
            {
                ExtractPayload(tempDir);
                Directory.CreateDirectory(target.PluginTargetDir);

                // Eski V2 kurulumundan kalma StairCore.dll varsa temizle (V1 ile AppDomain cakismasini onler)
                try
                {
                    string staleCore = Path.Combine(target.PluginTargetDir, "StairCore.dll");
                    if (File.Exists(staleCore)) File.Delete(staleCore);
                }
                catch { }

                string modeUsed;
                if (target.IsExactPrebuilt)
                {
                    CopyPrebuiltBundle(tempDir, target.PayloadKey, target.PluginTargetDir);
                    modeUsed = "Exact Prebuilt: " + target.PayloadKey;
                }
                else
                {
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

                // Her eklentinin katalog adi (.ail) ve ikonu (.bmp)
                foreach (string plugin in Plugins)
                {
                    string ailSrc = Path.Combine(tempDir, "common", plugin + ".ail");
                    if (File.Exists(ailSrc))
                    {
                        File.Copy(ailSrc, Path.Combine(target.PluginTargetDir, plugin + ".ail"), true);
                        if (plugin == Plugins[0]) File.Copy(ailSrc, Path.Combine(target.PluginTargetDir, "StairProPlugin.ail"), true);
                        if (!string.IsNullOrEmpty(target.ExtensionsRoot) && Directory.Exists(target.ExtensionsRoot))
                            File.Copy(ailSrc, Path.Combine(target.ExtensionsRoot, plugin + ".ail"), true);
                    }

                    string bmp = "et_element_" + plugin + ".bmp", bmpSrc = Path.Combine(tempDir, "common", bmp);
                    if (File.Exists(bmpSrc))
                    {
                        Directory.CreateDirectory(target.BitmapTargetDir);
                        File.Copy(bmpSrc, Path.Combine(target.BitmapTargetDir, bmp), true);
                        if (!string.IsNullOrEmpty(target.LegacyBitmapDir) && Directory.Exists(target.LegacyBitmapDir))
                            File.Copy(bmpSrc, Path.Combine(target.LegacyBitmapDir, bmp), true);
                    }
                }

                log("OK [" + target.Version + "] -> " + target.PluginTargetDir + "  [" + modeUsed + "]");
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static readonly string[] Plugins = { "SteelStairPro", "SteelRailing" };

        private static void DeleteIn(string dir, string file)
        {
            if (string.IsNullOrEmpty(dir)) return;
            string path = Path.Combine(dir, file);
            if (File.Exists(path)) File.Delete(path);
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

            foreach (string plugin in Plugins)
            {
                DeleteIn(target.ExtensionsRoot, plugin + ".ail");
                DeleteIn(target.BitmapTargetDir, "et_element_" + plugin + ".bmp");
                DeleteIn(target.LegacyBitmapDir, "et_element_" + plugin + ".bmp");
            }

            log("REMOVED [" + target.Version + "] <- " + target.PluginTargetDir);
        }

        public static void ExtractPayload(string destDir)
        {
            Directory.CreateDirectory(destDir);
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("StairProInstaller.PayloadPro.zip"))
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
            string nextZip = Path.Combine(Path.GetDirectoryName(asm.Location), "PayloadPro.zip");
            if (File.Exists(nextZip))
            {
                ZipFile.ExtractToDirectory(nextZip, destDir);
                return;
            }
            throw new FileNotFoundException("Embedded PayloadPro.zip not found in installer.");
        }
    }
}
