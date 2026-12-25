using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;

namespace StairCore.Engines
{
    public class FlightSegment
    {
        public int Index;
        public Point3 Origin;
        public Vector3 DirX;
        public Vector3 DirY;
        public int RiserCount;
        public int TreadCount;
        public int FirstGlobalStepIndex;
        public double Going;
        public double RiserHeight;
        public double Width;
        public bool IsBottomFlight;
        public bool IsTopFlight;

        /// <summary>Mevcut dosemenin (dunya Z = 0) kol yerel kotu; yalniz alt kolda anlamli.</summary>
        public double FloorZ { get { return IsBottomFlight ? -Origin.Z : 0.0; } }

        public double RunLength { get { return TreadCount * Going; } }

        public Point3 ToWorld(double xLocal, double yLocal, double zLocal)
        {
            return new Point3(
                Origin.X + DirX.X * xLocal + DirY.X * yLocal,
                Origin.Y + DirX.Y * xLocal + DirY.Y * yLocal,
                Origin.Z + zLocal);
        }
    }

    public class LandingSegment
    {
        public double Elevation;
        public double MinX, MaxX, MinY, MaxY;
        public List<Point3> Corners = new List<Point3>();
        public Point3 EntryCenter;
        public Point3 ExitCenter;
        public Vector3 DirX = new Vector3(1, 0, 0);
        public Vector3 DirY = new Vector3(0, 1, 0);
        public bool Is180;
        public bool IsTopLanding;
        public bool IsStraightLanding;
        public int TurnSign; // +1 = Left (+Y), -1 = Right (-Y)
    }

    public class WinderStep
    {
        public int GlobalStepIndex;
        public double TopZ;
        public Point3 Pivot;
        public Point3 Centroid;
        public Point3 FrontOuter; // Basamagin cikista ilk basilan (on) kenarinin dis ucu; on kenar = Pivot -> FrontOuter
        public Point3 BackOuter;  // Arka kenarin dis ucu
        public List<Point3> Polygon = new List<Point3>(); // 3 veya 4 kose (duzgun disbukey)
        public double SectorAngleDeg;
    }

    public class StairLayoutPlan
    {
        public RiserResult RiserInfo;
        public List<FlightSegment> Flights = new List<FlightSegment>();
        public LandingSegment Landing;
        public LandingSegment TopLanding;
        public List<WinderStep> Winders = new List<WinderStep>();
        public int TotalTreads;
    }

    public static class LayoutEngine
    {
        /// <summary>Secilen merdiven tipinin geometrik olarak kurulabildigi en az riht adedi.</summary>
        public static int MinRiserCount(StairLayoutType layout)
        {
            switch (layout)
            {
                case StairLayoutType.Straight: return 2;
                case StairLayoutType.Turn90Winder3Right:
                case StairLayoutType.Turn90Winder3Left: return 4;
                case StairLayoutType.Turn90Winder4Right:
                case StairLayoutType.Turn90Winder4Left: return 5;
                default: return 4; // 2 + 2 riht
            }
        }

