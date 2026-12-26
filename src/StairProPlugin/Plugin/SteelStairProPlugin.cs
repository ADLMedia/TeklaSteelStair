using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using StairCore.Engines;
using StairCore.Models;
using StairCore.Output;
using StairProPlugin.Localization;
using Tekla.Structures.Geometry3d;
using Tekla.Structures.Model;
using Tekla.Structures.Model.Operations;
using Tekla.Structures.Model.UI;
using Tekla.Structures.Plugins;

namespace StairProPlugin.Plugin
{
    [Plugin("SteelStairPro")]
    [PluginUserInterface("StairProPlugin.UI.StairProPluginForm")]
    [InputObjectDependency(InputObjectDependency.DEPENDENT)]
    public class SteelStairProPlugin : PluginBase
    {
        static SteelStairProPlugin()
        {
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            {
                try
                {
                    string dir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
                    string file = Path.Combine(dir, new AssemblyName(e.Name).Name + ".dll");
                    if (File.Exists(file)) return System.Reflection.Assembly.LoadFrom(file);
                }
                catch { }
                return null;
            };
        }

        private readonly StairProPluginData _data;
        private readonly Model _model = new Model();

        public SteelStairProPlugin(StairProPluginData data) { _data = data; }

        public override List<InputDefinition> DefineInput()
        {
            string lang = UserDefaultsStore.GetLanguage();
            var list = new List<InputDefinition>();
            Picker picker = new Picker();
            Point p1 = picker.PickPoint(UiStrings.T(lang, "PickP1"));
            Point p2 = picker.PickPoint(UiStrings.T(lang, "PickP2"));
            list.Add(new InputDefinition(p1));
            list.Add(new InputDefinition(p2));
            return list;
        }

        public override bool Run(List<InputDefinition> Input)
        {
            WorkPlaneHandler wph = _model.GetWorkPlaneHandler();
            TransformationPlane saved = wph.GetCurrentTransformationPlane();
            try
            {
                if (Input == null || Input.Count < 2)
                {
                    ShowError(Say("Başlangıç ve bitiş noktaları seçilmedi.", "Start and end points were not picked."));
                    return false;
                }

                Point p1 = Input[0].GetInput() as Point;
                Point p2 = Input[1].GetInput() as Point;
                if (p1 == null || p2 == null)
                {
                    ShowError(Say("Geçersiz giriş noktaları.", "Invalid input points."));
                    return false;
                }

                // Once ust nokta secildiyse yer degistir: merdiven alttan yukari kurulur (kotlar elle girildiyse yonu kullanici belirler)
                bool customElev = (IsDefaultValue(_data.UseCustomElev) ? UserDefaultsStore.GetInt(UserDefaultsStore.Load(), "UseCustomElev", 0) : _data.UseCustomElev) == 1;
                if (!customElev && p1.Z - p2.Z > 0.1) { Point t = p1; p1 = p2; p2 = t; }

                // Secilen noktalarin kotlarini sakla -> kullanici 'Kotlari elle gir' actiginda dogrudan hazir gelsin
                UserDefaultsStore.SavePickedElevations(p1.Z, p2.Z);

                var notes = new List<string>();
                StairParameters sp = BuildParameters(p1, p2, notes);
                LogRun(p1, p2, _data, sp, notes);

                StairGeometryResult result = StairGeometryEngine.Build(sp);
                if (!result.Success)
                {
                    ShowError(Say("Geometri doğrulama hatası: ", "The stair cannot be made: ") + Join(result.Errors));
                    return false;
                }

                result.Warnings.InsertRange(0, notes);

                double dx = p2.X - p1.X, dy = p2.Y - p1.Y;
                double len = Math.Sqrt(dx * dx + dy * dy);
                Vector axisX = len < 1e-6 ? new Vector(1, 0, 0) : new Vector(dx / len, dy / len, 0);
                Vector axisY = new Vector(-axisX.Y, axisX.X, 0);
                double z0 = sp.UseCustomElevations ? sp.StartElevation : p1.Z;
                Point origin = new Point(p1.X, p1.Y, z0);
                if (sp.AnchorMode == AnchorMode.TopPoint)
                {
                    double zTopTarget = sp.UseCustomElevations ? sp.EndElevation : p2.Z;
                    origin = new Point(
                        p2.X - (axisX.X * result.TopEndPoint.X + axisY.X * result.TopEndPoint.Y),
                        p2.Y - (axisX.Y * result.TopEndPoint.X + axisY.Y * result.TopEndPoint.Y),
                        zTopTarget - result.TotalRise);
                }

                wph.SetCurrentTransformationPlane(new TransformationPlane(origin, axisX, axisY));
                int total, welds, directAsms, topAsms;
                string diag;
                int inserted = TeklaModelBuilder.Create(_model, result, out total, out welds, out directAsms, out topAsms, out diag);
                LogLine("Inserted beams=" + inserted + "/" + total + ", welds=" + welds
                    + ", TrdAsmMode=" + sp.TreadAssemblyMode + ", directAsms=" + directAsms + ", topAsms=" + topAsms + ", " + diag
                    + ", N=" + result.RiserCount + ", h=" + result.RiserHeight.ToString("0.0", CultureInfo.InvariantCulture));

                if (inserted == 0)
                {
                    ShowError(string.Format(Say("Tekla modeline hiçbir parça eklenemedi (0/{0}). Şu profillerin katalogda bulunduğunu kontrol edin: {1}",
                        "No part could be added to the model (0/{0}). Check that these profiles are in the catalog: {1}"), total, TeklaModelBuilder.FailedProfiles));
                    return false;
                }

                result.Warnings.InsertRange(0, TeklaModelBuilder.TakeIssues(inserted, total));
                if (result.Warnings.Count > 0) LogLine("Warnings: " + string.Join("; ", result.Warnings.ToArray()));

                string modeLabel = sp.TreadAssemblyMode == ComponentAssemblyMode.SubAssemblyToStringer
                    ? Say("alt-montaj", "sub-assembly")
                    : (sp.TreadAssemblyMode == ComponentAssemblyMode.SiteWelded ? Say("şantiye kaynaklı bağımsız montaj", "separate assembly, site welded") : Say("bağımsız montaj", "separate assembly"));
                string status = string.Format(CultureInfo.InvariantCulture,
                    "SteelStairPro: " + Say("{0} rıht (h={1:0.0} mm), {2} parça, {3} kaynak, {4} montaj ({5}).", "{0} risers (h={1:0.0} mm), {2} parts, {3} welds, {4} assemblies ({5})."),
                    result.RiserCount, result.RiserHeight, inserted, welds, directAsms, modeLabel);
                if (result.Warnings.Count > 0)
                    status += " | " + Join(result.Warnings);
                Operation.DisplayPrompt(status);
            }
            catch (Exception ex)
            {
                LogLine("EXCEPTION: " + ex);
                ShowError(ex.Message);
                return false;
            }
            finally
            {
                wph.SetCurrentTransformationPlane(saved);
            }
            return true;
        }

