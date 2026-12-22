using System;
using System.Collections.Generic;

namespace StairProPlugin.UI
{
    /// <summary>
    /// Tek tikla uygulanabilen 5 sektorel celik korkuluk hazir sablonu (C# 5.0 uyumlu).
    /// </summary>
    public static class RailingPresets
    {
        public static Dictionary<string, string> GetPresetValues(int presetIndex)
        {
            var m = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            switch (presetIndex)
            {
                case 0: // EN ISO 14122-3 Endustriyel Boru Korkuluk
                    m["RlLeftMode"] = "1"; m["RlRightMode"] = "1";
                    m["RailFlightH"] = "950"; m["RailLandH"] = "1100"; m["RlTransMode"] = "0";
                    m["RlPostStyle"] = "0"; m["RlSpcMode"] = "0"; m["RailPostSpc"] = "1200";
                    m["RlStartOff"] = "60"; m["RlEndOff"] = "60";
                    m["RlTopProf"] = "D42.4*3.2"; m["RlMidProf"] = "D33.7*2.6"; m["RlPostProf"] = "D42.4*3.2";
                    m["RlPostRot"] = "0"; m["RlTopRot"] = "0"; m["RlMidRot"] = "0";
                    m["RlMountType"] = "3"; m["RlLandMount"] = "0"; m["RlSideOff"] = "40"; m["RlPostDrop"] = "150";
                    m["RlRailMount"] = "0"; m["RailInfill"] = "0"; m["RailMidCnt"] = "2"; m["RlMidHList"] = "";
                    m["RlBotRailOn"] = "0"; m["RlGrabOn"] = "0";
                    m["RailKickMode"] = "1"; m["RailKickH"] = "100"; m["RailKickThk"] = "5"; m["RailKickGap"] = "10";
                    m["RailCorner"] = "0"; m["RailStartEnd"] = "0"; m["RailTopEnd"] = "1"; m["RailEndExt"] = "250"; m["RlEndCaps"] = "1";
                    break;

                case 1: // Modern Kutu Profil + Dikey Parmaklik (Bina/Ofis)
                    m["RlLeftMode"] = "1"; m["RlRightMode"] = "1";
                    m["RailFlightH"] = "950"; m["RailLandH"] = "1050"; m["RlTransMode"] = "1";
                    m["RlPostStyle"] = "0"; m["RlSpcMode"] = "0"; m["RailPostSpc"] = "1100";
                    m["RlStartOff"] = "60"; m["RlEndOff"] = "60";
                    m["RlTopProf"] = "P40*40*3"; m["RlMidProf"] = "P30*30*2"; m["RlPostProf"] = "P40*40*3"; m["RlBalProf"] = "P20*20*2";
                    m["RlPostRot"] = "0"; m["RlTopRot"] = "0"; m["RlMidRot"] = "0"; m["RlBalRot"] = "0";
                    m["RlMountType"] = "2"; m["RlLandMount"] = "0"; m["RlBpCover"] = "1";
                    m["RlRailMount"] = "1"; m["RailInfill"] = "1"; m["RailBalGap"] = "110";
                    m["RlBotRailOn"] = "1"; m["RlBotClear"] = "100"; m["RlGrabOn"] = "0";
                    m["RailKickMode"] = "0"; m["RailCorner"] = "0"; m["RailStartEnd"] = "2"; m["RailTopEnd"] = "1"; m["RlEndCaps"] = "1";
                    break;

                case 2: // Cift Lama Dikme + Cam Panel (Mimari)
                    m["RlLeftMode"] = "1"; m["RlRightMode"] = "1";
                    m["RailFlightH"] = "950"; m["RailLandH"] = "1100"; m["RlTransMode"] = "0";
                    m["RlPostStyle"] = "1"; m["RlTwinGap"] = "20"; m["RlSpcMode"] = "0"; m["RailPostSpc"] = "1200";
                    m["RlStartOff"] = "80"; m["RlEndOff"] = "80";
                    m["RlTopProf"] = "D42.4*3.2"; m["RlPostProf"] = "PL10*50";
                    m["RlPostRot"] = "1"; m["RlTopRot"] = "0";
                    m["RlMountType"] = "3"; m["RlLandMount"] = "0"; m["RlSideOff"] = "35"; m["RlPostDrop"] = "140";
                    m["RlRailMount"] = "0"; m["RailInfill"] = "5";
                    m["RlPanThk"] = "12"; m["RlPanMat"] = "GLASS"; m["RlPanGap"] = "25"; m["RlPanCls"] = "12";
                    m["RlBotRailOn"] = "0"; m["RlGrabOn"] = "0"; m["RailKickMode"] = "0";
                    m["RailCorner"] = "0"; m["RailStartEnd"] = "0"; m["RailTopEnd"] = "1"; m["RlEndCaps"] = "1";
                    break;

                case 3: // Lama Dikme + Yatay Cubuk / Halat + Ofset Tutunma
                    m["RlLeftMode"] = "1"; m["RlRightMode"] = "1";
                    m["RailFlightH"] = "950"; m["RailLandH"] = "1050"; m["RlTransMode"] = "0";
                    m["RlPostStyle"] = "0"; m["RlSpcMode"] = "2"; m["RlEveryNTrd"] = "3";
                    m["RlStartOff"] = "60"; m["RlEndOff"] = "60";
                    m["RlTopProf"] = "PL10*50"; m["RlMidProf"] = "D12"; m["RlPostProf"] = "PL12*50";
                    m["RlPostRot"] = "1"; m["RlTopRot"] = "0"; m["RlMidRot"] = "0";
                    m["RlMountType"] = "4"; m["RlLandMount"] = "0"; m["RlSideOff"] = "45"; m["RlPostDrop"] = "150";
                    m["RlRailMount"] = "2"; m["RailInfill"] = "0"; m["RailMidCnt"] = "4"; m["RlMidHList"] = "";
                    m["RlBotRailOn"] = "0"; m["RlGrabOn"] = "1"; m["RlGrabProf"] = "D33.7*2.6"; m["RlGrabOff"] = "65"; m["RlGrabZOff"] = "-50";
                    m["RailKickMode"] = "0"; m["RailCorner"] = "0"; m["RailStartEnd"] = "0"; m["RailTopEnd"] = "1"; m["RlEndCaps"] = "0";
                    break;

                case 4: // Endustriyel Hasir Tel / Perfore Sac Kaset
                    m["RlLeftMode"] = "1"; m["RlRightMode"] = "1";
                    m["RailFlightH"] = "950"; m["RailLandH"] = "1100"; m["RlTransMode"] = "1";
                    m["RlPostStyle"] = "0"; m["RlSpcMode"] = "0"; m["RailPostSpc"] = "1300";
                    m["RlStartOff"] = "60"; m["RlEndOff"] = "60";
                    m["RlTopProf"] = "P50*50*3"; m["RlMidProf"] = "P40*40*2"; m["RlPostProf"] = "P50*50*3";
                    m["RlPostRot"] = "0"; m["RlTopRot"] = "0"; m["RlMidRot"] = "0";
                    m["RlMountType"] = "6"; m["RlLandMount"] = "0"; m["RlSideOff"] = "40"; m["RlPostDrop"] = "150";
                    m["RlRailMount"] = "1"; m["RailInfill"] = "4";
                    m["RlPanFrmPrf"] = "L25*25*3"; m["RlPanThk"] = "3"; m["RlPanMat"] = "S235JR"; m["RlPanGap"] = "20"; m["RlPanCls"] = "9";
                    m["RlBotRailOn"] = "1"; m["RlBotClear"] = "110"; m["RlGrabOn"] = "0";
                    m["RailKickMode"] = "2"; m["RailKickH"] = "100"; m["RailKickThk"] = "5"; m["RailKickGap"] = "10";
                    m["RailCorner"] = "0"; m["RailStartEnd"] = "4"; m["RailTopEnd"] = "4"; m["RailEndExt"] = "160"; m["RlEndCaps"] = "0";
                    break;
            }
            return m;
        }
    }
}