        public static StairLayoutPlan Compute(StairParameters p, RiserResult r)
        {
            var plan = new StairLayoutPlan { RiserInfo = r };
            double W = p.StairWidth;
            double G = r.ActualGoing;
            double h = r.RiserHeight;
            double e0 = r.FirstRiserExtra; // alt kolun basamaklari dosemeden bu kadar yukari kayar; zemin Z = 0 kalir
            int N = r.RiserCount;

            if (p.LayoutType == StairLayoutType.Straight)
            {
                int tc = p.IncludeTopTread ? N : Math.Max(1, N - 1);
                plan.Flights.Add(new FlightSegment
                {
                    Index = 0,
                    Origin = new Point3(0, 0, e0),
                    DirX = new Vector3(1, 0, 0),
                    DirY = new Vector3(0, 1, 0),
                    RiserCount = N,
                    TreadCount = tc,
                    FirstGlobalStepIndex = 0,
                    Going = G,
                    RiserHeight = h,
                    Width = W,
                    IsBottomFlight = true,
                    IsTopFlight = true
                });
                plan.TotalTreads = tc;
                if (p.TopLandingEnabled && p.TopLandingLength > 0)
                    plan.TopLanding = BuildTopLanding(p, r, plan);
                return plan;
            }

            if (p.LayoutType == StairLayoutType.StraightWithLanding)
            {
                int n1s = Clamp(p.FirstFlightRisers, 2, Math.Max(2, N - 2));
                int n2s = Math.Max(1, N - n1s);
                int t1s = Math.Max(1, n1s - 1);
                int t2s = p.IncludeTopTread ? n2s : Math.Max(1, n2s - 1);
                double xL0 = t1s * G;
                double xL1 = xL0 + Math.Max(1.0, p.LandingLength);
                double zL = e0 + n1s * h;

                plan.Flights.Add(new FlightSegment
                {
                    Index = 0, Origin = new Point3(0, 0, e0),
                    DirX = new Vector3(1, 0, 0), DirY = new Vector3(0, 1, 0),
                    RiserCount = n1s, TreadCount = t1s, FirstGlobalStepIndex = 0,
                    Going = G, RiserHeight = h, Width = W,
                    IsBottomFlight = true, IsTopFlight = false
                });
                plan.Landing = new LandingSegment
                {
                    Elevation = zL, MinX = xL0, MaxX = xL1, MinY = -W / 2.0, MaxY = W / 2.0,
                    EntryCenter = new Point3(xL0, 0, zL), ExitCenter = new Point3(xL1, 0, zL),
                    DirX = new Vector3(1, 0, 0), DirY = new Vector3(0, 1, 0),
                    Is180 = false, IsTopLanding = false, IsStraightLanding = true, TurnSign = 0,
                    Corners = new List<Point3>
                    {
                        new Point3(xL0, -W / 2.0, zL), new Point3(xL1, -W / 2.0, zL),
                        new Point3(xL1, W / 2.0, zL), new Point3(xL0, W / 2.0, zL)
                    }
                };
                plan.Flights.Add(new FlightSegment
                {
                    Index = 1, Origin = new Point3(xL1, 0, zL),
                    DirX = new Vector3(1, 0, 0), DirY = new Vector3(0, 1, 0),
                    RiserCount = n2s, TreadCount = t2s, FirstGlobalStepIndex = t1s,
                    Going = G, RiserHeight = h, Width = W,
                    IsBottomFlight = false, IsTopFlight = true
                });
                plan.TotalTreads = t1s + t2s;
                if (p.TopLandingEnabled && p.TopLandingLength > 0)
                    plan.TopLanding = BuildTopLanding(p, r, plan);
                return plan;
            }

            bool isLeft = p.LayoutType == StairLayoutType.Turn90LandingLeft
                       || p.LayoutType == StairLayoutType.Turn90Winder3Left
                       || p.LayoutType == StairLayoutType.Turn90Winder4Left
                       || p.LayoutType == StairLayoutType.Turn180LandingLeft;
            int turnSign = isLeft ? 1 : -1;

            bool is90Landing = p.LayoutType == StairLayoutType.Turn90LandingRight || p.LayoutType == StairLayoutType.Turn90LandingLeft;
            bool is90Winder = p.LayoutType == StairLayoutType.Turn90Winder3Right || p.LayoutType == StairLayoutType.Turn90Winder3Left
                           || p.LayoutType == StairLayoutType.Turn90Winder4Right || p.LayoutType == StairLayoutType.Turn90Winder4Left;
            bool is180 = p.LayoutType == StairLayoutType.Turn180LandingRight || p.LayoutType == StairLayoutType.Turn180LandingLeft;

            if (is90Landing)
            {
                int n1 = Clamp(p.FirstFlightRisers, 2, Math.Max(2, N - 2));
                int n2 = Math.Max(1, N - n1);
                int t1 = Math.Max(1, n1 - 1);
                int t2 = p.IncludeTopTread ? n2 : Math.Max(1, n2 - 1);
                double xLand0 = t1 * G;
                double landLen = Math.Max(1.0, p.LandingLength);
                double zLand = e0 + n1 * h;

                plan.Flights.Add(new FlightSegment
                {
                    Index = 0,
                    Origin = new Point3(0, 0, e0),
                    DirX = new Vector3(1, 0, 0),
                    DirY = new Vector3(0, 1, 0),
                    RiserCount = n1,
                    TreadCount = t1,
                    FirstGlobalStepIndex = 0,
                    Going = G,
                    RiserHeight = h,
                    Width = W,
                    IsBottomFlight = true,
                    IsTopFlight = false
                });

                // Sahanlik: X in [xLand0, xLand0 + landLen], Y in [-W/2, +W/2] (kullanici Ls degerine birebir uyar)
                double xLand1 = xLand0 + landLen;
                double xF2Center = (landLen >= W) ? (xLand1 - W / 2.0) : (xLand0 + landLen / 2.0);
                plan.Landing = new LandingSegment
                {
                    Elevation = zLand,
                    MinX = xLand0,
                    MaxX = xLand1,
                    MinY = -W / 2.0,
                    MaxY = W / 2.0,
                    EntryCenter = new Point3(xLand0, 0, zLand),
                    ExitCenter = new Point3(xF2Center, turnSign * W / 2.0, zLand),
                    DirX = new Vector3(1, 0, 0),
                    DirY = new Vector3(0, 1, 0),
                    Is180 = false,
                    IsTopLanding = false,
                    TurnSign = turnSign,
                    Corners = new List<Point3>
                    {
                        new Point3(xLand0, -W / 2.0, zLand),
                        new Point3(xLand1, -W / 2.0, zLand),
                        new Point3(xLand1, W / 2.0, zLand),
                        new Point3(xLand0, W / 2.0, zLand)
                    }
                };

                // 2. kol: sahanligin yan kenarindan turnSign * Y yonunde cikar
                Vector3 dir2X = new Vector3(0, turnSign, 0);
                Vector3 dir2Y = new Vector3(-dir2X.Y, dir2X.X, 0);
                plan.Flights.Add(new FlightSegment
                {
                    Index = 1,
                    Origin = new Point3(xF2Center, turnSign * W / 2.0, zLand),
                    DirX = dir2X,
                    DirY = dir2Y,
                    RiserCount = n2,
                    TreadCount = t2,
                    FirstGlobalStepIndex = t1,
                    Going = G,
                    RiserHeight = h,
                    Width = W,
                    IsBottomFlight = false,
                    IsTopFlight = true
                });

                plan.TotalTreads = t1 + t2;
                if (p.TopLandingEnabled && p.TopLandingLength > 0)
                    plan.TopLanding = BuildTopLanding(p, r, plan);
                return plan;
            }

            if (is90Winder)
            {
                int wCount = (p.LayoutType == StairLayoutType.Turn90Winder4Right || p.LayoutType == StairLayoutType.Turn90Winder4Left) ? 4 : 3;
                int maxN1 = Math.Max(1, N - wCount);
                int n1 = Clamp(p.FirstFlightRisers, 1, maxN1);
                int t1 = Math.Max(0, n1 - 1);
                // Ilk doner basamak 1. kolun son rihtini kullanir: donusten sonra N - (n1 + wCount - 1) riht kalir
                int n2 = Math.Max(1, N - n1 - wCount + 1);
                int t2 = p.IncludeTopTread ? n2 : Math.Max(0, n2 - 1);
                double xBox0 = t1 * G;
                double xBox1 = xBox0 + W;
                double y0 = -W / 2.0;
                double y1 = W / 2.0;

                if (t1 > 0)
                {
                    plan.Flights.Add(new FlightSegment
                    {
                        Index = 0,
                        Origin = new Point3(0, 0, e0),
                        DirX = new Vector3(1, 0, 0),
                        DirY = new Vector3(0, 1, 0),
                        RiserCount = n1,
                        TreadCount = t1,
                        FirstGlobalStepIndex = 0,
                        Going = G,
                        RiserHeight = h,
                        Width = W,
                        IsBottomFlight = true,
                        IsTopFlight = false
                    });
                }

                // Kose W x W icinde tam 3 veya 4 acili doner basamak (esit 30 deg veya 22.5 deg sektorler)
                double sectorDeg = 90.0 / wCount;
                for (int k = 0; k < wCount; k++)
                {
                    double zTop = e0 + (n1 + k) * h;
                    var ws = BuildWinderStep(t1 + k, zTop, xBox0, xBox1, y0, y1, turnSign, k, wCount, sectorDeg);
                    plan.Winders.Add(ws);
                }

                // 2. kol: kose karesinin cikis kenarindan turnSign * Y yonunde devam eder
                double zAfterWinder = e0 + (n1 + wCount - 1) * h;
                Vector3 dir2X = new Vector3(0, turnSign, 0);
                Vector3 dir2Y = new Vector3(-dir2X.Y, dir2X.X, 0);
                if (t2 > 0)
                {
                    plan.Flights.Add(new FlightSegment
                    {
                        Index = 1,
                        Origin = new Point3(xBox0 + W / 2.0, turnSign * W / 2.0, zAfterWinder),
                        DirX = dir2X,
                        DirY = dir2Y,
                        RiserCount = n2,
                        TreadCount = t2,
                        FirstGlobalStepIndex = t1 + wCount,
                        Going = G,
                        RiserHeight = h,
                        Width = W,
                        IsBottomFlight = false,
                        IsTopFlight = true
                    });
                }

                plan.TotalTreads = t1 + wCount + t2;
                if (p.TopLandingEnabled && p.TopLandingLength > 0)
                    plan.TopLanding = BuildTopLanding(p, r, plan,
                        fallbackOrigin: new Point3(xBox0 + W / 2.0, turnSign * W / 2.0, r.TotalRise),
                        fallbackDirX: dir2X, fallbackDirY: dir2Y);
                return plan;
            }

            if (is180)
            {
                // 180 derece U merdiven: ara sahanlik ZORUNLU
                int n1 = Clamp(p.FirstFlightRisers, 2, Math.Max(2, N - 2));
                int n2 = Math.Max(1, N - n1);
                int t1 = Math.Max(1, n1 - 1);
                int t2 = p.IncludeTopTread ? n2 : Math.Max(1, n2 - 1);
                double xLand0 = t1 * G;
                double landDepth = Math.Max(1.0, p.LandingLength);
                double xLand1 = xLand0 + landDepth;
                double gap = Math.Max(0.0, p.FlightGap);
                double zLand = e0 + n1 * h;

                plan.Flights.Add(new FlightSegment
                {
                    Index = 0,
                    Origin = new Point3(0, 0, e0),
                    DirX = new Vector3(1, 0, 0),
                    DirY = new Vector3(0, 1, 0),
                    RiserCount = n1,
                    TreadCount = t1,
                    FirstGlobalStepIndex = 0,
                    Going = G,
                    RiserHeight = h,
                    Width = W,
                    IsBottomFlight = true,
                    IsTopFlight = false
                });

                double yF2Center = turnSign * (W + gap);
                double minY = isLeft ? -W / 2.0 : yF2Center - W / 2.0;
                double maxY = isLeft ? yF2Center + W / 2.0 : W / 2.0;

                plan.Landing = new LandingSegment
                {
                    Elevation = zLand,
                    MinX = xLand0,
                    MaxX = xLand1,
                    MinY = minY,
                    MaxY = maxY,
                    EntryCenter = new Point3(xLand0, 0, zLand),
                    ExitCenter = new Point3(xLand0, yF2Center, zLand),
                    DirX = new Vector3(1, 0, 0),
                    DirY = new Vector3(0, 1, 0),
                    Is180 = true,
                    IsTopLanding = false,
                    TurnSign = turnSign,
                    Corners = new List<Point3>
                    {
                        new Point3(xLand0, minY, zLand),
                        new Point3(xLand1, minY, zLand),
                        new Point3(xLand1, maxY, zLand),
                        new Point3(xLand0, maxY, zLand)
                    }
                };

                // 2. kol: -X yonunde paralel donus
                plan.Flights.Add(new FlightSegment
                {
                    Index = 1,
                    Origin = new Point3(xLand0, yF2Center, zLand),
                    DirX = new Vector3(-1, 0, 0),
                    DirY = new Vector3(0, -1, 0),
                    RiserCount = n2,
                    TreadCount = t2,
                    FirstGlobalStepIndex = t1,
                    Going = G,
                    RiserHeight = h,
                    Width = W,
                    IsBottomFlight = false,
                    IsTopFlight = true
                });

                plan.TotalTreads = t1 + t2;
                if (p.TopLandingEnabled && p.TopLandingLength > 0)
                    plan.TopLanding = BuildTopLanding(p, r, plan);
                return plan;
            }

            return plan;
        }

