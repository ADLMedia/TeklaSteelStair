using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using StairCore.Models;

namespace StairProPlugin.Plugin
{
    public static class UserDefaultsStore
    {
        public const string StairFile = "last_defaults.ini";
        public const string RailingFile = "last_railing.ini"; // SteelRailing: merdivendeki korkuluk ayarlarina karismaz

        private static string PathOf(string file)
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "TeklaSteelStairPro");
            return Path.Combine(dir, file);
        }

        public static Dictionary<string, string> GetBuiltInDefaults(string file)
        {
            var map = GetBuiltInDefaults();
            if (file != RailingFile) return map;
            map["RsFloorSide"] = "0"; map["RsType"] = "0"; map["RsClosed"] = "0"; map["RsEdgeDepth"] = "200"; map["RsFloorFin"] = "0";
            map["RlMountType"] = "2"; map["RailTopEnd"] = "0"; map["RlBoltX"] = "80"; map["RlBoltY"] = "120"; map["RlPltW"] = "120"; map["RlPltL"] = "160";
            return map;
        }

        /// <summary>Kullanicinin Tekla 2026'da ayarladigi degerler makronun yerlesik varsayilanlaridir.</summary>
        public static Dictionary<string, string> GetBuiltInDefaults()
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Layout", "0" },
                { "UseCustomElev", "0" },
                { "StartElev", "0" },
                { "EndElev", "3000" },
                { "AutoRiser", "1" },
                { "RiserCount", "11" },
                { "StairWidth", "1000" },
                { "Going", "280" },
                { "FirstRiserAdd", "0" },
                { "AutoGoing", "0" },
                { "TopTread", "0" },
                { "FirstFlight", "5" },
                { "LandingLength", "1000" },
                { "FlightGap", "0" },
                { "AnchorMode", "0" },
                { "SupportZGap", "0" },
                { "TopLandOn", "0" },
                { "TopLandLen", "500" },

                { "StringerType", "1" },
                { "StrJoint", "1" },
                { "SupportType", "1" },
                { "StringerProfile", "P200*100*2" },
                { "StringerMaterial", "S235JR" },
                { "StringerRot", "0" },
                { "StringerClass", "11" },
                { "StringerName", "ŞASİ" },
                { "StrPartPre", "PLK" },
                { "StrPartNo", "1" },
                { "StrAsmPre", "MR" },
                { "StrAsmNo", "1" },
                { "PedestalProfile", "P200*100*2" },
                { "PedestalMaterial", "S235JR" },
                { "PedestalRot", "0" },
                { "PedestalClass", "5" },
                { "PedestalName", "AYAK" },
                { "PedPartPre", "A" },
                { "PedPartNo", "1" },
                { "ColMode", "0" },
                { "ColBaseOff", "0" },
                { "ColProf", "P100*100*4" },
                { "ColMat", "S235JR" },
                { "ColRot", "0" },
                { "ColCls", "4" },
                { "ColName", "KOLON" },
                { "ColPartPre", "KL" },
                { "ColPartNo", "1" },
                { "ColAsmPre", "KLN" },
                { "ColAsmNo", "1" },
                { "SeatPlateThk", "10" },
                { "SeatPlateChm", "20" },
                { "SeatPlateGap", "2" },
                { "EdgeOffset", "0" },
                { "PlateThickness", "10" },
                { "PlateWidth", "280" },
                { "PlateTopProj", "45" },
                { "PlateWaist", "80" },
                { "PlStartSty", "0" },
                { "PlStartExt", "150" },
                { "PlStartZOff", "0" },
                { "PlEndSty", "0" },
                { "PlEndExt", "150" },
                { "PlNotchH", "120" },
                { "PlEndZOff", "0" },
                { "BasePltOn", "0" },
                { "StrTopConn", "0" },
                { "BasePltThk", "12" },
                { "BasePltW", "200" },
                { "BasePltL", "250" },
                { "BpMat", "S235JR" },
                { "BpCls", "3" },
                { "BpName", "TABAN_PL" },
                { "BpPre", "TP" },
                { "BpNo", "1" },
                { "ColBpOn", "0" },
                { "ColBpThk", "15" },
                { "ColBpW", "220" },
                { "ColBpL", "220" },
                { "ColBpMat", "S235JR" },
                { "ColBpCls", "3" },
                { "ColBpName", "KOLON_TP" },
                { "ColBpPre", "KTP" },
                { "ColBpNo", "1" },
                { "AngProf", "L80*80*8" },
                { "AngLen", "200" },
                { "AngMat", "S235JR" },
                { "AngCls", "6" },
                { "AngName", "KOSEBENT" },
                { "AngPre", "KS" },
                { "AngNo", "1" },
                { "BoltMode", "1" },
                { "BoltStd", "8.8XOX" },
                { "BoltDia", "16" },
                { "BoltTol", "2" },
                { "BoltDistX", "140" },
                { "BoltDistY", "120" },
                { "BoltDel", "" },
                { "ColBoltX", "140" },
                { "ColBoltY", "140" },
                { "ColBoltDel", "" },

                { "TreadType", "0" },
                { "TreadCorner", "1" },
                { "WinderStiffDir", "0" },
                { "TreadProfile", "P40*40*2" },
                { "TreadMaterial", "S235JR" },
                { "TreadRot", "0" },
                { "TreadClass", "86" },
                { "TreadName", "BASAMAK" },
                { "TrdPartPre", "PLK" },
                { "TrdPartNo", "1" },
                { "TrdAsmPre", "HOP" },
                { "TrdAsmNo", "1" },
                { "StiffProfile", "P40*40*2" },
                { "StiffMaterial", "S235JR" },
                { "StiffRot", "0" },
                { "StiffClass", "86" },
                { "StiffName", "KAYIT" },
                { "StfPartPre", "K" },
                { "StfPartNo", "1" },
                { "StiffCount", "2" },
                { "TreadNosing", "0" },
                { "TrdSideGap", "0" },
            { "TrdAsmMode", "0" },
                { "UBentThick", "10" },
                { "UBentFront", "40" },
                { "UBentBack", "40" },
                { "TreadCoverOn", "0" },
                { "TreadCoverThk", "2" },
                { "TreadCoverGap", "5" },
                { "TCovMat", "S235JR" },
                { "TCovCls", "86" },
                { "TCovName", "BASAMAK_SAC" },
                { "TCovPre", "PLK" },
                { "TCovNo", "1" },

                // Ara Sahanlik
                { "LandCorner", "1" },
                { "LandProfile", "PL10*180" },
                { "LandMaterial", "S235JR" },
                { "LandRot", "0" },
                { "LandClass", "95" },
                { "LandName", "SAHANLIK" },
                { "LndPartPre", "P" },
                { "LndPartNo", "1" },
                { "LndAsmPre", "HOP" },
                { "LndAsmNo", "1" },
                { "LStfProfile", "P40*40*2" },
                { "LStfMaterial", "S235JR" },
                { "LStfRot", "0" },
                { "LStfClass", "95" },
                { "LStfName", "SH_KAYIT" },
                { "LStfPartPre", "P" },
                { "LStfPartNo", "1" },
                { "LStfCount", "3" },
                { "LStfDir", "1" },
                { "LandPlateOn", "0" },
                { "LandPlateThk", "6" },
                { "LandPlateGap", "0" },
                { "LPltMat", "S235JR" },
                { "LPltCls", "95" },
                { "LPltName", "SAHANLIK_SAC" },
                { "LPltPre", "PLK" },
                { "LPltNo", "1" },

                // Ust Sahanlik (Bagimsiz)
                { "TLndCorner", "1" },
                { "TLndProf", "PL10*180" },
                { "TLndMat", "S235JR" },
                { "TLndRot", "0" },
                { "TLndCls", "95" },
                { "TLndName", "UST_SAHANLIK" },
                { "TLndPartPre", "P" },
                { "TLndPartNo", "1" },
                { "TLndAsmPre", "HOP" },
                { "TLndAsmNo", "1" },
                { "TLStfProf", "P40*40*2" },
                { "TLStfMat", "S235JR" },
                { "TLStfRot", "0" },
                { "TLStfCls", "95" },
                { "TLStfName", "USH_KAYIT" },
                { "TLStfPre", "P" },
                { "TLStfNo", "1" },
                { "TLStfCnt", "3" },
                { "TLStfDir", "1" },
                { "TLPltOn", "0" },
                { "TLPltThk", "6" },
                { "TLPltGap", "0" },
                { "TLPltMat", "S235JR" },
                { "TLPltCls", "95" },
                { "TLPltName", "UST_SH_SAC" },
                { "TLPltPre", "PLK" },
                { "TLPltNo", "1" },

                // Korkuluk V2.0 Profesyonel (varsayilan Sol + Sag Tam Korkuluk)
                { "RlLeftMode", "1" },
                { "RlRightMode", "1" },
                { "RlTransMode", "0" },
                { "RlStartOff", "60" },
                { "RlEndOff", "60" },
                { "RlSpcMode", "0" },
                { "RlFixCnt", "3" },
                { "RlEveryNTrd", "3" },
                { "RlSpcList", "" },
                { "RlPostStyle", "0" },
                { "RlTwinGap", "20" },
                { "RlPostRot", "0" },
                { "RlTopRot", "0" },
                { "RlMidRot", "0" },
                { "RlBalRot", "0" },
                { "RlLandMount", "0" },
                { "RlBpCover", "0" },
                { "RlRailMount", "0" },
                { "RlBotRailOn", "0" },
                { "RlBotClear", "100" },
                { "RlMidHList", "" },
                { "RlGrabOn", "0" },
                { "RlGrabProf", "D33.7*2.6" },
                { "RlGrabOff", "65" },
                { "RlGrabZOff", "-50" },
                { "RlEndCaps", "0" },
                { "RlBalPerStp", "2" },
                { "RlPanFrmPrf", "P25*25*2" },
                { "RlPanThk", "12" },
                { "RlPanMat", "GLASS" },
                { "RlPanGap", "25" },
                { "RlPanCls", "12" },
                { "RailInfill", "0" },
                { "RailLandBack", "1" },
                { "RailTopSides", "0" },
                { "RailFlightH", "950" },
                { "RailLandH", "1100" },
                { "RailPostSpc", "1200" },
                { "RailMidCnt", "2" },
                { "RailBalGap", "115" },
                { "RailCorner", "0" },
                { "RailBendR", "70" },
                { "RailStartEnd", "0" },
                { "RailTopEnd", "1" },
                { "RailEndExt", "250" },
                { "RailAsmMode", "0" },
                { "RailKickMode", "1" },
                { "RailKickH", "100" },
                { "RailKickThk", "5" },
                { "RailKickGap", "10" },
                { "RlKickCls", "7" },
                { "RlKickName", "TEKMELIK" },
                { "RlKickPre", "KT" },
                { "RlTopProf", "D42.4*3.2" },
                { "RlTopMat", "S235JR" },
                { "RlTopCls", "7" },
                { "RlTopName", "KUPESTE" },
                { "RlTopPre", "KP" },
                { "RlTopNo", "1" },
                { "RlAsmPre", "KRK" },
                { "RlAsmNo", "1" },
                { "RlMidProf", "D33.7*2.6" },
                { "RlMidMat", "S235JR" },
                { "RlMidCls", "7" },
                { "RlMidName", "ARA_KAYIT" },
                { "RlMidPre", "KA" },
                { "RlMidNo", "1" },
                { "RlPostProf", "D42.4*3.2" },
                { "RlPostMat", "S235JR" },
                { "RlPostCls", "7" },
                { "RlPostName", "DIKME" },
                { "RlPostPre", "KD" },
                { "RlPostNo", "1" },
                { "RlBalProf", "P20*20*2" },
                { "RlBalMat", "S235JR" },
                { "RlBalCls", "7" },
                { "RlBalName", "PARMAKLIK" },
                { "RlBalPre", "KB" },
                { "RlBalNo", "1" },
                { "RlMountType", "0" },
                { "RlSideOff", "40" },
                { "RlPostDrop", "150" },
                { "RlPltThk", "10" },
                { "RlPltW", "120" },
                { "RlPltL", "160" },
                { "RlPltMat", "S235JR" },
                { "RlPltCls", "3" },
                { "RlPltName", "KORK_PL" },
                { "RlPltPre", "KPL" },
                { "RlPltNo", "1" },
                { "RlBoltMode", "1" },
                { "RlBoltDia", "12" },
                { "RlBoltX", "80" },
                { "RlBoltY", "100" },
                { "RlBoltDel", "" }
            };
        }

        public static Dictionary<string, string> Load() { return Load(StairFile); }

        public static Dictionary<string, string> Load(string file)
        {
            var map = GetBuiltInDefaults(file);
            try
            {
                string path = PathOf(file);
                if (!File.Exists(path)) return map;
                foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    if (string.IsNullOrEmpty(raw)) continue;
                    int eq = raw.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = raw.Substring(0, eq).Trim();
                    string v = raw.Substring(eq + 1).Trim();
                    if (k.Length > 0 && (v.Length > 0 || BlankInputFiller.IsOptionalList(k)))
                        map[k] = v;
                }
            }
            catch { }
            return map;
        }

        public static void Save(IDictionary<string, string> values, string file)
        {
            try
            {
                var merged = Load(file);
                foreach (var kv in values)
                {
                    bool allowEmpty = BlankInputFiller.IsOptionalList(kv.Key);
                    if (allowEmpty || (!string.IsNullOrEmpty(kv.Value) && kv.Value.Trim().Length > 0))
                        merged[kv.Key] = kv.Value != null ? kv.Value.Trim() : "";
                }
                WriteAll(merged, file);
            }
            catch { }
        }

        /// <summary>SteelRailing'de son secilen hat; pencere onizlemesi onu gosterir.</summary>
        public static void SaveLine(string line)
        {
            try
            {
                var merged = Load(RailingFile);
                merged["LastLine"] = line;
                WriteAll(merged, RailingFile);
            }
            catch { }
        }

        public static string GetLanguage()
        {
            var map = Load();
            string lang;
            return map.TryGetValue("UiLanguage", out lang) && string.Equals(lang, "tr", StringComparison.OrdinalIgnoreCase)
                ? "tr"
                : "en";
        }

        public static void SaveLanguage(string lang)
        {
            try
            {
                var merged = Load();
                merged["UiLanguage"] = string.Equals(lang, "tr", StringComparison.OrdinalIgnoreCase) ? "tr" : "en";
                WriteAll(merged);
            }
            catch { }
        }

        public static void SavePreviewVisible(bool on)
        {
            try
            {
                var merged = Load();
                merged["ShowPreview"] = on ? "1" : "0";
                WriteAll(merged);
            }
            catch { }
        }

        public static void SavePickedElevations(double z1, double z2)
        {
            try
            {
                var merged = Load();
                merged["LastPickedZ1"] = z1.ToString("0.##", CultureInfo.InvariantCulture);
                merged["LastPickedZ2"] = z2.ToString("0.##", CultureInfo.InvariantCulture);
                WriteAll(merged);
            }
            catch { }
        }

        public static bool TryLoadPickedElevations(out double z1, out double z2)
        {
            z1 = 0; z2 = 3000;
            var map = Load();
            string s1, s2;
            if (map.TryGetValue("LastPickedZ1", out s1) && map.TryGetValue("LastPickedZ2", out s2) &&
                double.TryParse(s1.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out z1) &&
                double.TryParse(s2.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out z2))
                return true;
            return false;
        }

        private static void WriteAll(Dictionary<string, string> map) { WriteAll(map, StairFile); }

        private static void WriteAll(Dictionary<string, string> map, string file)
        {
            string path = PathOf(file);
            string dir = Path.GetDirectoryName(path);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var lines = new List<string>();
            foreach (var kv in map)
                lines.Add(kv.Key + "=" + kv.Value);
            File.WriteAllLines(path, lines.ToArray(), Encoding.UTF8);
        }

        public static int GetInt(IDictionary<string, string> map, string key, int fallback)
        {
            string s;
            int v;
            return map.TryGetValue(key, out s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)
                ? v : fallback;
        }

        public static double GetDouble(IDictionary<string, string> map, string key, double fallback)
        {
            string s;
            double v;
            if (!map.TryGetValue(key, out s) || string.IsNullOrEmpty(s)) return fallback;
            return double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v)
                ? v : fallback;
        }

        public static string GetString(IDictionary<string, string> map, string key, string fallback)
        {
            string s;
            return map.TryGetValue(key, out s) && !string.IsNullOrEmpty(s) ? s : fallback;
        }
    }
}
