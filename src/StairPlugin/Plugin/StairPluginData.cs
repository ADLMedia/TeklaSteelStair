using Tekla.Structures.Plugins;

namespace StairPlugin.Plugin
{
    public class StairPluginData
    {
        // Geometri & Donus
        [StructuresField("Layout")] public int Layout;
        [StructuresField("UseCustomElev")] public int UseCustomElev;
        [StructuresField("StartElev")] public double StartElev;
        [StructuresField("EndElev")] public double EndElev;
        [StructuresField("AutoRiser")] public int AutoRiser;
        [StructuresField("RiserCount")] public int RiserCount;
        [StructuresField("StairWidth")] public double StairWidth;
        [StructuresField("Going")] public double Going;
        [StructuresField("FirstRiserAdd")] public double FirstRiserAdd;
        [StructuresField("AutoGoing")] public int AutoGoing;
        [StructuresField("TopTread")] public int TopTread;
        [StructuresField("FirstFlight")] public int FirstFlight;
        [StructuresField("LandingLength")] public double LandingLength;
        [StructuresField("FlightGap")] public double FlightGap;
        [StructuresField("AnchorMode")] public int AnchorMode;
        [StructuresField("TopLandOn")] public int TopLandOn;
        [StructuresField("TopLandLen")] public double TopLandLen;

        // Sasi & Destek (Ayak veya Oturma/Bayrak Saci) + Kolonlar
        [StructuresField("StringerType")] public int StringerType;
        [StructuresField("StrJoint")] public int StrJoint;
        [StructuresField("SupportType")] public int SupportType;
        [StructuresField("StringerProfile")] public string StringerProfile;
        [StructuresField("StringerMaterial")] public string StringerMaterial;
        [StructuresField("StringerRot")] public int StringerRot;
        [StructuresField("StringerClass")] public string StringerClass;
        [StructuresField("StringerName")] public string StringerName;
        [StructuresField("StrPartPre")] public string StrPartPre;
        [StructuresField("StrPartNo")] public int StrPartNo;
        [StructuresField("StrAsmPre")] public string StrAsmPre;
        [StructuresField("StrAsmNo")] public int StrAsmNo;

        [StructuresField("PedestalProfile")] public string PedestalProfile;
        [StructuresField("PedestalMaterial")] public string PedestalMaterial;
        [StructuresField("PedestalRot")] public int PedestalRot;
        [StructuresField("PedestalClass")] public string PedestalClass;
        [StructuresField("PedestalName")] public string PedestalName;
        [StructuresField("PedPartPre")] public string PedPartPre;
        [StructuresField("PedPartNo")] public int PedPartNo;

        [StructuresField("ColMode")] public int ColMode;
        [StructuresField("ColBaseOff")] public double ColBaseOff;
        [StructuresField("ColProf")] public string ColProf;
        [StructuresField("ColMat")] public string ColMat;
        [StructuresField("ColRot")] public int ColRot;
        [StructuresField("ColCls")] public string ColCls;
        [StructuresField("ColName")] public string ColName;
        [StructuresField("ColPartPre")] public string ColPartPre;
        [StructuresField("ColPartNo")] public int ColPartNo;
        [StructuresField("ColAsmPre")] public string ColAsmPre;
        [StructuresField("ColAsmNo")] public int ColAsmNo;

        [StructuresField("SeatPlateThk")] public double SeatPlateThk;
        [StructuresField("SeatPlateChm")] public double SeatPlateChm;
        [StructuresField("SeatPlateGap")] public double SeatPlateGap;
        [StructuresField("SupportZGap")] public double SupportZGap;

        [StructuresField("EdgeOffset")] public double EdgeOffset;
        [StructuresField("PlateThickness")] public double PlateThickness;
        [StructuresField("PlateWidth")] public double PlateWidth;
        [StructuresField("PlateTopProj")] public double PlateTopProj;
        [StructuresField("PlateWaist")] public double PlateWaist;
        [StructuresField("PlStartSty")] public int PlStartSty;
        [StructuresField("PlStartExt")] public double PlStartExt;
        [StructuresField("PlStartZOff")] public double PlStartZOff;
        [StructuresField("PlEndSty")] public int PlEndSty;
        [StructuresField("PlEndExt")] public double PlEndExt;
        [StructuresField("PlNotchH")] public double PlNotchH;
        [StructuresField("PlEndZOff")] public double PlEndZOff;