        private static LandingSegment BuildTopLanding(
            StairParameters p, RiserResult r, StairLayoutPlan plan,
            Point3 fallbackOrigin = default(Point3), Vector3 fallbackDirX = default(Vector3), Vector3 fallbackDirY = default(Vector3))
        {
            double len = Math.Max(1.0, p.TopLandingLength);
            double W = p.StairWidth;
            double zTop = r.TotalRise;

            Point3 entryCenter;
            Vector3 dirX, dirY;

            FlightSegment topFl = null;
            for (int i = plan.Flights.Count - 1; i >= 0; i--)
            {
                if (plan.Flights[i].IsTopFlight && plan.Flights[i].TreadCount > 0)
                {
                    topFl = plan.Flights[i];
                    break;
                }
            }

            if (topFl != null)
            {
                Point3 endPt = topFl.ToWorld(topFl.RunLength, 0, 0);
                entryCenter = new Point3(endPt.X, endPt.Y, zTop);
                dirX = topFl.DirX;
                dirY = topFl.DirY;
            }
            else
            {
                entryCenter = new Point3(fallbackOrigin.X, fallbackOrigin.Y, zTop);
                dirX = (fallbackDirX.Length > 0.5) ? fallbackDirX : new Vector3(1, 0, 0);
                dirY = (fallbackDirY.Length > 0.5) ? fallbackDirY : new Vector3(0, 1, 0);
            }

            Point3 c0 = new Point3(entryCenter.X - dirY.X * (W / 2.0), entryCenter.Y - dirY.Y * (W / 2.0), zTop);
            Point3 c1 = new Point3(c0.X + dirX.X * len, c0.Y + dirX.Y * len, zTop);
            Point3 c2 = new Point3(c1.X + dirY.X * W, c1.Y + dirY.Y * W, zTop);
            Point3 c3 = new Point3(c0.X + dirY.X * W, c0.Y + dirY.Y * W, zTop);

            double minX = Math.Min(Math.Min(c0.X, c1.X), Math.Min(c2.X, c3.X));
            double maxX = Math.Max(Math.Max(c0.X, c1.X), Math.Max(c2.X, c3.X));
            double minY = Math.Min(Math.Min(c0.Y, c1.Y), Math.Min(c2.Y, c3.Y));
            double maxY = Math.Max(Math.Max(c0.Y, c1.Y), Math.Max(c2.Y, c3.Y));

            return new LandingSegment
            {
                Elevation = zTop,
                MinX = minX,
                MaxX = maxX,
                MinY = minY,
                MaxY = maxY,
                EntryCenter = entryCenter,
                ExitCenter = new Point3(entryCenter.X + dirX.X * len, entryCenter.Y + dirX.Y * len, zTop),
                DirX = dirX,
                DirY = dirY,
                Is180 = false,
                IsTopLanding = true,
                TurnSign = 0,
                Corners = new List<Point3>
                {
                    new Point3(minX, minY, zTop),
                    new Point3(maxX, minY, zTop),
                    new Point3(maxX, maxY, zTop),
                    new Point3(minX, maxY, zTop)
                }
            };
        }

