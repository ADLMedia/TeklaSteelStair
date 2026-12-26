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
                    ShowError("Başlangıç ve bitiş noktaları seçilmedi.");
                    return false;
                }

                Point p1 = Input[0].GetInput() as Point;
                Point p2 = Input[1].GetInput() as Point;
                if (p1 == null || p2 == null)
                {
                    ShowError("Geçersiz giriş noktaları.");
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
                    ShowError("Geometri doğrulama hatası:\n• " + string.Join("\n• ", result.Errors.ToArray()));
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
                    ShowError("Tekla modeline hiçbir parça eklenemedi (0/" + total + "). Seçili profillerin (" +
                              sp.StringerProfile + ", " + sp.TreadFrameProfile + ", " + sp.TreadStiffenerProfile +
                              ") profil kataloğunda bulunduğunu kontrol edin.");
                    return false;
                }

                if (inserted < total)
                    result.Warnings.Insert(0, (total - inserted) + " parça oluşturulamadı; profil/malzeme kataloğunu kontrol edin: " + TeklaModelBuilder.FailedProfiles);

                string modeLabel = sp.TreadAssemblyMode == ComponentAssemblyMode.SubAssemblyToStringer
                    ? "alt-montaj"
                    : (sp.TreadAssemblyMode == ComponentAssemblyMode.SiteWelded ? "şantiye kaynaklı bağımsız montaj" : "bağımsız montaj");
                string status = string.Format(CultureInfo.InvariantCulture,
                    "SteelStairPro: {0} rıht (h={1:0.0} mm), {2} parça, {3} kaynak, {4} montaj ({5}).",
                    result.RiserCount, result.RiserHeight, inserted, welds, directAsms, modeLabel);
                if (result.Warnings.Count > 0)
                    status += " | " + string.Join(" | ", result.Warnings.ToArray());
                Operation.DisplayPrompt(status);
            }
            catch (Exception ex)
            {
                LogLine("EXCEPTION: " + ex);
                ShowError("SteelStairPro çalıştırma hatası:\n" + ex.Message);
                return false;
            }
            finally
            {
                wph.SetCurrentTransformationPlane(saved);
            }
            return true;
        }

        private const double DefaultRise = 3000.0;

        private bool IsUnset(object v)
        {
            if (v is int) return IsDefaultValue((int)v);
            if (v is double) return IsDefaultValue((double)v);
            return IsDefaultValue(v as string ?? "");
        }

        private StairParameters BuildParameters(Point p1, Point p2, List<string> notes)
        {
            var def = UserDefaultsStore.Load();
            bool riserCountMissing = !IsDefaultValue(_data.AutoRiser) && (IsDefaultValue(_data.RiserCount) || _data.RiserCount < 2);
            int filled;
            var d = BlankInputFiller.Fill(_data, def, UserDefaultsStore.GetBuiltInDefaults(), IsUnset, out filled);
            if (riserCountMissing) d.AutoRiser = 1; // adet yoksa yukseklikten hesapla
            if (filled > 0)
                LogLine("Filled " + filled + " blank/invalid fields with defaults");
            var sp = new StairParameters();

            sp.LayoutType = (StairLayoutType)(IsDefaultValue(d.Layout) ? UserDefaultsStore.GetInt(def, "Layout", 0) : d.Layout);
            sp.UseCustomElevations = (IsDefaultValue(d.UseCustomElev) ? UserDefaultsStore.GetInt(def, "UseCustomElev", 0) : d.UseCustomElev) == 1;
            sp.StartElevation = IsDefaultValue(d.StartElev) ? UserDefaultsStore.GetDouble(def, "StartElev", 0.0) : d.StartElev;
            sp.EndElevation = IsDefaultValue(d.EndElev) ? UserDefaultsStore.GetDouble(def, "EndElev", 3000.0) : d.EndElev;
            sp.AutoRiserCount = (IsDefaultValue(d.AutoRiser) ? UserDefaultsStore.GetInt(def, "AutoRiser", 1) : d.AutoRiser) == 1;
            sp.RiserCount = IsDefaultValue(d.RiserCount) ? UserDefaultsStore.GetInt(def, "RiserCount", 11) : d.RiserCount;
            sp.StairWidth = IsDefaultValue(d.StairWidth) ? UserDefaultsStore.GetDouble(def, "StairWidth", 1000.0) : d.StairWidth;
            sp.Going = IsDefaultValue(d.Going) ? UserDefaultsStore.GetDouble(def, "Going", 280.0) : d.Going;
            sp.FirstRiserExtra = IsDefaultValue(d.FirstRiserAdd) ? 0.0 : d.FirstRiserAdd; // bos = 0: eski merdivenler son girilen degeri almasin
            sp.AutoGoingFromSpan = (IsDefaultValue(d.AutoGoing) ? UserDefaultsStore.GetInt(def, "AutoGoing", 0) : d.AutoGoing) == 1;
            sp.IncludeTopTread = (IsDefaultValue(d.TopTread) ? UserDefaultsStore.GetInt(def, "TopTread", 0) : d.TopTread) == 1;
            sp.FirstFlightRisers = IsDefaultValue(d.FirstFlight) ? UserDefaultsStore.GetInt(def, "FirstFlight", 5) : d.FirstFlight;
            sp.LandingLength = IsDefaultValue(d.LandingLength) ? UserDefaultsStore.GetDouble(def, "LandingLength", 1000.0) : d.LandingLength;
            sp.FlightGap = IsDefaultValue(d.FlightGap) ? UserDefaultsStore.GetDouble(def, "FlightGap", 0.0) : d.FlightGap;
            sp.AnchorMode = (AnchorMode)(IsDefaultValue(d.AnchorMode) ? UserDefaultsStore.GetInt(def, "AnchorMode", 0) : d.AnchorMode);
            sp.SupportZGap = IsDefaultValue(d.SupportZGap) ? UserDefaultsStore.GetDouble(def, "SupportZGap", 0.0) : d.SupportZGap;
            sp.TopLandingEnabled = (IsDefaultValue(d.TopLandOn) ? UserDefaultsStore.GetInt(def, "TopLandOn", 0) : d.TopLandOn) == 1;
            sp.TopLandingLength = IsDefaultValue(d.TopLandLen) ? UserDefaultsStore.GetDouble(def, "TopLandLen", 500.0) : d.TopLandLen;

            sp.StringerType = (StringerType)(IsDefaultValue(d.StringerType) ? UserDefaultsStore.GetInt(def, "StringerType", 1) : d.StringerType);
            sp.StringerJointType = (StringerJointType)(IsDefaultValue(d.StrJoint) ? UserDefaultsStore.GetInt(def, "StrJoint", 1) : d.StrJoint);
            sp.SupportType = (SupportType)(IsDefaultValue(d.SupportType) ? UserDefaultsStore.GetInt(def, "SupportType", 1) : d.SupportType);
            sp.StringerProfile = IsDefaultValue(d.StringerProfile) ? UserDefaultsStore.GetString(def, "StringerProfile", "P200*100*2") : d.StringerProfile;
            sp.StringerMaterial = IsDefaultValue(d.StringerMaterial) ? UserDefaultsStore.GetString(def, "StringerMaterial", "S235JR") : d.StringerMaterial;
            sp.StringerRotation = (ProfileRotation)(IsDefaultValue(d.StringerRot) ? UserDefaultsStore.GetInt(def, "StringerRot", 0) : d.StringerRot);
            sp.StringerClass = IsDefaultValue(d.StringerClass) ? UserDefaultsStore.GetString(def, "StringerClass", "11") : d.StringerClass;
            sp.StringerName = IsDefaultValue(d.StringerName) ? UserDefaultsStore.GetString(def, "StringerName", "ŞASİ") : d.StringerName;
            sp.StringerPartPrefix = IsDefaultValue(d.StrPartPre) ? UserDefaultsStore.GetString(def, "StrPartPre", "PLK") : d.StrPartPre;
            sp.StringerPartStart = IsDefaultValue(d.StrPartNo) ? UserDefaultsStore.GetInt(def, "StrPartNo", 1) : d.StrPartNo;
            sp.StringerAsmPrefix = IsDefaultValue(d.StrAsmPre) ? UserDefaultsStore.GetString(def, "StrAsmPre", "MR") : d.StrAsmPre;
            sp.StringerAsmStart = IsDefaultValue(d.StrAsmNo) ? UserDefaultsStore.GetInt(def, "StrAsmNo", 1) : d.StrAsmNo;

            sp.PedestalProfile = IsDefaultValue(d.PedestalProfile) ? UserDefaultsStore.GetString(def, "PedestalProfile", "P200*100*2") : d.PedestalProfile;
            sp.PedestalMaterial = IsDefaultValue(d.PedestalMaterial) ? UserDefaultsStore.GetString(def, "PedestalMaterial", "S235JR") : d.PedestalMaterial;
            sp.PedestalRotation = (ProfileRotation)(IsDefaultValue(d.PedestalRot) ? UserDefaultsStore.GetInt(def, "PedestalRot", 0) : d.PedestalRot);
            sp.PedestalClass = IsDefaultValue(d.PedestalClass) ? UserDefaultsStore.GetString(def, "PedestalClass", "5") : d.PedestalClass;
            sp.PedestalName = IsDefaultValue(d.PedestalName) ? UserDefaultsStore.GetString(def, "PedestalName", "AYAK") : d.PedestalName;
            sp.PedestalPartPrefix = IsDefaultValue(d.PedPartPre) ? UserDefaultsStore.GetString(def, "PedPartPre", "A") : d.PedPartPre;
            sp.PedestalPartStart = IsDefaultValue(d.PedPartNo) ? UserDefaultsStore.GetInt(def, "PedPartNo", 1) : d.PedPartNo;

            sp.ColumnMode = (ColumnPlacementMode)(IsDefaultValue(d.ColMode) ? UserDefaultsStore.GetInt(def, "ColMode", 0) : d.ColMode);
            sp.ColumnBaseOffset = IsDefaultValue(d.ColBaseOff) ? UserDefaultsStore.GetDouble(def, "ColBaseOff", 0.0) : d.ColBaseOff;
            sp.ColumnProfile = IsDefaultValue(d.ColProf) ? UserDefaultsStore.GetString(def, "ColProf", "P100*100*4") : d.ColProf;
            sp.ColumnMaterial = IsDefaultValue(d.ColMat) ? UserDefaultsStore.GetString(def, "ColMat", "S235JR") : d.ColMat;
            sp.ColumnRotation = (ProfileRotation)(IsDefaultValue(d.ColRot) ? UserDefaultsStore.GetInt(def, "ColRot", 0) : d.ColRot);
            sp.ColumnClass = IsDefaultValue(d.ColCls) ? UserDefaultsStore.GetString(def, "ColCls", "4") : d.ColCls;
            sp.ColumnName = IsDefaultValue(d.ColName) ? UserDefaultsStore.GetString(def, "ColName", "KOLON") : d.ColName;
            sp.ColumnPartPrefix = IsDefaultValue(d.ColPartPre) ? UserDefaultsStore.GetString(def, "ColPartPre", "KL") : d.ColPartPre;
            sp.ColumnPartStart = IsDefaultValue(d.ColPartNo) ? UserDefaultsStore.GetInt(def, "ColPartNo", 1) : d.ColPartNo;
            sp.ColumnAsmPrefix = IsDefaultValue(d.ColAsmPre) ? UserDefaultsStore.GetString(def, "ColAsmPre", "KLN") : d.ColAsmPre;
            sp.ColumnAsmStart = IsDefaultValue(d.ColAsmNo) ? UserDefaultsStore.GetInt(def, "ColAsmNo", 1) : d.ColAsmNo;

            sp.SeatPlateThickness = IsDefaultValue(d.SeatPlateThk) ? UserDefaultsStore.GetDouble(def, "SeatPlateThk", 10.0) : d.SeatPlateThk;
            sp.SeatPlateChamfer = IsDefaultValue(d.SeatPlateChm) ? UserDefaultsStore.GetDouble(def, "SeatPlateChm", 20.0) : d.SeatPlateChm;
            sp.SeatPlateGap = IsDefaultValue(d.SeatPlateGap) ? UserDefaultsStore.GetDouble(def, "SeatPlateGap", 2.0) : d.SeatPlateGap;

            sp.StringerEdgeOffset = IsDefaultValue(d.EdgeOffset) ? UserDefaultsStore.GetDouble(def, "EdgeOffset", 0.0) : d.EdgeOffset;
            sp.PlateThickness = IsDefaultValue(d.PlateThickness) ? UserDefaultsStore.GetDouble(def, "PlateThickness", 10.0) : d.PlateThickness;
            sp.PlateWidth = IsDefaultValue(d.PlateWidth) ? UserDefaultsStore.GetDouble(def, "PlateWidth", 280.0) : d.PlateWidth;
            sp.PlateTopMargin = IsDefaultValue(d.PlateTopProj) ? UserDefaultsStore.GetDouble(def, "PlateTopProj", 45.0) : d.PlateTopProj;
            sp.PlateWaistHeight = IsDefaultValue(d.PlateWaist) ? UserDefaultsStore.GetDouble(def, "PlateWaist", 80.0) : d.PlateWaist;
            sp.PlateStartStyle = (PlateStartEndStyle)(IsDefaultValue(d.PlStartSty) ? UserDefaultsStore.GetInt(def, "PlStartSty", 0) : d.PlStartSty);
            sp.PlateStartExt = IsDefaultValue(d.PlStartExt) ? UserDefaultsStore.GetDouble(def, "PlStartExt", 150.0) : d.PlStartExt;
            sp.PlateStartZOffset = IsDefaultValue(d.PlStartZOff) ? UserDefaultsStore.GetDouble(def, "PlStartZOff", 0.0) : d.PlStartZOff;
            sp.PlateEndStyle = (PlateTopEndStyle)(IsDefaultValue(d.PlEndSty) ? UserDefaultsStore.GetInt(def, "PlEndSty", 0) : d.PlEndSty);
            sp.PlateEndExt = IsDefaultValue(d.PlEndExt) ? UserDefaultsStore.GetDouble(def, "PlEndExt", 150.0) : d.PlEndExt;
            sp.PlateNotchDepth = IsDefaultValue(d.PlNotchH) ? UserDefaultsStore.GetDouble(def, "PlNotchH", 120.0) : d.PlNotchH;
            sp.PlateEndZOffset = IsDefaultValue(d.PlEndZOff) ? UserDefaultsStore.GetDouble(def, "PlEndZOff", 0.0) : d.PlEndZOff;

            sp.StringerBottomConn = (StringerBottomConnType)(IsDefaultValue(d.BasePltOn) ? UserDefaultsStore.GetInt(def, "BasePltOn", 0) : d.BasePltOn);
            sp.StringerTopConn = (StringerTopConnType)(IsDefaultValue(d.StrTopConn) ? UserDefaultsStore.GetInt(def, "StrTopConn", 0) : d.StrTopConn);
            sp.BasePlateThickness = IsDefaultValue(d.BasePltThk) ? UserDefaultsStore.GetDouble(def, "BasePltThk", 12.0) : d.BasePltThk;
            sp.BasePlateWidth = IsDefaultValue(d.BasePltW) ? UserDefaultsStore.GetDouble(def, "BasePltW", 200.0) : d.BasePltW;
            sp.BasePlateLength = IsDefaultValue(d.BasePltL) ? UserDefaultsStore.GetDouble(def, "BasePltL", 250.0) : d.BasePltL;
            sp.BasePlateMaterial = IsDefaultValue(d.BpMat) ? UserDefaultsStore.GetString(def, "BpMat", "S235JR") : d.BpMat;
            sp.BasePlateClass = IsDefaultValue(d.BpCls) ? UserDefaultsStore.GetString(def, "BpCls", "3") : d.BpCls;
            sp.BasePlateName = IsDefaultValue(d.BpName) ? UserDefaultsStore.GetString(def, "BpName", "TABAN_PL") : d.BpName;
            sp.BasePlatePartPrefix = IsDefaultValue(d.BpPre) ? UserDefaultsStore.GetString(def, "BpPre", "TP") : d.BpPre;
            sp.BasePlatePartStart = IsDefaultValue(d.BpNo) ? UserDefaultsStore.GetInt(def, "BpNo", 1) : d.BpNo;

            sp.ColumnBasePlateEnabled = (IsDefaultValue(d.ColBpOn) ? UserDefaultsStore.GetInt(def, "ColBpOn", 0) : d.ColBpOn) == 1;
            sp.ColumnBasePlateThickness = IsDefaultValue(d.ColBpThk) ? UserDefaultsStore.GetDouble(def, "ColBpThk", 15.0) : d.ColBpThk;
            sp.ColumnBasePlateWidth = IsDefaultValue(d.ColBpW) ? UserDefaultsStore.GetDouble(def, "ColBpW", 220.0) : d.ColBpW;
            sp.ColumnBasePlateLength = IsDefaultValue(d.ColBpL) ? UserDefaultsStore.GetDouble(def, "ColBpL", 220.0) : d.ColBpL;
            sp.ColumnBasePlateMaterial = IsDefaultValue(d.ColBpMat) ? UserDefaultsStore.GetString(def, "ColBpMat", "S235JR") : d.ColBpMat;
            sp.ColumnBasePlateClass = IsDefaultValue(d.ColBpCls) ? UserDefaultsStore.GetString(def, "ColBpCls", "3") : d.ColBpCls;
            sp.ColumnBasePlateName = IsDefaultValue(d.ColBpName) ? UserDefaultsStore.GetString(def, "ColBpName", "KOLON_TP") : d.ColBpName;
            sp.ColumnBasePlatePartPrefix = IsDefaultValue(d.ColBpPre) ? UserDefaultsStore.GetString(def, "ColBpPre", "KTP") : d.ColBpPre;
            sp.ColumnBasePlatePartStart = IsDefaultValue(d.ColBpNo) ? UserDefaultsStore.GetInt(def, "ColBpNo", 1) : d.ColBpNo;

            sp.ClipAngleProfile = IsDefaultValue(d.AngProf) ? UserDefaultsStore.GetString(def, "AngProf", "L80*80*8") : d.AngProf;
            sp.ClipAngleLength = IsDefaultValue(d.AngLen) ? UserDefaultsStore.GetDouble(def, "AngLen", 200.0) : d.AngLen;
            sp.ClipAngleMaterial = IsDefaultValue(d.AngMat) ? UserDefaultsStore.GetString(def, "AngMat", "S235JR") : d.AngMat;
            sp.ClipAngleClass = IsDefaultValue(d.AngCls) ? UserDefaultsStore.GetString(def, "AngCls", "6") : d.AngCls;
            sp.ClipAngleName = IsDefaultValue(d.AngName) ? UserDefaultsStore.GetString(def, "AngName", "KOSEBENT") : d.AngName;
            sp.ClipAnglePartPrefix = IsDefaultValue(d.AngPre) ? UserDefaultsStore.GetString(def, "AngPre", "KS") : d.AngPre;
            sp.ClipAnglePartStart = IsDefaultValue(d.AngNo) ? UserDefaultsStore.GetInt(def, "AngNo", 1) : d.AngNo;

            sp.BoltMode = (BoltCreationMode)(IsDefaultValue(d.BoltMode) ? UserDefaultsStore.GetInt(def, "BoltMode", 1) : d.BoltMode);
            sp.BoltStandard = IsDefaultValue(d.BoltStd) ? UserDefaultsStore.GetString(def, "BoltStd", "8.8XOX") : d.BoltStd;
            sp.BoltDiameter = IsDefaultValue(d.BoltDia) ? UserDefaultsStore.GetDouble(def, "BoltDia", 16.0) : d.BoltDia;
            sp.BoltTolerance = IsDefaultValue(d.BoltTol) ? UserDefaultsStore.GetDouble(def, "BoltTol", 2.0) : d.BoltTol;
            sp.BoltDistX = IsDefaultValue(d.BoltDistX) ? UserDefaultsStore.GetString(def, "BoltDistX", "140") : d.BoltDistX;
            sp.BoltDistY = IsDefaultValue(d.BoltDistY) ? UserDefaultsStore.GetString(def, "BoltDistY", "120") : d.BoltDistY;
            sp.BoltDeleteList = IsDefaultValue(d.BoltDel) ? UserDefaultsStore.GetString(def, "BoltDel", "") : (d.BoltDel ?? "");
            sp.ColumnBoltDistX = IsDefaultValue(d.ColBoltX) ? UserDefaultsStore.GetString(def, "ColBoltX", "140") : d.ColBoltX;
            sp.ColumnBoltDistY = IsDefaultValue(d.ColBoltY) ? UserDefaultsStore.GetString(def, "ColBoltY", "140") : d.ColBoltY;
            sp.ColumnBoltDeleteList = IsDefaultValue(d.ColBoltDel) ? UserDefaultsStore.GetString(def, "ColBoltDel", "") : (d.ColBoltDel ?? "");

            sp.TreadType = (TreadType)(IsDefaultValue(d.TreadType) ? UserDefaultsStore.GetInt(def, "TreadType", 0) : d.TreadType);
            sp.TreadCornerType = (CornerJointType)(IsDefaultValue(d.TreadCorner) ? UserDefaultsStore.GetInt(def, "TreadCorner", 1) : d.TreadCorner);
            sp.WinderStiffDir = (StiffenerDirection)(IsDefaultValue(d.WinderStiffDir) ? UserDefaultsStore.GetInt(def, "WinderStiffDir", 0) : d.WinderStiffDir);
            sp.TreadFrameProfile = IsDefaultValue(d.TreadProfile) ? UserDefaultsStore.GetString(def, "TreadProfile", "P40*40*2") : d.TreadProfile;
            sp.TreadMaterial = IsDefaultValue(d.TreadMaterial) ? UserDefaultsStore.GetString(def, "TreadMaterial", "S235JR") : d.TreadMaterial;
            sp.TreadFrameRotation = (ProfileRotation)(IsDefaultValue(d.TreadRot) ? UserDefaultsStore.GetInt(def, "TreadRot", 0) : d.TreadRot);
            sp.TreadClass = IsDefaultValue(d.TreadClass) ? UserDefaultsStore.GetString(def, "TreadClass", "86") : d.TreadClass;
            sp.TreadName = IsDefaultValue(d.TreadName) ? UserDefaultsStore.GetString(def, "TreadName", "BASAMAK") : d.TreadName;
            sp.TreadPartPrefix = IsDefaultValue(d.TrdPartPre) ? UserDefaultsStore.GetString(def, "TrdPartPre", "PLK") : d.TrdPartPre;
            sp.TreadPartStart = IsDefaultValue(d.TrdPartNo) ? UserDefaultsStore.GetInt(def, "TrdPartNo", 1) : d.TrdPartNo;
            sp.TreadAsmPrefix = IsDefaultValue(d.TrdAsmPre) ? UserDefaultsStore.GetString(def, "TrdAsmPre", "HOP") : d.TrdAsmPre;
            sp.TreadAsmStart = IsDefaultValue(d.TrdAsmNo) ? UserDefaultsStore.GetInt(def, "TrdAsmNo", 1) : d.TrdAsmNo;

            sp.TreadStiffenerProfile = IsDefaultValue(d.StiffProfile) ? UserDefaultsStore.GetString(def, "StiffProfile", "P40*40*2") : d.StiffProfile;
            sp.TreadStiffenerMaterial = IsDefaultValue(d.StiffMaterial) ? UserDefaultsStore.GetString(def, "StiffMaterial", "S235JR") : d.StiffMaterial;
            sp.TreadStiffenerRotation = (ProfileRotation)(IsDefaultValue(d.StiffRot) ? UserDefaultsStore.GetInt(def, "StiffRot", 0) : d.StiffRot);
            sp.TreadStiffenerClass = IsDefaultValue(d.StiffClass) ? UserDefaultsStore.GetString(def, "StiffClass", "86") : d.StiffClass;
            sp.TreadStiffenerName = IsDefaultValue(d.StiffName) ? UserDefaultsStore.GetString(def, "StiffName", "KAYIT") : d.StiffName;
            sp.StiffPartPrefix = IsDefaultValue(d.StfPartPre) ? UserDefaultsStore.GetString(def, "StfPartPre", "K") : d.StfPartPre;
            sp.StiffPartStart = IsDefaultValue(d.StfPartNo) ? UserDefaultsStore.GetInt(def, "StfPartNo", 1) : d.StfPartNo;
            sp.TreadStiffenerCount = IsDefaultValue(d.StiffCount) ? UserDefaultsStore.GetInt(def, "StiffCount", 2) : d.StiffCount;
            sp.TreadNosing = IsDefaultValue(d.TreadNosing) ? UserDefaultsStore.GetDouble(def, "TreadNosing", 0.0) : d.TreadNosing;
            sp.TreadSideGap = IsDefaultValue(d.TrdSideGap) ? UserDefaultsStore.GetDouble(def, "TrdSideGap", 0.0) : d.TrdSideGap;
            int asmModeRaw = IsDefaultValue(d.TrdAsmMode) ? UserDefaultsStore.GetInt(def, "TrdAsmMode", 0) : d.TrdAsmMode;
            if (asmModeRaw < 0 || asmModeRaw > 2) asmModeRaw = 0;
            sp.TreadAssemblyMode = (ComponentAssemblyMode)asmModeRaw;
            sp.UBentThickness = IsDefaultValue(d.UBentThick) ? UserDefaultsStore.GetDouble(def, "UBentThick", 10.0) : d.UBentThick;
            sp.UBentFrontLip = IsDefaultValue(d.UBentFront) ? UserDefaultsStore.GetDouble(def, "UBentFront", 40.0) : d.UBentFront;
            sp.UBentBackLip = IsDefaultValue(d.UBentBack) ? UserDefaultsStore.GetDouble(def, "UBentBack", 40.0) : d.UBentBack;

            sp.TreadCoverEnabled = (IsDefaultValue(d.TreadCoverOn) ? UserDefaultsStore.GetInt(def, "TreadCoverOn", 0) : d.TreadCoverOn) == 1;
            sp.TreadCoverThickness = IsDefaultValue(d.TreadCoverThk) ? UserDefaultsStore.GetDouble(def, "TreadCoverThk", 2.0) : d.TreadCoverThk;
            sp.TreadCoverEdgeGap = IsDefaultValue(d.TreadCoverGap) ? UserDefaultsStore.GetDouble(def, "TreadCoverGap", 5.0) : d.TreadCoverGap;
            sp.TreadCoverMaterial = IsDefaultValue(d.TCovMat) ? UserDefaultsStore.GetString(def, "TCovMat", "S235JR") : d.TCovMat;
            sp.TreadCoverClass = IsDefaultValue(d.TCovCls) ? UserDefaultsStore.GetString(def, "TCovCls", "86") : d.TCovCls;
            sp.TreadCoverName = IsDefaultValue(d.TCovName) ? UserDefaultsStore.GetString(def, "TCovName", "BASAMAK_SAC") : d.TCovName;
            sp.TreadCoverPartPrefix = IsDefaultValue(d.TCovPre) ? UserDefaultsStore.GetString(def, "TCovPre", "PLK") : d.TCovPre;
            sp.TreadCoverPartStart = IsDefaultValue(d.TCovNo) ? UserDefaultsStore.GetInt(def, "TCovNo", 1) : d.TCovNo;

            // Ara Sahanlik
            sp.LandingCornerType = (CornerJointType)(IsDefaultValue(d.LandCorner) ? UserDefaultsStore.GetInt(def, "LandCorner", 1) : d.LandCorner);
            sp.LandingFrameProfile = IsDefaultValue(d.LandProfile) ? UserDefaultsStore.GetString(def, "LandProfile", "PL10*180") : d.LandProfile;
            sp.LandingMaterial = IsDefaultValue(d.LandMaterial) ? UserDefaultsStore.GetString(def, "LandMaterial", "S235JR") : d.LandMaterial;
            sp.LandingFrameRotation = (ProfileRotation)(IsDefaultValue(d.LandRot) ? UserDefaultsStore.GetInt(def, "LandRot", 0) : d.LandRot);
            sp.LandingClass = IsDefaultValue(d.LandClass) ? UserDefaultsStore.GetString(def, "LandClass", "95") : d.LandClass;
            sp.LandingName = IsDefaultValue(d.LandName) ? UserDefaultsStore.GetString(def, "LandName", "SAHANLIK") : d.LandName;
            sp.LandingPartPrefix = IsDefaultValue(d.LndPartPre) ? UserDefaultsStore.GetString(def, "LndPartPre", "P") : d.LndPartPre;
            sp.LandingPartStart = IsDefaultValue(d.LndPartNo) ? UserDefaultsStore.GetInt(def, "LndPartNo", 1) : d.LndPartNo;
            sp.LandingAsmPrefix = IsDefaultValue(d.LndAsmPre) ? UserDefaultsStore.GetString(def, "LndAsmPre", "HOP") : d.LndAsmPre;
            sp.LandingAsmStart = IsDefaultValue(d.LndAsmNo) ? UserDefaultsStore.GetInt(def, "LndAsmNo", 1) : d.LndAsmNo;

            sp.LandingStiffProfile = IsDefaultValue(d.LStfProfile) ? UserDefaultsStore.GetString(def, "LStfProfile", "P40*40*2") : d.LStfProfile;
            sp.LandingStiffMaterial = IsDefaultValue(d.LStfMaterial) ? UserDefaultsStore.GetString(def, "LStfMaterial", "S235JR") : d.LStfMaterial;
            sp.LandingStiffRotation = (ProfileRotation)(IsDefaultValue(d.LStfRot) ? UserDefaultsStore.GetInt(def, "LStfRot", 0) : d.LStfRot);
            sp.LandingStiffClass = IsDefaultValue(d.LStfClass) ? UserDefaultsStore.GetString(def, "LStfClass", "95") : d.LStfClass;
            sp.LandingStiffName = IsDefaultValue(d.LStfName) ? UserDefaultsStore.GetString(def, "LStfName", "SH_KAYIT") : d.LStfName;
            sp.LandingStiffPartPrefix = IsDefaultValue(d.LStfPartPre) ? UserDefaultsStore.GetString(def, "LStfPartPre", "P") : d.LStfPartPre;
            sp.LandingStiffPartStart = IsDefaultValue(d.LStfPartNo) ? UserDefaultsStore.GetInt(def, "LStfPartNo", 1) : d.LStfPartNo;
            sp.LandingStiffCount = IsDefaultValue(d.LStfCount) ? UserDefaultsStore.GetInt(def, "LStfCount", 3) : d.LStfCount;
            sp.LandingStiffDir = (StiffenerDirection)(IsDefaultValue(d.LStfDir) ? UserDefaultsStore.GetInt(def, "LStfDir", 1) : d.LStfDir);

            sp.LandingPlateEnabled = (IsDefaultValue(d.LandPlateOn) ? UserDefaultsStore.GetInt(def, "LandPlateOn", 0) : d.LandPlateOn) == 1;
            sp.LandingPlateThickness = IsDefaultValue(d.LandPlateThk) ? UserDefaultsStore.GetDouble(def, "LandPlateThk", 6.0) : d.LandPlateThk;
            sp.LandingPlateEdgeGap = IsDefaultValue(d.LandPlateGap) ? UserDefaultsStore.GetDouble(def, "LandPlateGap", 0.0) : d.LandPlateGap;
            sp.LandingPlateMaterial = IsDefaultValue(d.LPltMat) ? UserDefaultsStore.GetString(def, "LPltMat", "S235JR") : d.LPltMat;
            sp.LandingPlateClass = IsDefaultValue(d.LPltCls) ? UserDefaultsStore.GetString(def, "LPltCls", "95") : d.LPltCls;
            sp.LandingPlateName = IsDefaultValue(d.LPltName) ? UserDefaultsStore.GetString(def, "LPltName", "SAHANLIK_SAC") : d.LPltName;
            sp.LandingPlatePartPrefix = IsDefaultValue(d.LPltPre) ? UserDefaultsStore.GetString(def, "LPltPre", "PLK") : d.LPltPre;
            sp.LandingPlatePartStart = IsDefaultValue(d.LPltNo) ? UserDefaultsStore.GetInt(def, "LPltNo", 1) : d.LPltNo;

            // Ust Sahanlik (Bagimsiz)
            sp.TopLandingCornerType = (CornerJointType)(IsDefaultValue(d.TLndCorner) ? UserDefaultsStore.GetInt(def, "TLndCorner", 1) : d.TLndCorner);
            sp.TopLandingFrameProfile = IsDefaultValue(d.TLndProf) ? UserDefaultsStore.GetString(def, "TLndProf", "PL10*180") : d.TLndProf;
            sp.TopLandingMaterial = IsDefaultValue(d.TLndMat) ? UserDefaultsStore.GetString(def, "TLndMat", "S235JR") : d.TLndMat;
            sp.TopLandingFrameRotation = (ProfileRotation)(IsDefaultValue(d.TLndRot) ? UserDefaultsStore.GetInt(def, "TLndRot", 0) : d.TLndRot);
            sp.TopLandingClass = IsDefaultValue(d.TLndCls) ? UserDefaultsStore.GetString(def, "TLndCls", "95") : d.TLndCls;
            sp.TopLandingName = IsDefaultValue(d.TLndName) ? UserDefaultsStore.GetString(def, "TLndName", "UST_SAHANLIK") : d.TLndName;
            sp.TopLandingPartPrefix = IsDefaultValue(d.TLndPartPre) ? UserDefaultsStore.GetString(def, "TLndPartPre", "P") : d.TLndPartPre;
            sp.TopLandingPartStart = IsDefaultValue(d.TLndPartNo) ? UserDefaultsStore.GetInt(def, "TLndPartNo", 1) : d.TLndPartNo;
            sp.TopLandingAsmPrefix = IsDefaultValue(d.TLndAsmPre) ? UserDefaultsStore.GetString(def, "TLndAsmPre", "HOP") : d.TLndAsmPre;
            sp.TopLandingAsmStart = IsDefaultValue(d.TLndAsmNo) ? UserDefaultsStore.GetInt(def, "TLndAsmNo", 1) : d.TLndAsmNo;

            sp.TopLandingStiffProfile = IsDefaultValue(d.TLStfProf) ? UserDefaultsStore.GetString(def, "TLStfProf", "P40*40*2") : d.TLStfProf;
            sp.TopLandingStiffMaterial = IsDefaultValue(d.TLStfMat) ? UserDefaultsStore.GetString(def, "TLStfMat", "S235JR") : d.TLStfMat;
            sp.TopLandingStiffRotation = (ProfileRotation)(IsDefaultValue(d.TLStfRot) ? UserDefaultsStore.GetInt(def, "TLStfRot", 0) : d.TLStfRot);
            sp.TopLandingStiffClass = IsDefaultValue(d.TLStfCls) ? UserDefaultsStore.GetString(def, "TLStfCls", "95") : d.TLStfCls;
            sp.TopLandingStiffName = IsDefaultValue(d.TLStfName) ? UserDefaultsStore.GetString(def, "TLStfName", "USH_KAYIT") : d.TLStfName;
            sp.TopLandingStiffPartPrefix = IsDefaultValue(d.TLStfPre) ? UserDefaultsStore.GetString(def, "TLStfPre", "P") : d.TLStfPre;
            sp.TopLandingStiffPartStart = IsDefaultValue(d.TLStfNo) ? UserDefaultsStore.GetInt(def, "TLStfNo", 1) : d.TLStfNo;
            sp.TopLandingStiffCount = IsDefaultValue(d.TLStfCnt) ? UserDefaultsStore.GetInt(def, "TLStfCnt", 3) : d.TLStfCnt;
            sp.TopLandingStiffDir = (StiffenerDirection)(IsDefaultValue(d.TLStfDir) ? UserDefaultsStore.GetInt(def, "TLStfDir", 1) : d.TLStfDir);

            sp.TopLandingPlateEnabled = (IsDefaultValue(d.TLPltOn) ? UserDefaultsStore.GetInt(def, "TLPltOn", 0) : d.TLPltOn) == 1;
            sp.TopLandingPlateThickness = IsDefaultValue(d.TLPltThk) ? UserDefaultsStore.GetDouble(def, "TLPltThk", 6.0) : d.TLPltThk;
            sp.TopLandingPlateEdgeGap = IsDefaultValue(d.TLPltGap) ? UserDefaultsStore.GetDouble(def, "TLPltGap", 0.0) : d.TLPltGap;
            sp.TopLandingPlateMaterial = IsDefaultValue(d.TLPltMat) ? UserDefaultsStore.GetString(def, "TLPltMat", "S235JR") : d.TLPltMat;
            sp.TopLandingPlateClass = IsDefaultValue(d.TLPltCls) ? UserDefaultsStore.GetString(def, "TLPltCls", "95") : d.TLPltCls;
            sp.TopLandingPlateName = IsDefaultValue(d.TLPltName) ? UserDefaultsStore.GetString(def, "TLPltName", "UST_SH_SAC") : d.TLPltName;
            sp.TopLandingPlatePartPrefix = IsDefaultValue(d.TLPltPre) ? UserDefaultsStore.GetString(def, "TLPltPre", "PLK") : d.TLPltPre;
            sp.TopLandingPlatePartStart = IsDefaultValue(d.TLPltNo) ? UserDefaultsStore.GetInt(def, "TLPltNo", 1) : d.TLPltNo;

            // Korkuluk V2.0 Profesyonel (SteelStairPro)
            sp.RailingSide = RailingSideMode.None;
            sp.RailingLeftConfig = (RailingSideConfig)(IsDefaultValue(d.RlLeftMode) ? UserDefaultsStore.GetInt(def, "RlLeftMode", 1) : d.RlLeftMode);
            sp.RailingRightConfig = (RailingSideConfig)(IsDefaultValue(d.RlRightMode) ? UserDefaultsStore.GetInt(def, "RlRightMode", 1) : d.RlRightMode);
            sp.RailingTransitionMode = (RailingTransitionMode)(IsDefaultValue(d.RlTransMode) ? UserDefaultsStore.GetInt(def, "RlTransMode", 0) : d.RlTransMode);
            sp.RailingStartOffset = IsDefaultValue(d.RlStartOff) ? UserDefaultsStore.GetDouble(def, "RlStartOff", 60.0) : d.RlStartOff;
            sp.RailingEndOffset = IsDefaultValue(d.RlEndOff) ? UserDefaultsStore.GetDouble(def, "RlEndOff", 60.0) : d.RlEndOff;
            sp.RailingPostSpacingMode = (RailingPostSpacingMode)(IsDefaultValue(d.RlSpcMode) ? UserDefaultsStore.GetInt(def, "RlSpcMode", 0) : d.RlSpcMode);
            sp.RailingFixedPostCount = IsDefaultValue(d.RlFixCnt) ? UserDefaultsStore.GetInt(def, "RlFixCnt", 3) : d.RlFixCnt;
            sp.RailingPostEveryNTreads = IsDefaultValue(d.RlEveryNTrd) ? UserDefaultsStore.GetInt(def, "RlEveryNTrd", 3) : d.RlEveryNTrd;
            sp.RailingPostSpacingList = IsDefaultValue(d.RlSpcList) ? UserDefaultsStore.GetString(def, "RlSpcList", "") : (d.RlSpcList ?? "");
            sp.RailingPostStyle = (RailingPostStyle)(IsDefaultValue(d.RlPostStyle) ? UserDefaultsStore.GetInt(def, "RlPostStyle", 0) : d.RlPostStyle);
            sp.RailingTwinGap = IsDefaultValue(d.RlTwinGap) ? UserDefaultsStore.GetDouble(def, "RlTwinGap", 20.0) : d.RlTwinGap;
            sp.RailingPostRotation = (ProfileRotation)(IsDefaultValue(d.RlPostRot) ? UserDefaultsStore.GetInt(def, "RlPostRot", 0) : d.RlPostRot);
            sp.RailingTopRotation = (ProfileRotation)(IsDefaultValue(d.RlTopRot) ? UserDefaultsStore.GetInt(def, "RlTopRot", 0) : d.RlTopRot);
            sp.RailingMidRotation = (ProfileRotation)(IsDefaultValue(d.RlMidRot) ? UserDefaultsStore.GetInt(def, "RlMidRot", 0) : d.RlMidRot);
            sp.RailingBalusterRotation = (ProfileRotation)(IsDefaultValue(d.RlBalRot) ? UserDefaultsStore.GetInt(def, "RlBalRot", 0) : d.RlBalRot);
            sp.RailingLandingMount = (RailingLandingMountType)(IsDefaultValue(d.RlLandMount) ? UserDefaultsStore.GetInt(def, "RlLandMount", 0) : d.RlLandMount);
            sp.RailingTopBaseCover = (IsDefaultValue(d.RlBpCover) ? UserDefaultsStore.GetInt(def, "RlBpCover", 0) : d.RlBpCover) == 1;
            sp.RailingRailMountStyle = (RailingRailMountStyle)(IsDefaultValue(d.RlRailMount) ? UserDefaultsStore.GetInt(def, "RlRailMount", 0) : d.RlRailMount);
            sp.RailingBottomRailEnabled = (IsDefaultValue(d.RlBotRailOn) ? UserDefaultsStore.GetInt(def, "RlBotRailOn", 0) : d.RlBotRailOn) == 1;
            sp.RailingBottomRailClearance = IsDefaultValue(d.RlBotClear) ? UserDefaultsStore.GetDouble(def, "RlBotClear", 100.0) : d.RlBotClear;
            sp.RailingMidHeightsList = IsDefaultValue(d.RlMidHList) ? UserDefaultsStore.GetString(def, "RlMidHList", "") : (d.RlMidHList ?? "");
            sp.RailingGrabRailEnabled = (IsDefaultValue(d.RlGrabOn) ? UserDefaultsStore.GetInt(def, "RlGrabOn", 0) : d.RlGrabOn) == 1;
            sp.RailingGrabRailProfile = IsDefaultValue(d.RlGrabProf) ? UserDefaultsStore.GetString(def, "RlGrabProf", "D33.7*2.6") : d.RlGrabProf;
            sp.RailingGrabRailOffset = IsDefaultValue(d.RlGrabOff) ? UserDefaultsStore.GetDouble(def, "RlGrabOff", 65.0) : d.RlGrabOff;
            sp.RailingGrabRailZOffset = IsDefaultValue(d.RlGrabZOff) ? UserDefaultsStore.GetDouble(def, "RlGrabZOff", -50.0) : d.RlGrabZOff;
            sp.RailingEndCapsEnabled = (IsDefaultValue(d.RlEndCaps) ? UserDefaultsStore.GetInt(def, "RlEndCaps", 0) : d.RlEndCaps) == 1;
            sp.RailingBalustersPerStep = IsDefaultValue(d.RlBalPerStp) ? UserDefaultsStore.GetInt(def, "RlBalPerStp", 2) : d.RlBalPerStp;
            sp.RailingPanelFrameProfile = IsDefaultValue(d.RlPanFrmPrf) ? UserDefaultsStore.GetString(def, "RlPanFrmPrf", "P25*25*2") : d.RlPanFrmPrf;
            sp.RailingPanelThickness = IsDefaultValue(d.RlPanThk) ? UserDefaultsStore.GetDouble(def, "RlPanThk", 12.0) : d.RlPanThk;
            sp.RailingPanelMaterial = IsDefaultValue(d.RlPanMat) ? UserDefaultsStore.GetString(def, "RlPanMat", "GLASS") : d.RlPanMat;
            sp.RailingPanelGap = IsDefaultValue(d.RlPanGap) ? UserDefaultsStore.GetDouble(def, "RlPanGap", 25.0) : d.RlPanGap;
            sp.RailingPanelClass = IsDefaultValue(d.RlPanCls) ? UserDefaultsStore.GetString(def, "RlPanCls", "12") : d.RlPanCls;
            sp.RailingInfill = (RailingInfillType)(IsDefaultValue(d.RailInfill) ? UserDefaultsStore.GetInt(def, "RailInfill", 0) : d.RailInfill);
            sp.RailingLandingBack = (IsDefaultValue(d.RailLandBack) ? UserDefaultsStore.GetInt(def, "RailLandBack", 1) : d.RailLandBack) == 1;
            sp.RailingTopLandingSides = IsDefaultValue(d.RailTopSides) ? UserDefaultsStore.GetInt(def, "RailTopSides", 0) : d.RailTopSides;
            sp.RailingFlightHeight = IsDefaultValue(d.RailFlightH) ? UserDefaultsStore.GetDouble(def, "RailFlightH", 950.0) : d.RailFlightH;
            sp.RailingLandingHeight = IsDefaultValue(d.RailLandH) ? UserDefaultsStore.GetDouble(def, "RailLandH", 1100.0) : d.RailLandH;
            sp.RailingMaxPostSpacing = IsDefaultValue(d.RailPostSpc) ? UserDefaultsStore.GetDouble(def, "RailPostSpc", 1200.0) : d.RailPostSpc;
            sp.RailingMidRailCount = IsDefaultValue(d.RailMidCnt) ? UserDefaultsStore.GetInt(def, "RailMidCnt", 2) : d.RailMidCnt;
            sp.RailingBalusterMaxGap = IsDefaultValue(d.RailBalGap) ? UserDefaultsStore.GetDouble(def, "RailBalGap", 115.0) : d.RailBalGap;
            sp.RailingCornerType = (RailingCornerType)(IsDefaultValue(d.RailCorner) ? UserDefaultsStore.GetInt(def, "RailCorner", 0) : d.RailCorner);
            sp.RailingBendRadius = IsDefaultValue(d.RailBendR) ? UserDefaultsStore.GetDouble(def, "RailBendR", 70.0) : d.RailBendR;
            sp.RailingStartEndStyle = (RailingEndStyle)(IsDefaultValue(d.RailStartEnd) ? UserDefaultsStore.GetInt(def, "RailStartEnd", 0) : d.RailStartEnd);
            sp.RailingTopEndStyle = (RailingEndStyle)(IsDefaultValue(d.RailTopEnd) ? UserDefaultsStore.GetInt(def, "RailTopEnd", 1) : d.RailTopEnd);
            sp.RailingEndExtension = IsDefaultValue(d.RailEndExt) ? UserDefaultsStore.GetDouble(def, "RailEndExt", 250.0) : d.RailEndExt;
            sp.RailingAssemblyMode = (RailingAssemblyMode)(IsDefaultValue(d.RailAsmMode) ? UserDefaultsStore.GetInt(def, "RailAsmMode", 0) : d.RailAsmMode);

            sp.RailingKickplateMode = (RailingKickplateMode)(IsDefaultValue(d.RailKickMode) ? UserDefaultsStore.GetInt(def, "RailKickMode", 1) : d.RailKickMode);
            sp.RailingKickplateHeight = IsDefaultValue(d.RailKickH) ? UserDefaultsStore.GetDouble(def, "RailKickH", 100.0) : d.RailKickH;
            sp.RailingKickplateThickness = IsDefaultValue(d.RailKickThk) ? UserDefaultsStore.GetDouble(def, "RailKickThk", 5.0) : d.RailKickThk;
            sp.RailingKickplateGap = IsDefaultValue(d.RailKickGap) ? UserDefaultsStore.GetDouble(def, "RailKickGap", 10.0) : d.RailKickGap;
            sp.RailingKickplateClass = IsDefaultValue(d.RlKickCls) ? UserDefaultsStore.GetString(def, "RlKickCls", "7") : d.RlKickCls;
            sp.RailingKickplateName = IsDefaultValue(d.RlKickName) ? UserDefaultsStore.GetString(def, "RlKickName", "TEKMELIK") : d.RlKickName;
            sp.RailingKickplatePartPrefix = IsDefaultValue(d.RlKickPre) ? UserDefaultsStore.GetString(def, "RlKickPre", "KT") : d.RlKickPre;

            sp.RailingTopProfile = IsDefaultValue(d.RlTopProf) ? UserDefaultsStore.GetString(def, "RlTopProf", "D42.4*3.2") : d.RlTopProf;
            sp.RailingTopMaterial = IsDefaultValue(d.RlTopMat) ? UserDefaultsStore.GetString(def, "RlTopMat", "S235JR") : d.RlTopMat;
            sp.RailingTopClass = IsDefaultValue(d.RlTopCls) ? UserDefaultsStore.GetString(def, "RlTopCls", "7") : d.RlTopCls;
            sp.RailingTopName = IsDefaultValue(d.RlTopName) ? UserDefaultsStore.GetString(def, "RlTopName", "KUPESTE") : d.RlTopName;
            sp.RailingTopPartPrefix = IsDefaultValue(d.RlTopPre) ? UserDefaultsStore.GetString(def, "RlTopPre", "KP") : d.RlTopPre;
            sp.RailingTopPartStart = IsDefaultValue(d.RlTopNo) ? UserDefaultsStore.GetInt(def, "RlTopNo", 1) : d.RlTopNo;
            sp.RailingAsmPrefix = IsDefaultValue(d.RlAsmPre) ? UserDefaultsStore.GetString(def, "RlAsmPre", "KRK") : d.RlAsmPre;
            sp.RailingAsmStart = IsDefaultValue(d.RlAsmNo) ? UserDefaultsStore.GetInt(def, "RlAsmNo", 1) : d.RlAsmNo;

            sp.RailingMidProfile = IsDefaultValue(d.RlMidProf) ? UserDefaultsStore.GetString(def, "RlMidProf", "D33.7*2.6") : d.RlMidProf;
            sp.RailingMidMaterial = IsDefaultValue(d.RlMidMat) ? UserDefaultsStore.GetString(def, "RlMidMat", "S235JR") : d.RlMidMat;
            sp.RailingMidClass = IsDefaultValue(d.RlMidCls) ? UserDefaultsStore.GetString(def, "RlMidCls", "7") : d.RlMidCls;
            sp.RailingMidName = IsDefaultValue(d.RlMidName) ? UserDefaultsStore.GetString(def, "RlMidName", "ARA_KAYIT") : d.RlMidName;
            sp.RailingMidPartPrefix = IsDefaultValue(d.RlMidPre) ? UserDefaultsStore.GetString(def, "RlMidPre", "KA") : d.RlMidPre;
            sp.RailingMidPartStart = IsDefaultValue(d.RlMidNo) ? UserDefaultsStore.GetInt(def, "RlMidNo", 1) : d.RlMidNo;

            sp.RailingPostProfile = IsDefaultValue(d.RlPostProf) ? UserDefaultsStore.GetString(def, "RlPostProf", "D42.4*3.2") : d.RlPostProf;
            sp.RailingPostMaterial = IsDefaultValue(d.RlPostMat) ? UserDefaultsStore.GetString(def, "RlPostMat", "S235JR") : d.RlPostMat;
            sp.RailingPostClass = IsDefaultValue(d.RlPostCls) ? UserDefaultsStore.GetString(def, "RlPostCls", "7") : d.RlPostCls;
            sp.RailingPostName = IsDefaultValue(d.RlPostName) ? UserDefaultsStore.GetString(def, "RlPostName", "DIKME") : d.RlPostName;
            sp.RailingPostPartPrefix = IsDefaultValue(d.RlPostPre) ? UserDefaultsStore.GetString(def, "RlPostPre", "KD") : d.RlPostPre;
            sp.RailingPostPartStart = IsDefaultValue(d.RlPostNo) ? UserDefaultsStore.GetInt(def, "RlPostNo", 1) : d.RlPostNo;

            sp.RailingBalusterProfile = IsDefaultValue(d.RlBalProf) ? UserDefaultsStore.GetString(def, "RlBalProf", "P20*20*2") : d.RlBalProf;
            sp.RailingBalusterMaterial = IsDefaultValue(d.RlBalMat) ? UserDefaultsStore.GetString(def, "RlBalMat", "S235JR") : d.RlBalMat;
            sp.RailingBalusterClass = IsDefaultValue(d.RlBalCls) ? UserDefaultsStore.GetString(def, "RlBalCls", "7") : d.RlBalCls;
            sp.RailingBalusterName = IsDefaultValue(d.RlBalName) ? UserDefaultsStore.GetString(def, "RlBalName", "PARMAKLIK") : d.RlBalName;
            sp.RailingBalusterPartPrefix = IsDefaultValue(d.RlBalPre) ? UserDefaultsStore.GetString(def, "RlBalPre", "KB") : d.RlBalPre;
            sp.RailingBalusterPartStart = IsDefaultValue(d.RlBalNo) ? UserDefaultsStore.GetInt(def, "RlBalNo", 1) : d.RlBalNo;

            sp.RailingMountType = (RailingMountType)(IsDefaultValue(d.RlMountType) ? UserDefaultsStore.GetInt(def, "RlMountType", 0) : d.RlMountType);
            sp.RailingSideOffset = IsDefaultValue(d.RlSideOff) ? UserDefaultsStore.GetDouble(def, "RlSideOff", 40.0) : d.RlSideOff;
            sp.RailingPostDrop = IsDefaultValue(d.RlPostDrop) ? UserDefaultsStore.GetDouble(def, "RlPostDrop", 150.0) : d.RlPostDrop;
            sp.RailingMountPlateThickness = IsDefaultValue(d.RlPltThk) ? UserDefaultsStore.GetDouble(def, "RlPltThk", 10.0) : d.RlPltThk;
            sp.RailingMountPlateWidth = IsDefaultValue(d.RlPltW) ? UserDefaultsStore.GetDouble(def, "RlPltW", 120.0) : d.RlPltW;
            sp.RailingMountPlateLength = IsDefaultValue(d.RlPltL) ? UserDefaultsStore.GetDouble(def, "RlPltL", 160.0) : d.RlPltL;
            sp.RailingMountPlateMaterial = IsDefaultValue(d.RlPltMat) ? UserDefaultsStore.GetString(def, "RlPltMat", "S235JR") : d.RlPltMat;
            sp.RailingMountPlateClass = IsDefaultValue(d.RlPltCls) ? UserDefaultsStore.GetString(def, "RlPltCls", "3") : d.RlPltCls;
            sp.RailingMountPlateName = IsDefaultValue(d.RlPltName) ? UserDefaultsStore.GetString(def, "RlPltName", "KORK_PL") : d.RlPltName;
            sp.RailingMountPlatePartPrefix = IsDefaultValue(d.RlPltPre) ? UserDefaultsStore.GetString(def, "RlPltPre", "KPL") : d.RlPltPre;
            sp.RailingMountPlatePartStart = IsDefaultValue(d.RlPltNo) ? UserDefaultsStore.GetInt(def, "RlPltNo", 1) : d.RlPltNo;

            sp.RailingBoltMode = (BoltCreationMode)(IsDefaultValue(d.RlBoltMode) ? UserDefaultsStore.GetInt(def, "RlBoltMode", 1) : d.RlBoltMode);
            sp.RailingBoltDiameter = IsDefaultValue(d.RlBoltDia) ? UserDefaultsStore.GetDouble(def, "RlBoltDia", 12.0) : d.RlBoltDia;
            sp.RailingBoltDistX = IsDefaultValue(d.RlBoltX) ? UserDefaultsStore.GetString(def, "RlBoltX", "80") : d.RlBoltX;
            sp.RailingBoltDistY = IsDefaultValue(d.RlBoltY) ? UserDefaultsStore.GetString(def, "RlBoltY", "100") : d.RlBoltY;
            sp.RailingBoltDeleteList = IsDefaultValue(d.RlBoltDel) ? UserDefaultsStore.GetString(def, "RlBoltDel", "") : (d.RlBoltDel ?? "");

            sp.PickedVerticalRise = p2.Z - p1.Z;
            sp.PickedHorizontalSpan = Math.Sqrt((p2.X - p1.X) * (p2.X - p1.X) + (p2.Y - p1.Y) * (p2.Y - p1.Y));

            // Kot farki yoksa (iki nokta ayni kotta secildi) merdiven yine olussun: varsayilan yukseklikle kur, kullanici oradan ayarlasin
            if (sp.UseCustomElevations ? sp.EndElevation - sp.StartElevation <= 0.1 : sp.PickedVerticalRise <= 0.1)
            {
                if (!sp.UseCustomElevations) sp.StartElevation = p1.Z;
                sp.UseCustomElevations = true;
                sp.EndElevation = sp.StartElevation + DefaultRise;
                notes.Add("Başlangıç ve bitiş arasında kot farkı yok; yükseklik " + DefaultRise.ToString("0", CultureInfo.InvariantCulture) + " mm alındı. 'Kotları elle gir' ile değiştirin.");
            }
            if (sp.AutoGoingFromSpan && sp.PickedHorizontalSpan <= 100.0)
            {
                sp.AutoGoingFromSpan = false;
                notes.Add("İki nokta arası yatay mesafe yok; girilen G kullanıldı.");
            }

            return sp;
        }

        private static void ShowError(string msg)
        {
            try { Operation.DisplayPrompt("SteelStairPro HATA: " + msg.Replace("\n", " ")); } catch { }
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