        [StructuresField("BasePltOn")] public int BasePltOn;
        [StructuresField("StrTopConn")] public int StrTopConn;
        [StructuresField("BasePltThk")] public double BasePltThk;
        [StructuresField("BasePltW")] public double BasePltW;
        [StructuresField("BasePltL")] public double BasePltL;
        [StructuresField("BpMat")] public string BpMat;
        [StructuresField("BpCls")] public string BpCls;
        [StructuresField("BpName")] public string BpName;
        [StructuresField("BpPre")] public string BpPre;
        [StructuresField("BpNo")] public int BpNo;

        [StructuresField("ColBpOn")] public int ColBpOn;
        [StructuresField("ColBpThk")] public double ColBpThk;
        [StructuresField("ColBpW")] public double ColBpW;
        [StructuresField("ColBpL")] public double ColBpL;
        [StructuresField("ColBpMat")] public string ColBpMat;
        [StructuresField("ColBpCls")] public string ColBpCls;
        [StructuresField("ColBpName")] public string ColBpName;
        [StructuresField("ColBpPre")] public string ColBpPre;
        [StructuresField("ColBpNo")] public int ColBpNo;

        [StructuresField("AngProf")] public string AngProf;
        [StructuresField("AngLen")] public double AngLen;
        [StructuresField("AngMat")] public string AngMat;
        [StructuresField("AngCls")] public string AngCls;
        [StructuresField("AngName")] public string AngName;
        [StructuresField("AngPre")] public string AngPre;
        [StructuresField("AngNo")] public int AngNo;

        [StructuresField("BoltMode")] public int BoltMode;
        [StructuresField("BoltStd")] public string BoltStd;
        [StructuresField("BoltDia")] public double BoltDia;
        [StructuresField("BoltTol")] public double BoltTol;
        [StructuresField("BoltDistX")] public string BoltDistX;
        [StructuresField("BoltDistY")] public string BoltDistY;
        [StructuresField("BoltDel")] public string BoltDel;
        [StructuresField("ColBoltX")] public string ColBoltX;
        [StructuresField("ColBoltY")] public string ColBoltY;
        [StructuresField("ColBoltDel")] public string ColBoltDel;

        // Basamak & Ara Kayit & Ust Kaplama Saci
        [StructuresField("TreadType")] public int TreadType;
        [StructuresField("TreadCorner")] public int TreadCorner;
        [StructuresField("WinderStiffDir")] public int WinderStiffDir;
        [StructuresField("TreadProfile")] public string TreadProfile;
        [StructuresField("TreadMaterial")] public string TreadMaterial;
        [StructuresField("TreadRot")] public int TreadRot;
        [StructuresField("TreadClass")] public string TreadClass;
        [StructuresField("TreadName")] public string TreadName;
        [StructuresField("TrdPartPre")] public string TrdPartPre;
        [StructuresField("TrdPartNo")] public int TrdPartNo;
        [StructuresField("TrdAsmPre")] public string TrdAsmPre;
        [StructuresField("TrdAsmNo")] public int TrdAsmNo;

        [StructuresField("StiffProfile")] public string StiffProfile;
        [StructuresField("StiffMaterial")] public string StiffMaterial;
        [StructuresField("StiffRot")] public int StiffRot;
        [StructuresField("StiffClass")] public string StiffClass;
        [StructuresField("StiffName")] public string StiffName;
        [StructuresField("StfPartPre")] public string StfPartPre;
        [StructuresField("StfPartNo")] public int StfPartNo;

        [StructuresField("StiffCount")] public int StiffCount;
        [StructuresField("TreadNosing")] public double TreadNosing;
        [StructuresField("TrdSideGap")] public double TrdSideGap;
        [StructuresField("TrdAsmMode")] public int TrdAsmMode;
        [StructuresField("UBentThick")] public double UBentThick;
        [StructuresField("UBentFront")] public double UBentFront;
        [StructuresField("UBentBack")] public double UBentBack;