        private static WinderStep BuildWinderStep(
            int globalIdx, double topZ, double x0, double x1, double y0, double y1,
            int turnSign, int k, int wCount, double sectorDeg)
        {
            // Sag donus (-1): ic kose pivot (x0, y0), dis kose (x1, y1), aci 90 -> 0 deg
            // Sol donus (+1): ic kose pivot (x0, y1), dis kose (x1, y0), aci -90 -> 0 deg
            double cx = x0;
            double cy = turnSign < 0 ? y0 : y1;
            double ox = x1;
            double oy = turnSign < 0 ? y1 : y0;

            double a0Deg, a1Deg;
            if (turnSign < 0)
            {
                a0Deg = 90.0 - k * sectorDeg;
                a1Deg = 90.0 - (k + 1) * sectorDeg;
            }
            else
            {
                a0Deg = -90.0 + k * sectorDeg;
                a1Deg = -90.0 + (k + 1) * sectorDeg;
            }

            Point3 pStart = ClipRayToBox(cx, cy, a0Deg * Math.PI / 180.0, x0, x1, y0, y1, topZ);
            Point3 pEnd = ClipRayToBox(cx, cy, a1Deg * Math.PI / 180.0, x0, x1, y0, y1, topZ);
            Point3 pivot = new Point3(cx, cy, topZ);

            var poly = new List<Point3> { pivot, pStart };
            // Dis kose (45 veya -45 deg) sektorun icinde kaliyorsa 4. kose olarak ekle
            double cornerDeg = turnSign < 0 ? 45.0 : -45.0;
            bool containsCorner = turnSign < 0
                ? (a1Deg < cornerDeg - 1e-4 && a0Deg > cornerDeg + 1e-4)
                : (a0Deg < cornerDeg - 1e-4 && a1Deg > cornerDeg + 1e-4);
            if (containsCorner)
                poly.Add(new Point3(ox, oy, topZ));
            poly.Add(pEnd);

            // Saat yonunun tersi (CCW) sira garanti et
            if (SignedAreaXY(poly) < 0)
                poly.Reverse();

            double sx = 0, sy = 0;
            foreach (var pt in poly) { sx += pt.X; sy += pt.Y; }
            var centroid = new Point3(sx / poly.Count, sy / poly.Count, topZ);

            return new WinderStep
            {
                GlobalStepIndex = globalIdx,
                TopZ = topZ,
                Pivot = pivot,
                FrontOuter = pStart,
                BackOuter = pEnd,
                Centroid = centroid,
                Polygon = poly,
                SectorAngleDeg = sectorDeg
            };
        }

