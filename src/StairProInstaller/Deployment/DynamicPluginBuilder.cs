using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.CSharp;
using StairProInstaller.Discovery;

namespace StairProInstaller.Deployment
{
    /// <summary>
    /// v19.1, 20.0, 20.1, 21.0, 21.1, 2016, 2016i, 2017, 2017i, 2018, 2018i, 2019, 2019i,
    /// 2020, 2021, 2022, 2024, 2027+ gibi ara veya yeni Tekla surumleri icin hedef bilgisayardaki
    /// gercek Tekla Open API DLL'lerine karsi aninda yerel (native) StairProPlugin.dll derler.
    /// </summary>
    public static class DynamicPluginBuilder
    {
        private static readonly string[] RequiredTeklaDlls = new[]
        {
            "Tekla.Structures.dll",
            "Tekla.Structures.Plugins.dll",
            "Tekla.Structures.Model.dll",
            "Tekla.Structures.Dialog.dll",
            "Tekla.Structures.Datatype.dll",
            "Tekla.Structures.Catalogs.dll"
        };

        public static bool TryBuildForTarget(
            TeklaInstallation target, string payloadRoot, string outDir, Action<string> log)
        {
            string sourceDir = Path.Combine(payloadRoot, "source", "StairProPlugin");
            string resRoot = Path.Combine(payloadRoot, "source", "Resources");
            if (!Directory.Exists(sourceDir))
            {
                log("  [AutoCompile] Embedded source folder missing -> fallback to prebuilt.");
                return false;
            }

            Dictionary<string, string> teklaDlls;
            if (!LocateTeklaApiDlls(target, out teklaDlls))
            {
                log("  [AutoCompile] Tekla Open API DLLs not all found for " + target.Version + " -> fallback to " + target.PayloadKey + ".");
                return false;
            }

            string coreFolder = target.MajorNumber < 2019.0 ? "core_net40" : "core_net48";
            string coreSrc = Path.Combine(payloadRoot, coreFolder, "StairProCore.dll");
            if (!File.Exists(coreSrc))
            {
                log("  [AutoCompile] " + coreFolder + "\\StairProCore.dll missing -> fallback.");
                return false;
            }

            Directory.CreateDirectory(outDir);
            string coreDst = Path.Combine(outDir, "StairProCore.dll");
            File.Copy(coreSrc, coreDst, true);

            bool legacyDialog = DetectLegacyDialogApi(teklaDlls);

            string[] csFiles = Directory.GetFiles(sourceDir, "*.cs", SearchOption.AllDirectories);
            if (csFiles.Length == 0) return false;

            string outDll = Path.Combine(outDir, "StairProPlugin.dll");
            var cp = new CompilerParameters
            {
                GenerateExecutable = false,
                GenerateInMemory = false,
                IncludeDebugInformation = false,
                OutputAssembly = outDll
            };

            string platform = target.MajorNumber >= 2016.0 ? "x64" : "anycpu";
            string defines = legacyDialog ? "TEKLA_19" : "";
            string opts = "/optimize+ /platform:" + platform;
            if (defines.Length > 0) opts += " /define:" + defines;

            string iconsDir = Path.Combine(resRoot, "Icons");
            string schDir = Path.Combine(resRoot, "Schematics");
            var resArgs = new List<string>();
            if (Directory.Exists(iconsDir))
            {
                foreach (string png in Directory.GetFiles(iconsDir, "*.png"))
                    resArgs.Add("/resource:\"" + png + "\",StairProPlugin.UI.Resources.Icons." + Path.GetFileName(png));
            }
            if (Directory.Exists(schDir))
            {
                foreach (string png in Directory.GetFiles(schDir, "*.png"))
                    resArgs.Add("/resource:\"" + png + "\",StairProPlugin.UI.Resources.Schematics." + Path.GetFileName(png));
            }
            if (resArgs.Count > 0)
                opts += " " + string.Join(" ", resArgs.ToArray());

            cp.CompilerOptions = opts;

            // Standart .NET referanslari (Tekla 2024+ netstandard 2.0 uyumu dahil)
            cp.ReferencedAssemblies.Add("System.dll");
            cp.ReferencedAssemblies.Add("System.Core.dll");
            cp.ReferencedAssemblies.Add("System.Drawing.dll");
            cp.ReferencedAssemblies.Add("System.Windows.Forms.dll");
            string netStd = Path.Combine(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(), "netstandard.dll");
            if (File.Exists(netStd)) cp.ReferencedAssemblies.Add(netStd);
            cp.ReferencedAssemblies.Add(coreDst);
            foreach (string dllPath in teklaDlls.Values)
                cp.ReferencedAssemblies.Add(dllPath);

            var provOpts = new Dictionary<string, string> { { "CompilerVersion", "v4.0" } };
            using (var provider = new CSharpCodeProvider(provOpts))
            {
                CompilerResults results = provider.CompileAssemblyFromFile(cp, csFiles);
                if (results.Errors.HasErrors)
                {
                    string firstErr = "";
                    foreach (CompilerError err in results.Errors)
                    {
                        if (!err.IsWarning)
                        {
                            firstErr = Path.GetFileName(err.FileName) + "(" + err.Line + "): " + err.ErrorText;
                            break;
                        }
                    }
                    log("  [AutoCompile] Compile failed for " + target.Version + " (" + firstErr + ") -> fallback to " + target.PayloadKey + ".");
                    try { if (File.Exists(outDll)) File.Delete(outDll); } catch { }
                    return false;
                }
            }

            log("  [AutoCompile] Native StairProPlugin.dll compiled for Tekla " + target.Version + " (" + platform + (legacyDialog ? ", legacy-dialog" : "") + ").");
            return File.Exists(outDll);
        }