        [StructuresField("TreadCoverOn")] public int TreadCoverOn;
        [StructuresField("TreadCoverThk")] public double TreadCoverThk;
        [StructuresField("TreadCoverGap")] public double TreadCoverGap;
        [StructuresField("TCovMat")] public string TCovMat;
        [StructuresField("TCovCls")] public string TCovCls;
        [StructuresField("TCovName")] public string TCovName;
        [StructuresField("TCovPre")] public string TCovPre;
        [StructuresField("TCovNo")] public int TCovNo;

        // Ara Sahanlik (Mid Landing)
        [StructuresField("LandCorner")] public int LandCorner;
        [StructuresField("LandProfile")] public string LandProfile;
        [StructuresField("LandMaterial")] public string LandMaterial;
        [StructuresField("LandRot")] public int LandRot;
        [StructuresField("LandClass")] public string LandClass;
        [StructuresField("LandName")] public string LandName;
        [StructuresField("LndPartPre")] public string LndPartPre;
        [StructuresField("LndPartNo")] public int LndPartNo;
        [StructuresField("LndAsmPre")] public string LndAsmPre;
        [StructuresField("LndAsmNo")] public int LndAsmNo;

        [StructuresField("LStfProfile")] public string LStfProfile;
        [StructuresField("LStfMaterial")] public string LStfMaterial;
        [StructuresField("LStfRot")] public int LStfRot;
        [StructuresField("LStfClass")] public string LStfClass;
        [StructuresField("LStfName")] public string LStfName;
        [StructuresField("LStfPartPre")] public string LStfPartPre;
        [StructuresField("LStfPartNo")] public int LStfPartNo;
        [StructuresField("LStfCount")] public int LStfCount;
        [StructuresField("LStfDir")] public int LStfDir;

        [StructuresField("LandPlateOn")] public int LandPlateOn;
        [StructuresField("LandPlateThk")] public double LandPlateThk;
        [StructuresField("LandPlateGap")] public double LandPlateGap;
        [StructuresField("LPltMat")] public string LPltMat;
        [StructuresField("LPltCls")] public string LPltCls;
        [StructuresField("LPltName")] public string LPltName;
        [StructuresField("LPltPre")] public string LPltPre;
        [StructuresField("LPltNo")] public int LPltNo;

        // Ust Sahanlik (Top Landing - Bagimsiz Parametreler)
        [StructuresField("TLndCorner")] public int TLndCorner;
        [StructuresField("TLndProf")] public string TLndProf;
        [StructuresField("TLndMat")] public string TLndMat;
        [StructuresField("TLndRot")] public int TLndRot;
        [StructuresField("TLndCls")] public string TLndCls;
        [StructuresField("TLndName")] public string TLndName;
        [StructuresField("TLndPartPre")] public string TLndPartPre;
        [StructuresField("TLndPartNo")] public int TLndPartNo;
        [StructuresField("TLndAsmPre")] public string TLndAsmPre;
        [StructuresField("TLndAsmNo")] public int TLndAsmNo;

        [StructuresField("TLStfProf")] public string TLStfProf;
        [StructuresField("TLStfMat")] public string TLStfMat;
        [StructuresField("TLStfRot")] public int TLStfRot;
        [StructuresField("TLStfCls")] public string TLStfCls;
        [StructuresField("TLStfName")] public string TLStfName;
        [StructuresField("TLStfPre")] public string TLStfPre;
        [StructuresField("TLStfNo")] public int TLStfNo;
        [StructuresField("TLStfCnt")] public int TLStfCnt;
        [StructuresField("TLStfDir")] public int TLStfDir;

        [StructuresField("TLPltOn")] public int TLPltOn;
        [StructuresField("TLPltThk")] public double TLPltThk;
        [StructuresField("TLPltGap")] public double TLPltGap;
        [StructuresField("TLPltMat")] public string TLPltMat;
        [StructuresField("TLPltCls")] public string TLPltCls;
        [StructuresField("TLPltName")] public string TLPltName;
        [StructuresField("TLPltPre")] public string TLPltPre;
        [StructuresField("TLPltNo")] public int TLPltNo;
    }
}