        private bool IsUnset(object v)
        {
            if (v is int) return IsDefaultValue((int)v);
            if (v is double) return IsDefaultValue((double)v);
            return IsDefaultValue(v as string ?? "");
        }

        private StairParameters BuildParameters(Point p1, Point p2, List<string> notes)
        {
            int filled;
            double dx = p2.X - p1.X, dy = p2.Y - p1.Y;
            StairParameters sp = new ParameterMapper(IsUnset).Map(_data, p1.Z, p2.Z, Math.Sqrt(dx * dx + dy * dy), notes, out filled);
            if (filled > 0) LogLine("Filled " + filled + " blank/invalid fields with defaults");
            return sp;
        }

        private static string Say(string turkish, string english) { return UserDefaultsStore.GetLanguage() == "tr" ? turkish : english; }

        private static string Join(List<string> notices)
        {
            bool tr = UserDefaultsStore.GetLanguage() == "tr";
            var l = new List<string>();
            foreach (string s in notices) l.Add(NoticeText.Localize(s, tr));
            return string.Join(" | ", l.ToArray());
        }

        private static void ShowError(string msg)
        {
            try { Operation.DisplayPrompt("SteelStairPro " + Say("HATA: ", "ERROR: ") + msg.Replace("\n", " ")); } catch { }
        }

        private static void LogRun(Point p1, Point p2, StairProPluginData d, StairParameters sp, List<string> errs)
        {
            LogLine(string.Format(CultureInfo.InvariantCulture,
                "Run P1=({0:0.#},{1:0.#},{2:0.#}) P2=({3:0.#},{4:0.#},{5:0.#}) RawCustom={6}(Z1={7:0.#},Z2={8:0.#}) CustomElev={9}({10:0.#}->{11:0.#}) AutoR={12}(raw={13}) N={14} W={15} G={16} Ls={17} TopLand={18}({19}) Sup={20} Miter={21} Cov={22} Errs={23}",
                p1.X, p1.Y, p1.Z, p2.X, p2.Y, p2.Z,
                d.UseCustomElev, d.StartElev, d.EndElev,
                sp.UseCustomElevations, sp.StartElevation, sp.EndElevation,
                sp.AutoRiserCount, d.AutoRiser,
                sp.RiserCount, sp.StairWidth, sp.Going, sp.LandingLength,
                sp.TopLandingEnabled, sp.TopLandingLength,
                sp.SupportType, sp.TreadCornerType, sp.TreadCoverEnabled, errs.Count));
        }

        private static void LogLine(string text)
        {
            try
            {
                string log = Path.Combine(Path.GetTempPath(), "SteelStairPro_run.log");
                File.AppendAllText(log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + text + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }
    }
}