        private static bool LocateTeklaApiDlls(TeklaInstallation target, out Dictionary<string, string> found)
        {
            found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            var searchDirs = new List<string>();
            if (!string.IsNullOrEmpty(target.ProgramDir))
            {
                AddIfExists(searchDirs, Path.Combine(target.ProgramDir, @"bin\Net48Runtime"));
                AddIfExists(searchDirs, Path.Combine(target.ProgramDir, "bin"));
                AddIfExists(searchDirs, Path.Combine(target.ProgramDir, @"nt\bin\plugins"));
                AddIfExists(searchDirs, Path.Combine(target.ProgramDir, @"nt\bin"));
                AddIfExists(searchDirs, Path.Combine(target.ProgramDir, @"nt\bin\dialogs"));
            }

            foreach (string dll in RequiredTeklaDlls)
            {
                foreach (string dir in searchDirs)
                {
                    string p = Path.Combine(dir, dll);
                    if (File.Exists(p))
                    {
                        found[dll] = p;
                        break;
                    }
                }
            }

            if (found.Count < RequiredTeklaDlls.Length)
            {
                string gacRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Microsoft.NET\assembly\GAC_MSIL");
                if (Directory.Exists(gacRoot))
                {
                    string verPrefix = ((int)Math.Floor(target.MajorNumber)).ToString() + ".";
                    foreach (string dll in RequiredTeklaDlls)
                    {
                        if (found.ContainsKey(dll)) continue;
                        string asmFolder = Path.Combine(gacRoot, Path.GetFileNameWithoutExtension(dll));
                        if (!Directory.Exists(asmFolder)) continue;
                        string matched = null;
                        foreach (string sub in Directory.GetDirectories(asmFolder))
                        {
                            string candidate = Path.Combine(sub, dll);
                            if (!File.Exists(candidate)) continue;
                            string subName = Path.GetFileName(sub);
                            if (subName.IndexOf("_" + verPrefix, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                matched = candidate;
                                break;
                            }
                        }
                        if (matched != null) found[dll] = matched;
                    }
                }
            }

            return found.Count == RequiredTeklaDlls.Length;
        }

        private static bool DetectLegacyDialogApi(Dictionary<string, string> teklaDlls)
        {
            ResolveEventHandler handler = delegate(object s, ResolveEventArgs e)
            {
                try
                {
                    string n = new AssemblyName(e.Name).Name + ".dll";
                    string p;
                    if (teklaDlls.TryGetValue(n, out p) && File.Exists(p))
                        return Assembly.ReflectionOnlyLoadFrom(p);
                    return Assembly.ReflectionOnlyLoad(e.Name);
                }
                catch { return null; }
            };

            AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve += handler;
            try
            {
                Assembly dlgAsm = Assembly.ReflectionOnlyLoadFrom(teklaDlls["Tekla.Structures.Dialog.dll"]);
                Type profCat = dlgAsm.GetType("Tekla.Structures.Dialog.UIControls.ProfileCatalog");
                Type formBase = dlgAsm.GetType("Tekla.Structures.Dialog.FormBase");
                bool hasBtnText = (profCat != null && profCat.GetProperty("ButtonText") != null);
                bool hasSetFilter = (formBase != null && formBase.GetMethod("SetFilterValue", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null);
                return !(hasBtnText && hasSetFilter);
            }
            catch
            {
                return true;
            }
            finally
            {
                AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve -= handler;
            }
        }

        private static void AddIfExists(List<string> list, string dir)
        {
            if (Directory.Exists(dir)) list.Add(dir);
        }
    }
}
