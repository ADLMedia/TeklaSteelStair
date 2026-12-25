using System;
using System.Collections.Generic;
using System.Globalization;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines.Railing
{
    internal class RailNode
    {
        public Point3 BasePt;       // Yurume/burun hatti uzerindeki 3B nokta
        public double RailHeight;   // Kolda Hf, sahanlikta Hl
        public bool IsLanding;
        public Vector3 OutNormal;   // Merdiven disina dogru birim yatay vektor
        public int FlightIndex;     // -1 ise sahanlik/doner
        public bool BreakAfter;     // Korkuluk bu noktada biter, sonraki noktadan yeni hat baslar

        public RailNode(Point3 basePt, double railHeight, bool isLanding, Vector3 outNormal, int flightIndex = -1)
        {
            BasePt = basePt;
            RailHeight = railHeight;
            IsLanding = isLanding;
            OutNormal = outNormal;
            FlightIndex = flightIndex;
        }
    }

    internal class PostPlacement
    {
        public Point3 BasePt;
        public Point3 TopPt;
        public bool IsLanding;
        public Vector3 OutNormal;
        public Vector3 TangentDir;
        public double Slope;
        public int SegmentIndex;
    }

    internal class RailRunContext
    {
        public StairParameters Params;
        public StairLayoutPlan Plan;
        public StairGeometryResult Result;
        public int SideSign;
        public string SideKey;
        public RailingMountType FlightMount;
        public RailingMountType LandingMount;
        public double FlightHeight;
        public double LandingHeight;
        public string AsmGroup;
        public string ParentGroup;
        public bool AsSubAsm;
        public string AsmPrefix;
        public int AsmStart;
        public bool IsMainPlaced;

        public double TopRailH;
        public double TopRailW;
        public double MidRailH;
        public double MidRailW;
        public double PostH;
        public double PostW;

        public string TopProf, TopMat, TopCls, TopName, TopPre;
        public int TopNo;
        public string MidProf, MidMat, MidCls, MidName, MidPre;
        public int MidNo;
        public string PostProf, PostMat, PostCls, PostName, PostPre;
        public int PostNo;
        public string BalProf, BalMat, BalCls, BalName, BalPre;
        public int BalNo;
    }

    internal static class RailingHelpers
    {
        public static RailingMountType ResolveFlightMount(StairParameters p)
        {
            if (p.RailingMountType != RailingMountType.AutoByStringer)
                return p.RailingMountType;

            if (p.StringerType == StringerType.PlateStraight) return RailingMountType.TopWelded;
            if (p.StringerType == StringerType.PlateSawtooth) return RailingMountType.SideBoltedPlate;
            return RailingMountType.TreadSideMounted;
        }

        public static RailingMountType ResolveLandingMount(StairParameters p, RailingMountType flightMount)
        {
            switch (p.RailingLandingMount)
            {
                case RailingLandingMountType.TopWelded: return RailingMountType.TopWelded;
                case RailingLandingMountType.TopBasePlate: return RailingMountType.TopBasePlate;
                case RailingLandingMountType.SideBoltedPlate: return RailingMountType.SideBoltedPlate;
                case RailingLandingMountType.SideBracketAngle: return RailingMountType.SideBracketAngle;
                case RailingLandingMountType.SideStandoffBracket: return RailingMountType.SideStandoffBracket;
                default: return flightMount;
            }
        }

        public static bool IsSideMount(RailingMountType mount)
        {
            return mount == RailingMountType.SideBoltedPlate
                || mount == RailingMountType.SideStandoffBracket
                || mount == RailingMountType.TreadSideMounted
                || mount == RailingMountType.SideBracketAngle;
        }

        public static double GetLateralOffsetFromCenter(StairParameters p, RailingMountType mount)
        {
            bool isPlate = (p.StringerType == StringerType.PlateStraight || p.StringerType == StringerType.PlateSawtooth);
            double tPlate = isPlate ? Math.Max(1.0, p.PlateThickness) : 0.0;
            double halfW = p.StairWidth / 2.0;

            if (!IsSideMount(mount))
            {
                if (isPlate)
                    return halfW + tPlate / 2.0;
                return Math.Max(10.0, halfW - Math.Min(Math.Max(0.0, p.RailingSideOffset), halfW * 0.45));
            }
            return Math.Max(10.0, halfW + tPlate + p.RailingSideOffset);
        }

        public static double GetStraightPlateTopLift(StairParameters p, RailingMountType mount, bool isLanding, double slope)
        {
            if (IsSideMount(mount) || p.StringerType != StringerType.PlateStraight) return 0.0;
            return isLanding ? p.PlateTopMargin : (p.PlateTopMargin * Math.Sqrt(1.0 + slope * slope));
        }

        public static double GetRailLateralShift(RailRunContext ctx, int sideSign)
        {
            // Dikme ic/dis yuzune kaynakli modlarda kayitlari dikme yuzune ofsetle
            double postSpan = ctx.PostW;
            if (ctx.Params.RailingPostStyle == RailingPostStyle.TwinFlatBar)
                postSpan = Math.Max(4.0, ctx.Params.RailingTwinGap) + 2.0 * Math.Min(ctx.PostH, ctx.PostW);

            double shiftMag = postSpan * 0.5 + ctx.MidRailW * 0.5;
            if (ctx.Params.RailingRailMountStyle == RailingRailMountStyle.FaceMountedInner)
                return -shiftMag; // OutNormal'in tersi -> merdiven icine dogru
            if (ctx.Params.RailingRailMountStyle == RailingRailMountStyle.FaceMountedOuter)
                return +shiftMag; // OutNormal yonunde -> merdiven disina dogru
            return 0.0;
        }

        /// <summary>
        /// Tekla stilinde aralik/kot listesini cozer: orn. "150 3*1100 150" veya "250 550 850".
        /// </summary>
        public static List<double> ParseTeklaNumberList(string spec)
        {
            var result = new List<double>();
            if (string.IsNullOrEmpty(spec)) return result;
            string[] tokens = BoltGridHelper.NormalizeDecimalComma(spec).Split(new[] { ' ', ',', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string tok in tokens)
            {
                int star = tok.IndexOf('*');
                if (star > 0)
                {
                    int count;
                    double val;
                    if (int.TryParse(tok.Substring(0, star).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out count) &&
                        double.TryParse(tok.Substring(star + 1).Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                    {
                        count = Math.Max(0, Math.Min(50, count));
                        for (int i = 0; i < count; i++) result.Add(val);
                    }
                }
                else
                {
                    double val;
                    if (double.TryParse(tok.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                        result.Add(val);
                }
            }
            return result;
        }

        /// <summary>
        /// Verilen baglanti noktasina en yakin etiketli limon saci, limon kirisi veya basamak yan kirisini bulur.
        /// Boylece Tekla civatalari hem dikme plakasini hem gercek merdiven limonu/basamagini birlikte deler!
        /// </summary>
        public static string FindNearestHostTag(StairGeometryResult res, Point3 pt, double maxDist)
        {
            string bestTag = null;
            double bestD = maxDist;

            // 1) Limon & sahanlik yan saclari (STR_PL_*, STR_LPL_*, STR_TLPL_*, STR_WPL_*)
            for (int i = 0; i < res.Plates.Count; i++)
            {
                ContourPlateSpec pl = res.Plates[i];
                if (string.IsNullOrEmpty(pl.PartTag) || !pl.PartTag.StartsWith("STR_")) continue;
                if (pl.Points == null || pl.Points.Count < 3) continue;
                double d = PointToBoundingBoxDist(pt, pl.Points);
                if (d < bestD)
                {
                    bestD = d;
                    bestTag = pl.PartTag;
                }
            }

            // 2) Profil limon kirisleri (STR_BM_*) ve basamak yan cerceveleri (TRD_L_*, TRD_R_*)
            for (int i = 0; i < res.Beams.Count; i++)
            {
                BeamSpec bm = res.Beams[i];
                if (string.IsNullOrEmpty(bm.PartTag)) continue;
                if (!bm.PartTag.StartsWith("STR_") && !bm.PartTag.StartsWith("TRD_")) continue;
                double d = PointToSegmentDist(pt, bm.Start, bm.End);
                if (d < bestD)
                {
                    bestD = d;
                    bestTag = bm.PartTag;
                }
            }

            return bestTag;
        }

        private static double PointToBoundingBoxDist(Point3 pt, List<Point3> poly)
        {
            double minX = double.MaxValue, maxX = double.MinValue;
            double minY = double.MaxValue, maxY = double.MinValue;
            double minZ = double.MaxValue, maxZ = double.MinValue;
            for (int i = 0; i < poly.Count; i++)
            {
                Point3 q = poly[i];
                if (q.X < minX) minX = q.X; if (q.X > maxX) maxX = q.X;
                if (q.Y < minY) minY = q.Y; if (q.Y > maxY) maxY = q.Y;
                if (q.Z < minZ) minZ = q.Z; if (q.Z > maxZ) maxZ = q.Z;
            }
            double dx = pt.X < minX ? minX - pt.X : (pt.X > maxX ? pt.X - maxX : 0.0);
            double dy = pt.Y < minY ? minY - pt.Y : (pt.Y > maxY ? pt.Y - maxY : 0.0);
            double dz = pt.Z < minZ ? minZ - pt.Z : (pt.Z > maxZ ? pt.Z - maxZ : 0.0);
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        private static double PointToSegmentDist(Point3 p, Point3 a, Point3 b)
        {
            Vector3 ab = b - a;
            double len2 = ab.X * ab.X + ab.Y * ab.Y + ab.Z * ab.Z;
            if (len2 < 1e-6) return p.DistanceTo(a);
            double t = ((p.X - a.X) * ab.X + (p.Y - a.Y) * ab.Y + (p.Z - a.Z) * ab.Z) / len2;
            if (t < 0.0) t = 0.0;
            else if (t > 1.0) t = 1.0;
            Point3 proj = new Point3(a.X + t * ab.X, a.Y + t * ab.Y, a.Z + t * ab.Z);
            return p.DistanceTo(proj);
        }

        public static void EmitRailingBolts(
            StairParameters p, Point3 p1, Point3 p2, ProfileRotation rot,
            string primaryTag, string secondaryTag, double cutLength, StairGeometryResult res)
        {
            if (p.RailingBoltMode == BoltCreationMode.None) return;
            List<double> xs, ys;
            BoltGridHelper.BuildXY(p.RailingBoltDistX, p.RailingBoltDistY, p.RailingBoltDeleteList, out xs, out ys);
            if (xs.Count == 0) return;

            res.Bolts.Add(new BoltSpec
            {
                FirstPosition = p1,
                SecondPosition = p2,
                Rotation = rot,
                BoltSize = p.RailingBoltDiameter > 0 ? p.RailingBoltDiameter : 12.0,
                BoltStandard = string.IsNullOrEmpty(p.BoltStandard) ? "8.8XOX" : p.BoltStandard,
                Tolerance = p.BoltTolerance >= 0 ? p.BoltTolerance : 2.0,
                CutLength = Math.Max(30.0, cutLength),
                CreateBolts = (p.RailingBoltMode == BoltCreationMode.BoltsAndHoles),
                DistX = xs,
                DistY = ys,
                PrimaryPartTag = primaryTag,
                SecondaryPartTag = string.IsNullOrEmpty(secondaryTag) ? primaryTag : secondaryTag
            });
        }
    }
}
