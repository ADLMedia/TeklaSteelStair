using System.Collections.Generic;
using StairCore.Engines;

namespace StairCore.Models
{
    public class StairParameters
    {
        // Kot / kol (kullanicinin 2026 varsayilanlari)
        public bool UseCustomElevations;
        public double StartElevation;
        public double EndElevation = 3000.0;
        public double PickedHorizontalSpan;
        public double PickedVerticalRise = 3000.0;
        public bool AutoRiserCount = true;
        public int RiserCount = 11;
        public double StairWidth = 1000.0;
        public double Going = 280.0;
        public bool AutoGoingFromSpan;
        public bool IncludeTopTread;

        // Donus / sahanlik boyutlari
        public StairLayoutType LayoutType = StairLayoutType.Straight;
        public AnchorMode AnchorMode = AnchorMode.BottomPoint;
        public int FirstFlightRisers = 5;
        public double LandingLength = 1000.0;
        public double FlightGap = 0.0;
        public bool TopLandingEnabled;
        public double TopLandingLength = 500.0;

        // Sasi & Destek (Ayak veya Oturma/Bayrak Saci) + Kolonlar
        public StringerType StringerType = StringerType.Dualcoque;
        public StringerJointType StringerJointType = StringerJointType.CrankedMiter;
        public SupportType SupportType = SupportType.SeatGussetPlate;
        public string StringerProfile = "P200*100*2";
        public string StringerMaterial = "S235JR";
        public ProfileRotation StringerRotation = ProfileRotation.Top;
        public string StringerClass = "11";
        public string StringerName = "ŞASİ";
        public string StringerPartPrefix = "PLK";
        public int StringerPartStart = 1;
        public string StringerAsmPrefix = "MR";
        public int StringerAsmStart = 1;

        public string PedestalProfile = "P200*100*2";
        public string PedestalMaterial = "S235JR";
        public ProfileRotation PedestalRotation = ProfileRotation.Top;
        public string PedestalClass = "5";
        public string PedestalName = "AYAK";
        public string PedestalPartPrefix = "A";
        public int PedestalPartStart = 1;

        public ColumnPlacementMode ColumnMode = ColumnPlacementMode.None;
        public double ColumnBaseOffset = 0.0; // Merdiven alt kotuna gore ofset (0 = tam alt kot)
        public string ColumnProfile = "P100*100*4";
        public string ColumnMaterial = "S235JR";
        public ProfileRotation ColumnRotation = ProfileRotation.Top;
        public string ColumnClass = "4";
        public string ColumnName = "KOLON";
        public string ColumnPartPrefix = "KL";
        public int ColumnPartStart = 1;
        public string ColumnAsmPrefix = "KLN";
        public int ColumnAsmStart = 1;

        public double SeatPlateThickness = 10.0;
        public double SeatPlateChamfer = 20.0;
        public double SeatPlateGap = 2.0;
        /// <summary>Basamak alti destek Z toleransi (mm). Pozitif: destek basamak altindan asagi cekilir.</summary>
        public double SupportZGap = 0.0;

        public double StringerEdgeOffset = 0.0;
        public double PlateThickness = 10.0;
        public double PlateWidth = 280.0;
        public double PlateTopMargin = 45.0;
        public double PlateWaistHeight = 80.0;
        public PlateStartEndStyle PlateStartStyle = PlateStartEndStyle.FloorCutPlumb;
        public double PlateStartExt = 150.0;
        public double PlateStartZOffset = 0.0;
        public PlateTopEndStyle PlateEndStyle = PlateTopEndStyle.PlumbCut;
        public double PlateEndExt = 150.0;
        public double PlateNotchDepth = 120.0;
        public double PlateEndZOffset = 0.0;