        private static Point3 ClipRayToBox(double cx, double cy, double rad, double x0, double x1, double y0, double y1, double z)
        {
            double dx = Math.Cos(rad), dy = Math.Sin(rad);
            double tBest = double.MaxValue;
            if (Math.Abs(dx) > 1e-9)
            {
                double tx = (dx > 0 ? x1 - cx : x0 - cx) / dx;
                if (tx > 1e-6 && tx < tBest)
                {
                    double yy = cy + tx * dy;
                    if (yy >= y0 - 1e-4 && yy <= y1 + 1e-4) tBest = tx;
                }
            }
            if (Math.Abs(dy) > 1e-9)
            {
                double ty = (dy > 0 ? y1 - cy : y0 - cy) / dy;
                if (ty > 1e-6 && ty < tBest)
                {
                    double xx = cx + ty * dx;
                    if (xx >= x0 - 1e-4 && xx <= x1 + 1e-4) tBest = ty;
                }
            }
            if (tBest > 1e9) tBest = 0;
            return new Point3(cx + tBest * dx, cy + tBest * dy, z);
        }

        private static double SignedAreaXY(List<Point3> poly)
        {
            double a = 0;
            for (int i = 0; i < poly.Count; i++)
            {
                Point3 p1 = poly[i];
                Point3 p2 = poly[(i + 1) % poly.Count];
                a += p1.X * p2.Y - p2.X * p1.Y;
            }
            return 0.5 * a;
        }

        private static int Clamp(int val, int min, int max)
        {
            if (max < min) return min;
            return val < min ? min : (val > max ? max : val);
        }
    }
}
