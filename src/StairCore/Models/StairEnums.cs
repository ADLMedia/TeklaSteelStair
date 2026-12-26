namespace StairCore.Models
{
    public enum StairLayoutType
    {
        Straight = 0,
        Turn90LandingRight = 1,
        Turn90LandingLeft = 2,
        Turn90Winder3Right = 3,
        Turn90Winder3Left = 4,
        Turn90Winder4Right = 5,
        Turn90Winder4Left = 6,
        Turn180LandingRight = 7,
        Turn180LandingLeft = 8,
        StraightWithLanding = 9
    }

    public enum AnchorMode
    {
        BottomPoint = 0,
        TopPoint = 1
    }

    public enum StringerType
    {
        Monocoque = 0,
        Dualcoque = 1,
        PlateStraight = 2,
        PlateSawtooth = 3
    }

    public enum SupportType
    {
        ProfilePedestal = 0,
        SeatGussetPlate = 1
    }

    public enum StringerJointType
    {
        Butt = 0,
        CrankedMiter = 1
    }

    public enum ColumnPlacementMode
    {
        None = 0,
        MidLanding = 1,
        TopEnd = 2,
        Both = 3
    }

    public enum TreadType
    {
        FramedWithStiffeners = 0,
        UBentPlate = 1
    }

    public enum CornerJointType
    {
        Butt = 0,
        Miter45 = 1
    }

    public enum StiffenerDirection
    {
        VerticalY = 0,
        HorizontalX = 1,
        Radial = 2
    }

    public enum BeamPlane
    {
        Middle = 0,
        Left = 1,
        Right = 2
    }

    public enum BeamDepth
    {
        Middle = 0,
        Front = 1,
        Behind = 2
    }

    public enum ProfileRotation
    {
        Top = 0,
        Front = 1,
        Below = 2,
        Back = 3
    }

    public enum BeamRole
    {
        Generic = 0,
        Stringer = 1,
        Pedestal = 2,
        TreadFront = 3,
        TreadBack = 4,
        TreadLeft = 5,
        TreadRight = 6,
        TreadStiffener = 7,
        LandingFront = 8,
        LandingBack = 9,
        LandingLeft = 10,
        LandingRight = 11,
        LandingStiffener = 12,
        RailingPost = 13,
        RailingHandrail = 14,
        RailingMidRail = 15,
        RailingBaluster = 16,
        RailingKickplate = 17,
        RailingGrabRail = 18,
        RailingBottomRail = 19,
        RailingPanelFrame = 20,
        RailingBracket = 21,
        RailingEndCap = 22
    }

    public enum PlateStartEndStyle
    {
        FloorCutPlumb = 0,
        SquareCut = 1,
        HorizontalFoot = 2,
        SlabDropApron = 3,
        BevelToeCut = 4,
        BottomSeatedNotch = 5
    }

    public enum PlateTopEndStyle
    {
        PlumbCut = 0,
        SquareCut = 1,
        HorizontalStub = 2,
        SeatedNotch = 3,
        VerticalDropTab = 4,
        FlushTopCut = 5
    }

    public enum StringerBottomConnType
    {
        None = 0,
        BasePlate = 1,
        ClipAngle = 2,
        BasePlateAndAngle = 3
    }

    public enum StringerTopConnType
    {
        None = 0,
        EndPlate = 1,
        ClipAngle = 2,
        BearingPlate = 3
    }

    public enum BoltCreationMode
    {
        None = 0,
        HolesOnly = 1,
        BoltsAndHoles = 2
    }

    public enum RailingSideMode
    {
        None = 0,
        LeftOnly = 1,
        RightOnly = 2,
        BothSides = 3
    }

    public enum RailingInfillType
    {
        HorizontalRails = 0,
        VerticalBalusters = 1,
        RailsAndBalusters = 2,
        StepMountedBalusters = 3,
        FramedMeshPanel = 4,
        GlassPanel = 5
    }

    public enum RailingKickplateMode
    {
        None = 0,
        LandingsOnly = 1,
        AllFlightsAndLandings = 2
    }

    public enum RailingCornerType
    {
        Miter3D = 0,
        BentPolyBeam = 1
    }

    public enum RailingEndStyle
    {
        StraightCut = 0,
        HorizontalExtension = 1,
        ReturnToPost = 2,
        WallReturn = 3,
        ClosedLoopReturn = 4
    }

    public enum RailingMountType
    {
        AutoByStringer = 0,
        TopWelded = 1,
        TopBasePlate = 2,
        SideBoltedPlate = 3,
        SideStandoffBracket = 4,
        TreadSideMounted = 5,
        SideBracketAngle = 6,
        SideWelded = 7
    }

    public enum ComponentAssemblyMode
    {
        Independent = 0,
        SiteWelded = 1,
        SubAssemblyToStringer = 2
    }

    public enum RailingAssemblyMode
    {
        SubAssemblyToStringer = 0,
        IndependentAssembly = 1,
        WeldedToStringer = 2
    }

    public enum RailingSideConfig
    {
        None = 0,
        FullGuardrail = 1,
        WallHandrailOnly = 2
    }

    public enum RailingTransitionMode
    {
        SlopeIntersection = 0,
        VerticalGooseneck = 1,
        UniformHeight = 2
    }

    public enum RailingPostSpacingMode
    {
        MaxSpacingEqual = 0,
        FixedCountPerRun = 1,
        EveryNTreads = 2,
        ManualSpacingList = 3
    }

    public enum RailingPostStyle
    {
        SingleProfile = 0,
        TwinFlatBar = 1
    }

    public enum RailingRailMountStyle
    {
        TopOverPost = 0,
        ButtBetweenPosts = 1,
        FaceMountedInner = 2,
        FaceMountedOuter = 3
    }

    public enum RailingLandingMountType
    {
        SameAsFlight = 0,
        TopWelded = 1,
        TopBasePlate = 2,
        SideBoltedPlate = 3,
        SideBracketAngle = 4,
        SideStandoffBracket = 5
    }
}