        // Sasi Alt/Ust Baglanti Plakalari, Kosebent & Kolon Taban Plakasi
        public bool BasePlateEnabled = false; // Eski test uyumlulugu (StringerBottomConn == None iken BasePlate + ColBp acar)
        public StringerBottomConnType StringerBottomConn = StringerBottomConnType.None;
        public StringerTopConnType StringerTopConn = StringerTopConnType.None;
        public double BasePlateThickness = 12.0;
        public double BasePlateWidth = 200.0;
        public double BasePlateLength = 250.0;
        public string BasePlateMaterial = "S235JR";
        public string BasePlateClass = "3";
        public string BasePlateName = "TABAN_PL";
        public string BasePlatePartPrefix = "TP";
        public int BasePlatePartStart = 1;

        // Kolon Ayagina Ozel Taban Plakasi
        public bool ColumnBasePlateEnabled = false;
        public double ColumnBasePlateThickness = 15.0;
        public double ColumnBasePlateWidth = 220.0;
        public double ColumnBasePlateLength = 220.0;
        public string ColumnBasePlateMaterial = "S235JR";
        public string ColumnBasePlateClass = "3";
        public string ColumnBasePlateName = "KOLON_TP";
        public string ColumnBasePlatePartPrefix = "KTP";
        public int ColumnBasePlatePartStart = 1;

        // Kosebent (Clip Angle) Detayi
        public string ClipAngleProfile = "L80*80*8";
        public double ClipAngleLength = 200.0;
        public string ClipAngleMaterial = "S235JR";
        public string ClipAngleClass = "6";
        public string ClipAngleName = "KOSEBENT";
        public string ClipAnglePartPrefix = "KS";
        public int ClipAnglePartStart = 1;

        // Civata / Delik & Delik Iptali
        public BoltCreationMode BoltMode = BoltCreationMode.HolesOnly;
        public string BoltStandard = "8.8XOX";
        public double BoltDiameter = 16.0;
        public double BoltTolerance = 2.0;
        public string BoltDistX = "140";
        public string BoltDistY = "120";
        public string BoltDeleteList = "";
        public string ColumnBoltDistX = "140";
        public string ColumnBoltDistY = "140";
        public string ColumnBoltDeleteList = "";

        // Basamak & Ara Kayit
        public TreadType TreadType = TreadType.FramedWithStiffeners;
        public CornerJointType TreadCornerType = CornerJointType.Miter45;
        public StiffenerDirection WinderStiffDir = StiffenerDirection.VerticalY;
        public string TreadFrameProfile = "P40*40*2";
        public string TreadMaterial = "S235JR";
        public ProfileRotation TreadFrameRotation = ProfileRotation.Top;
        public string TreadClass = "86";
        public string TreadName = "BASAMAK";
        public string TreadPartPrefix = "PLK";
        public int TreadPartStart = 1;
        public string TreadAsmPrefix = "HOP";
        public int TreadAsmStart = 1;

        public string TreadStiffenerProfile = "P40*40*2";
        public string TreadStiffenerMaterial = "S235JR";
        public ProfileRotation TreadStiffenerRotation = ProfileRotation.Top;
        public string TreadStiffenerClass = "86";
        public string TreadStiffenerName = "KAYIT";
        public string StiffPartPrefix = "K";
        public int StiffPartStart = 1;

        public int TreadStiffenerCount = 2;
        public double TreadNosing = 0.0;
        public ComponentAssemblyMode TreadAssemblyMode = ComponentAssemblyMode.Independent;
        public double TreadSideGap = 0.0;
        public double UBentThickness = 10.0;
        public double UBentFrontLip = 40.0;
        public double UBentBackLip = 40.0;

        // Profilli basamak ust sac kaplama (ayri malzeme/sinif/ad/poz)
        public bool TreadCoverEnabled;
        public double TreadCoverThickness = 2.0;
        public double TreadCoverEdgeGap = 5.0;
        public string TreadCoverMaterial = "S235JR";
        public string TreadCoverClass = "86";
        public string TreadCoverName = "BASAMAK_SAC";
        public string TreadCoverPartPrefix = "PLK";
        public int TreadCoverPartStart = 1;

