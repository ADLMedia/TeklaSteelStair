using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using StairCore.Engines;
using StairCore.Math3D;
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
    /// <summary>Merdivensiz korkuluk: platform, balkon, bosluk veya rampa kenari boyunca secilen noktalara kurulur.</summary>
    [Plugin("SteelRailing")]
    [PluginUserInterface("StairProPlugin.UI.SteelRailingForm")]
    [InputObjectDependency(InputObjectDependency.DEPENDENT)]
    public class SteelRailingPlugin : PluginBase
    {
        static SteelRailingPlugin()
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

        private readonly SteelRailingData _data;
        private readonly Model _model = new Model();

        public SteelRailingPlugin(SteelRailingData data) { _data = data; }

        public override List<InputDefinition> DefineInput()
        {
            ArrayList picked = new Picker().PickPoints(Picker.PickPointEnum.PICK_POLYGON, UiStrings.T(UserDefaultsStore.GetLanguage(), "RsPick"));
            var list = new List<InputDefinition>();
            list.Add(new InputDefinition(picked));
            return list;
        }

        public override bool Run(List<InputDefinition> Input)
        {
            string lang = UserDefaultsStore.GetLanguage();
            bool tr = lang == "tr";
            WorkPlaneHandler wph = _model.GetWorkPlaneHandler();
            TransformationPlane saved = wph.GetCurrentTransformationPlane();
            try
            {
                var picked = new List<Point>();
                ArrayList raw = Input != null && Input.Count > 0 ? Input[0].GetInput() as ArrayList : null;
                if (raw != null) foreach (object o in raw) { var q = o as Point; if (q != null) picked.Add(q); }
                if (picked.Count < 2) { Show(lang, NoticeText.Localize("Korkuluk için birbirinden farklı en az iki nokta seçin.", tr), true); return false; }

                // Yerel eksen ilk kenar boyunca: parcalarin cogu eksene paralel kalir
                Point o0 = picked[0];
                Vector x = new Vector(1, 0, 0);
                foreach (Point q in picked)
                {
                    double dx = q.X - o0.X, dy = q.Y - o0.Y, l = Math.Sqrt(dx * dx + dy * dy);
                    if (l < 1.0) continue;
                    x = new Vector(dx / l, dy / l, 0);
                    break;
                }
                Vector y = new Vector(-x.Y, x.X, 0);

                RailingRunInput run;
                StairParameters p = RailingMapper.Map(_data, IsUnset, out run);
                foreach (Point q in picked)
                {
                    double dx = q.X - o0.X, dy = q.Y - o0.Y;
                    run.Points.Add(new Point3(dx * x.X + dy * x.Y, dx * y.X + dy * y.Y, q.Z - o0.Z));
                }
                RailingMapper.SaveLine(run.Points);

                StairGeometryResult result = StandaloneRailing.Build(p, run);
                if (!result.Success)
                {
                    var err = new List<string>();
                    foreach (string e in result.Errors) err.Add(NoticeText.Localize(e, tr));
                    LogLine("Refused: " + string.Join("; ", result.Errors.ToArray()));
                    Show(lang, string.Join(" ", err.ToArray()), true);
                    return false;
                }

                wph.SetCurrentTransformationPlane(new TransformationPlane(new Point(o0.X, o0.Y, o0.Z), x, y));
                int total, welds, directAsms, topAsms;
                string diag;
                int inserted = TeklaModelBuilder.Create(_model, result, out total, out welds, out directAsms, out topAsms, out diag);
                result.Warnings.InsertRange(0, TeklaModelBuilder.TakeIssues(inserted, total));
                LogLine("Points=" + run.Points.Count + ", parts=" + inserted + "/" + total + ", welds=" + welds + ", " + diag + ", warnings=" + string.Join("; ", result.Warnings.ToArray()));

                string text = string.Format(CultureInfo.InvariantCulture, UiStrings.T(lang, "RsDoneFmt"), result.TotalRun, inserted);
                foreach (string w in result.Warnings) text += " | " + NoticeText.Localize(w, tr);
                Show(lang, text, inserted == 0);
                return inserted > 0;
            }
            catch (Exception ex)
            {
                LogLine("EXCEPTION: " + ex);
                Show(lang, ex.Message, true);
                return false;
            }
            finally
            {
                wph.SetCurrentTransformationPlane(saved);
            }
        }

        private bool IsUnset(object v)
        {
            if (v is int) return IsDefaultValue((int)v);
            if (v is double) return IsDefaultValue((double)v);
            return IsDefaultValue(v as string ?? "");
        }

        private static void Show(string lang, string msg, bool error)
        {
            try { Operation.DisplayPrompt("SteelRailing" + (error ? UiStrings.T(lang, "RsErr") : ": ") + msg.Replace("\n", " ")); } catch { }
        }

        private static void LogLine(string text)
        {
            try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "SteelRailing_run.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + text + Environment.NewLine, Encoding.UTF8); }
            catch { }
        }
    }
}
