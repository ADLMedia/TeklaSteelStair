using System;
using System.Collections.Generic;
using System.Globalization;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines.Railing
{
    internal class PostPlacement
    {
        public double S;               // hat uzerindeki yer
        public Point3 P;               // eksen; Z = burun cizgisi / doseme kotu
        public Vector3 Out;            // merdiven disina dogru yatay birim vektor
        public Vector3 Run;            // hat yonunde yatay birim vektor
        public bool IsLanding;
        public double RailZ;           // ust kupeste ekseninin buradaki kotu
        public double RailSlope;
    }

    internal class RailRunContext
    {
        public StairParameters Params;
        public StairLayoutPlan Plan;
        public StairGeometryResult Result;
        public RailPath Path;
        public List<PostPlacement> Posts;
        public List<HostFace> Hosts;
        public double Lateral;         // kol ekseninden korkuluk eksenine
        public List<SZ> TopLine;       // ust kupeste ekseni
        public bool OnInsetStringer; // limon iceride: dikme basamaga degil kolla limona baglanir
        public bool Standalone;        // merdivensiz korkuluk: altinda model parcasi yok, doseme kenari secilen hattir
        public bool Closed;            // hat basladigi dikmede biter
        public double Floor;           // ayak kotu ile bitmis doseme arasindaki kaplama
        public string SideKey;
        public double PostLat;         // dikmenin (cift lamada takimin) enine olcusu
        public double PostRun;         // hat yonundeki olcusu
        public double LeafLat, LeafRun; // tek lamanin olculeri
        public RailingMountType FlightMount;
        public RailingMountType LandingMount;
        public double FlightHeight;
        public double LandingHeight;
        /// <summary>Kesintisiz kayitlarin uc dikmeden disari tasmasi; kapali hatta iki uc ayni dikmede bulusur.</summary>
        public double EndOver { get { return Closed ? 0.0 : PostRun / 2.0; } }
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
        /// <summary>Yatay/egimli eleman kesitinin dusey ve enine olculeri (Top/Below: yukseklik duseydir).</summary>
        public static void VerticalAndSide(string profile, ProfileRotation rot, out double vertical, out double side)
        {
            double h, w;
            ProfileDimensionParser.Parse(profile, out h, out w);
            bool turned = rot == ProfileRotation.Front || rot == ProfileRotation.Back;
            vertical = turned ? w : h;
            side = turned ? h : w;
        }

        /// <summary>Yatay yonun en yakin eksenden sapmasi (derece, -45..45); eksene paralelde tam 0.</summary>
        public static double Skew(Vector3 d)
        {
            double a = Math.Atan2(d.Y, d.X) * 180.0 / Math.PI;
            a -= 90.0 * Math.Round(a / 90.0);
            return Math.Abs(a) < 0.01 ? 0.0 : a;
        }

        public static bool IsRound(string profile)
        {
            string s = (profile ?? "").Trim().ToUpperInvariant();
            return s.StartsWith("D") || s.StartsWith("CHS") || s.StartsWith("RO") || s.StartsWith("RD") || s.StartsWith("PD") || s.StartsWith("PIPE");
        }

        public static bool IsSideMount(RailingMountType mount)
        {
            return mount == RailingMountType.SideBoltedPlate
                || mount == RailingMountType.SideStandoffBracket
                || mount == RailingMountType.TreadSideMounted
                || mount == RailingMountType.SideBracketAngle
                || mount == RailingMountType.SideWelded;
        }

        /// <summary>Kollarin dis yuzundeki limonun eksenden uzakligi; kenarda limon yoksa 0.</summary>
        public static double StringerFace(StairParameters p, StairLayoutPlan plan, List<HostFace> hosts, int side, out bool hollow)
        {
            hollow = false;
            double best = 0;
            foreach (FlightSegment fl in plan.Flights)
            {
                Vector3 n = fl.DirY * side;
                Point3 mid = fl.ToWorld(fl.RunLength / 2.0, 0, 0);
                foreach (HostFace f in hosts)
                {
                    if (!f.IsStringer || MountHosts.Dot(f.Normal, n) < 0.999) continue;
                    double g = MountHosts.Dot(f.Origin - mid, n), lo, hi;
                    if (g < p.StairWidth / 2.0 - 60.0 || g > p.StairWidth / 2.0 + 250.0) continue;
                    if (!f.ZRange(MountHosts.Dot(mid - f.Origin, f.Along), out lo, out hi)) continue;
                    if (g > best) { best = g; hollow = f.IsHollow; }
                }
            }
            return best;
        }

        /// <summary>Limon basamak kenarindan iceride ama kolla erisilecek uzaklikta mi?</summary>
        public static bool StringerInset(StairParameters p, StairLayoutPlan plan, List<HostFace> hosts, int side)
        {
            foreach (FlightSegment fl in plan.Flights)
            {
                Vector3 n = fl.DirY * side;
                Point3 mid = fl.ToWorld(fl.RunLength / 2.0, 0, 0);
                foreach (HostFace f in hosts)
                {
                    if (!f.IsStringer || MountHosts.Dot(f.Normal, n) < 0.999) continue;
                    double inset = p.StairWidth / 2.0 - MountHosts.Dot(f.Origin - mid, n), lo, hi;
                    if (inset >= 5.0 && inset <= 210.0 && f.ZRange(MountHosts.Dot(mid - f.Origin, f.Along), out lo, out hi)) return true;
                }
            }
            return false;
        }

        public static RailingMountType ResolveFlightMount(StairParameters p, double stringerFace, bool hollow, bool inset)
        {
            if (p.RailingMountType != RailingMountType.AutoByStringer) return p.RailingMountType;
            if (p.StringerType == StringerType.PlateStraight) return RailingMountType.TopWelded;
            if (stringerFace < 1.0) return inset ? RailingMountType.SideWelded : RailingMountType.TreadSideMounted;
            return hollow ? RailingMountType.SideWelded : RailingMountType.SideBoltedPlate;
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

        /// <summary>Kaydin eksenden kacikligi: dikmenin ic/dis yuzune kaynakli modlarda kayit yuzun disindadir.</summary>
        public static double FaceShift(RailRunContext ctx, double railSide)
        {
            if (ctx.Params.RailingRailMountStyle == RailingRailMountStyle.FaceMountedInner) return -(ctx.PostLat + railSide) * 0.5;
            if (ctx.Params.RailingRailMountStyle == RailingRailMountStyle.FaceMountedOuter) return (ctx.PostLat + railSide) * 0.5;
            return 0.0;
        }

        /// <summary>Duz yan sacin ust kenari basamak burnu cizgisinin bu kadar ustundedir.</summary>
        public static double PlateLift(StairParameters p, double slope)
        {
            return p.StringerType == StringerType.PlateStraight ? p.PlateTopMargin * Math.Sqrt(1.0 + slope * slope) : 0.0;
        }

        /// <summary>Merkezi c, iki ekseni ve yari boylari verilen dikdortgen sac.</summary>
        public static ContourPlateSpec Plate(RailRunContext ctx, Point3 c, Vector3 a, double halfA, Vector3 b, double halfB, double thk,
            string mat, string name, string pre, int no, string cls, string tag)
        {
            return new ContourPlateSpec
            {
                Points = new List<Point3> { c + a * -halfA + b * -halfB, c + a * halfA + b * -halfB, c + a * halfA + b * halfB, c + a * -halfA + b * halfB },
                Thickness = thk, Material = mat, Name = name, PartPrefix = pre, PartStartNumber = no,
                AssemblyPrefix = ctx.AsmPrefix, AssemblyStartNumber = ctx.AsmStart, Class = cls,
                DepthPosition = BeamDepth.Middle, AssemblyGroup = ctx.AsmGroup, IsGroupMainPart = false, PartTag = tag
            };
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
        /// Plaka merkezine civata/delik grubu. Delikler plaka ve arkadaki yuz icinde kenar mesafesini korur;
        /// sigmayan grup daraltilir, yine sigmazsa hic konmaz (plaka kaynaklanir).
        /// </summary>
        public static bool EmitBolts(StairParameters p, Point3 c, Vector3 x, Vector3 y, double halfX, double halfY, ProfileRotation rot,
            string plateTag, string hostTag, double cutLength, StairGeometryResult res)
        {
            if (p.RailingBoltMode == BoltCreationMode.None || string.IsNullOrEmpty(hostTag)) return false;
            List<double> xs, ys;
            BoltGridHelper.BuildXY(p.RailingBoltDistX, p.RailingBoltDistY, p.RailingBoltDeleteList, out xs, out ys);
            if (xs.Count == 0) return false;
            double dia = p.RailingBoltDiameter > 0 ? p.RailingBoltDiameter : 12.0;
            double hole = dia + (p.BoltTolerance >= 0 ? p.BoltTolerance : 2.0);
            if (!Fit(xs, halfX - 1.2 * hole, 2.4 * hole) || !Fit(ys, halfY - 1.2 * hole, 2.4 * hole)) return false;
            res.Bolts.Add(new BoltSpec
            {
                FirstPosition = c,
                SecondPosition = c + x * 100.0,
                Rotation = rot,
                BoltSize = dia,
                BoltStandard = string.IsNullOrEmpty(p.BoltStandard) ? "8.8XOX" : p.BoltStandard,
                Tolerance = p.BoltTolerance >= 0 ? p.BoltTolerance : 2.0,
                CutLength = Math.Max(30.0, cutLength),
                CreateBolts = p.RailingBoltMode == BoltCreationMode.BoltsAndHoles,
                DistX = xs, DistY = ys, PrimaryPartTag = plateTag, SecondaryPartTag = hostTag
            });
            return true;
        }

        private static bool Fit(List<double> v, double room, double minPitch)
        {
            double max = 0;
            foreach (double d in v) max = Math.Max(max, Math.Abs(d));
            if (room < 0) return false;
            if (max <= room) return true;
            double k = room / max;
            for (int i = 0; i < v.Count; i++) v[i] *= k;
            var u = new List<double>(v);
            u.Sort();
            for (int i = 1; i < u.Count; i++) if (u[i] - u[i - 1] > 0.5 && u[i] - u[i - 1] < minPitch) return false;
            return true;
        }
    }
}