        // Ara Sahanlik (Mid Landing) Parametreleri
        public CornerJointType LandingCornerType = CornerJointType.Miter45;
        public string LandingFrameProfile = "PL10*180";
        public string LandingMaterial = "S235JR";
        public ProfileRotation LandingFrameRotation = ProfileRotation.Top;
        public string LandingClass = "95";
        public string LandingName = "SAHANLIK";
        public string LandingPartPrefix = "P";
        public int LandingPartStart = 1;
        public string LandingAsmPrefix = "HOP";
        public int LandingAsmStart = 1;

        public string LandingStiffProfile = "P40*40*2";
        public string LandingStiffMaterial = "S235JR";
        public ProfileRotation LandingStiffRotation = ProfileRotation.Top;
        public string LandingStiffClass = "95";
        public string LandingStiffName = "SH_KAYIT";
        public string LandingStiffPartPrefix = "P";
        public int LandingStiffPartStart = 1;
        public int LandingStiffCount = 3;
        public StiffenerDirection LandingStiffDir = StiffenerDirection.HorizontalX;

        public bool LandingPlateEnabled = false;
        public double LandingPlateThickness = 6.0;
        public double LandingPlateEdgeGap = 0.0;
        public string LandingPlateMaterial = "S235JR";
        public string LandingPlateClass = "95";
        public string LandingPlateName = "SAHANLIK_SAC";
        public string LandingPlatePartPrefix = "PLK";
        public int LandingPlatePartStart = 1;

        // Ust Sahanlik (Top Landing) Bagimsiz Parametreleri
        public CornerJointType TopLandingCornerType = CornerJointType.Miter45;
        public string TopLandingFrameProfile = "PL10*180";
        public string TopLandingMaterial = "S235JR";
        public ProfileRotation TopLandingFrameRotation = ProfileRotation.Top;
        public string TopLandingClass = "95";
        public string TopLandingName = "UST_SAHANLIK";
        public string TopLandingPartPrefix = "P";
        public int TopLandingPartStart = 1;
        public string TopLandingAsmPrefix = "HOP";
        public int TopLandingAsmStart = 1;

        public string TopLandingStiffProfile = "P40*40*2";
        public string TopLandingStiffMaterial = "S235JR";
        public ProfileRotation TopLandingStiffRotation = ProfileRotation.Top;
        public string TopLandingStiffClass = "95";
        public string TopLandingStiffName = "USH_KAYIT";
        public string TopLandingStiffPartPrefix = "P";
        public int TopLandingStiffPartStart = 1;
        public int TopLandingStiffCount = 3;
        public StiffenerDirection TopLandingStiffDir = StiffenerDirection.HorizontalX;

        public bool TopLandingPlateEnabled = false;
        public double TopLandingPlateThickness = 6.0;
        public double TopLandingPlateEdgeGap = 0.0;
        public string TopLandingPlateMaterial = "S235JR";
        public string TopLandingPlateClass = "95";
        public string TopLandingPlateName = "UST_SH_SAC";
        public string TopLandingPlatePartPrefix = "PLK";
        public int TopLandingPlatePartStart = 1;

        // ============================================================
        // KORKULUK (SteelStairPro V2 — varsayilan None -> V1 sifir etki)
        // ============================================================
        public RailingSideMode RailingSide = RailingSideMode.None;
        public RailingInfillType RailingInfill = RailingInfillType.HorizontalRails;
        public bool RailingLandingBack = true;
        public int RailingTopLandingSides = 0; // 0=Follow flights, 1=None, 2=Both sides
        public double RailingFlightHeight = 950.0;
        public double RailingLandingHeight = 1100.0;
        public double RailingMaxPostSpacing = 1200.0;
        public int RailingMidRailCount = 2;
        public double RailingBalusterMaxGap = 115.0;
        public RailingCornerType RailingCornerType = RailingCornerType.Miter3D;
        public double RailingBendRadius = 70.0;
        public RailingEndStyle RailingStartEndStyle = RailingEndStyle.StraightCut;
        public RailingEndStyle RailingTopEndStyle = RailingEndStyle.HorizontalExtension;
        public double RailingEndExtension = 250.0;
        public RailingAssemblyMode RailingAssemblyMode = RailingAssemblyMode.SubAssemblyToStringer;

