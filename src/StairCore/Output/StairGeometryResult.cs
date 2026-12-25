using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;

namespace StairCore.Output
{
    public class PlaneSpec
    {
        public Point3 Origin;
        public Vector3 AxisX;
        public Vector3 AxisY;
    }

    public class ContourPointSpec
    {
        public Point3 Point;
        /// <summary>0'dan buyukse 45 derece line chamfer (bayrak/oturma saci ust koseleri).</summary>
        public double LineChamferSize;
        public ContourPointSpec(Point3 pt, double lineChamfer = 0.0) { Point = pt; LineChamferSize = lineChamfer; }
    }

    public class BeamSpec
    {
        public Point3 Start;
        public Point3 End;
        public string Profile;
        public string Material;
        public string Name;
        public string PartPrefix;
        public int PartStartNumber = 1;
        public string AssemblyPrefix;
        public int AssemblyStartNumber = 1;
        public string Class;

        public BeamPlane PlanePosition = BeamPlane.Middle;
        public BeamDepth DepthPosition = BeamDepth.Behind;
        public ProfileRotation Rotation = ProfileRotation.Top;
        public double RotationOffset;

        public BeamRole Role = BeamRole.Generic;
        public int TreadIndex = -1;
        public int FlightIndex = 0;
        public Vector3 FlightDir = new Vector3(1, 0, 0);
        /// <summary>True ise kose 45° gonye (Miter) kesimli; TeklaModelBuilder yan kirisleri ic yuze kisaltmaz, tam boyda Fitting atar.</summary>
        public bool IsMitered;

        /// <summary>0'dan buyukse kesitin CheckDir yonundeki olcusu; Tekla'da farkli cikarsa parca kendi ekseninde 90 derece dondurulur.</summary>
        public double CheckExtent;
        public Vector3 CheckDir = new Vector3(0, 0, 0);

        public PlaneSpec StartFitting;
        public PlaneSpec EndFitting;
        public PlaneSpec StartCutPlane;
        public PlaneSpec EndCutPlane;

        public string AssemblyGroup;
        public bool IsGroupMainPart;
        public string ParentAssemblyGroup;
        public bool ConnectAsSubAssembly;
        public bool ConnectAsSiteWeld;
        public string PartTag;
    }

    public class ContourPlateSpec
    {
        public List<Point3> Points = new List<Point3>();
        public List<ContourPointSpec> DetailedPoints = new List<ContourPointSpec>();
        public double Thickness;
        public string Material;
        public string Name;
        public string PartPrefix;
        public int PartStartNumber = 1;
        public string AssemblyPrefix;
        public int AssemblyStartNumber = 1;
        public string Class;
        public BeamDepth DepthPosition = BeamDepth.Middle;

        public string AssemblyGroup;
        public bool IsGroupMainPart;
        public string ParentAssemblyGroup;
        public bool ConnectAsSubAssembly;
        public bool ConnectAsSiteWeld;
        public string PartTag;
    }

    public class BoltSpec
    {
        public Point3 FirstPosition;
        public Point3 SecondPosition;
        public ProfileRotation Rotation = ProfileRotation.Top;
        public double BoltSize = 16.0;
        public string BoltStandard = "8.8XOX";
        public double Tolerance = 2.0;
        public double CutLength = 80.0;
        public bool CreateBolts = false;
        public List<double> DistX = new List<double>();
        public List<double> DistY = new List<double>();
        public string PrimaryPartTag;
        public string SecondaryPartTag;
    }

    public class PolyBeamPointSpec
    {
        public Point3 Point;
        public double RoundingRadius;
        public PolyBeamPointSpec(Point3 pt, double radius) { Point = pt; RoundingRadius = radius; }
    }

    public class PolyBeamSpec
    {
        public List<PolyBeamPointSpec> Points = new List<PolyBeamPointSpec>();
        public string Profile;
        public string Material;
        public string Name;
        public string PartPrefix;
        public int PartStartNumber = 1;
        public string AssemblyPrefix;
        public int AssemblyStartNumber = 1;
        public string Class;
        public BeamPlane PlanePosition = BeamPlane.Middle;
        public BeamDepth DepthPosition = BeamDepth.Middle;
        public ProfileRotation Rotation = ProfileRotation.Top;

        public string AssemblyGroup;
        public bool IsGroupMainPart;
        public string ParentAssemblyGroup;
        public bool ConnectAsSubAssembly;
        public bool ConnectAsSiteWeld;
    }

    public class StairGeometryResult
    {
        public double TotalRise;
        public int RiserCount;
        public double RiserHeight;
        public double FirstRiserHeight;
        public double ActualGoing;
        public double TotalRun;
        public double SlopeAngleDeg;
        public int TreadCount;
        public Point3 TopEndPoint;
        public double SupportZGap;
        public List<BeamSpec> Beams = new List<BeamSpec>();
        public List<ContourPlateSpec> Plates = new List<ContourPlateSpec>();
        public List<PolyBeamSpec> PolyBeams = new List<PolyBeamSpec>();
        public List<BoltSpec> Bolts = new List<BoltSpec>();
        public List<string> Warnings = new List<string>();
        public List<string> Errors = new List<string>();
        public bool Success { get { return Errors.Count == 0; } }
    }
}