        public RailingKickplateMode RailingKickplateMode = RailingKickplateMode.LandingsOnly;
        public double RailingKickplateHeight = 100.0;
        public double RailingKickplateThickness = 5.0;
        public double RailingKickplateGap = 10.0;
        public string RailingKickplateClass = "7";
        public string RailingKickplateName = "TEKMELIK";
        public string RailingKickplatePartPrefix = "KT";

        public string RailingTopProfile = "D42.4*3.2";
        public string RailingTopMaterial = "S235JR";
        public string RailingTopClass = "7";
        public string RailingTopName = "KUPESTE";
        public string RailingTopPartPrefix = "KP";
        public int RailingTopPartStart = 1;
        public string RailingAsmPrefix = "KRK";
        public int RailingAsmStart = 1;

        public string RailingMidProfile = "D33.7*2.6";
        public string RailingMidMaterial = "S235JR";
        public string RailingMidClass = "7";
        public string RailingMidName = "ARA_KAYIT";
        public string RailingMidPartPrefix = "KA";
        public int RailingMidPartStart = 1;

        public string RailingPostProfile = "D42.4*3.2";
        public string RailingPostMaterial = "S235JR";
        public string RailingPostClass = "7";
        public string RailingPostName = "DIKME";
        public string RailingPostPartPrefix = "KD";
        public int RailingPostPartStart = 1;

        public string RailingBalusterProfile = "P20*20*2";
        public string RailingBalusterMaterial = "S235JR";
        public string RailingBalusterClass = "7";
        public string RailingBalusterName = "PARMAKLIK";
        public string RailingBalusterPartPrefix = "KB";
        public int RailingBalusterPartStart = 1;

        public RailingMountType RailingMountType = RailingMountType.AutoByStringer;
        public double RailingSideOffset = 40.0;
        public double RailingPostDrop = 150.0;
        public double RailingMountPlateThickness = 10.0;
        public double RailingMountPlateWidth = 120.0;
        public double RailingMountPlateLength = 160.0;
        public string RailingMountPlateMaterial = "S235JR";
        public string RailingMountPlateClass = "3";
        public string RailingMountPlateName = "KORK_PL";
        public string RailingMountPlatePartPrefix = "KPL";
        public int RailingMountPlatePartStart = 1;

        public BoltCreationMode RailingBoltMode = BoltCreationMode.HolesOnly;
        public double RailingBoltDiameter = 12.0;
        public string RailingBoltDistX = "80";
        public string RailingBoltDistY = "100";
        public string RailingBoltDeleteList = "";

        // Korkuluk V2.0 Profesyonel Genisletmeler (V1 icin tam izole varsayilanlar)
        public RailingSideConfig RailingLeftConfig = RailingSideConfig.None;
        public RailingSideConfig RailingRightConfig = RailingSideConfig.None;
        public RailingTransitionMode RailingTransitionMode = RailingTransitionMode.SlopeIntersection;
        public double RailingStartOffset = 60.0;
        public double RailingEndOffset = 60.0;

        public RailingPostSpacingMode RailingPostSpacingMode = RailingPostSpacingMode.MaxSpacingEqual;
        public int RailingFixedPostCount = 3;
        public int RailingPostEveryNTreads = 3;
        public string RailingPostSpacingList = "";
        public RailingPostStyle RailingPostStyle = RailingPostStyle.SingleProfile;
        public double RailingTwinGap = 20.0;
        public ProfileRotation RailingPostRotation = ProfileRotation.Top;
        public ProfileRotation RailingTopRotation = ProfileRotation.Top;
        public ProfileRotation RailingMidRotation = ProfileRotation.Top;
        public ProfileRotation RailingBalusterRotation = ProfileRotation.Top;

        public RailingLandingMountType RailingLandingMount = RailingLandingMountType.SameAsFlight;
        public bool RailingTopBaseCover = false;

        public RailingRailMountStyle RailingRailMountStyle = RailingRailMountStyle.TopOverPost;
        public bool RailingBottomRailEnabled = false;
        public double RailingBottomRailClearance = 100.0;
        public string RailingMidHeightsList = "";
        public bool RailingGrabRailEnabled = false;
        public string RailingGrabRailProfile = "D33.7*2.6";
        public double RailingGrabRailOffset = 65.0;
        public double RailingGrabRailZOffset = -50.0;
        public bool RailingEndCapsEnabled = false;

        public int RailingBalustersPerStep = 2;
        public string RailingPanelFrameProfile = "P25*25*2";
        public double RailingPanelThickness = 12.0;
        public string RailingPanelMaterial = "GLASS";
        public double RailingPanelGap = 25.0;
        public string RailingPanelClass = "12";

        /// <summary>
        /// Ilk rihta eklenen yukseklik: merdiven sap/beton dokulmeden kurulurken dokulecek kalinlik. Alt nokta mevcut dosemedir;
        /// kalan yukseklik rihtlara esit bolunur. Negatif: ilk riht kisalir.
        /// </summary>
        public double FirstRiserExtra = 0.0;

        public StairParameters Copy() { return (StairParameters)MemberwiseClone(); }

        public List<string> Validate()
        {
            var e = new List<string>();
            if (!AutoRiserCount && RiserCount < 2) e.Add("Rıht adedi en az 2 olmalıdır.");
            if (StairWidth <= 0) e.Add("Merdiven genişliği 0'dan büyük olmalıdır.");
            if (!AutoGoingFromSpan && Going <= 0) e.Add("Basamak genişliği (G) 0'dan büyük olmalıdır.");
            if (TreadStiffenerCount < 0) e.Add("Ara kayıt adedi negatif olamaz.");
            if (StringerType == StringerType.PlateStraight && (PlateThickness <= 0 || PlateWidth <= 0))
                e.Add("Düz yan limon sacı kalınlığı ve genişliği 0'dan büyük olmalıdır.");
            if (StringerType == StringerType.PlateSawtooth && (PlateThickness <= 0 || PlateWaistHeight <= 0))
                e.Add("Testere dişli limon sacı kalınlığı ve bel yüksekliği 0'dan büyük olmalıdır.");
            if (BasePlateEnabled && (BasePlateThickness <= 0 || BasePlateWidth <= 0 || BasePlateLength <= 0))
                e.Add("Taban plakası kalınlığı, genişliği ve boyu 0'dan büyük olmalıdır.");
            if (TreadType == TreadType.UBentPlate && (UBentThickness <= 0 || UBentFrontLip <= 0 || UBentBackLip <= 0))
                e.Add("U bükümlü sac kalınlığı ve kıvrım yükseklikleri 0'dan büyük olmalıdır.");
            if (TreadCoverEnabled && TreadCoverThickness <= 0)
                e.Add("Basamak kaplama sac kalınlığı 0'dan büyük olmalıdır.");
            if (TopLandingEnabled && TopLandingLength <= 0)
                e.Add("Üst sahanlık boyu 0'dan büyük olmalıdır.");
            double rise = UseCustomElevations ? EndElevation - StartElevation : PickedVerticalRise;
            if (rise <= 0) e.Add("Toplam yükseklik farkı pozitif olmalıdır (bitiş kotu > başlangıç kotu).");
            else
            {
                RiserResult r = RiserCalculator.Calculate(this);
                if (r.RiserHeight < 50.0) e.Add("İlk rıhta eklenen yükseklik toplam kot farkı için çok büyük.");
                else if (r.FirstRiserHeight < 20.0) e.Add("İlk rıht en az 20 mm kalmalıdır; eksi değeri küçültün.");
            }
            return e;
        }
    }
}
