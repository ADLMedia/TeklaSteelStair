using System;

namespace StairCore.Math3D
{
    /// <summary>Saf 3D nokta (Tekla bagimsiz). Birim: mm.</summary>
    public struct Point3
    {
        public double X, Y, Z;
        public Point3(double x, double y, double z) { X = x; Y = y; Z = z; }

        public static Point3 operator +(Point3 p, Vector3 v) { return new Point3(p.X + v.X, p.Y + v.Y, p.Z + v.Z); }
        public static Vector3 operator -(Point3 a, Point3 b) { return new Vector3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public double DistanceTo(Point3 o) { return (this - o).Length; }
        public override string ToString() { return string.Format("({0:0.###}, {1:0.###}, {2:0.###})", X, Y, Z); }
    }

    public struct Vector3
    {
        public double X, Y, Z;
        public Vector3(double x, double y, double z) { X = x; Y = y; Z = z; }

        public double Length { get { return Math.Sqrt(X * X + Y * Y + Z * Z); } }
        public Vector3 Normalized()
        {
            double l = Length;
            return l < 1e-12 ? new Vector3(0, 0, 0) : new Vector3(X / l, Y / l, Z / l);
        }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Vector3 operator *(Vector3 v, double s) { return new Vector3(v.X * s, v.Y * s, v.Z * s); }
        public static double Dot(Vector3 a, Vector3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }
        public static Vector3 Cross(Vector3 a, Vector3 b)
        {
            return new Vector3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        }
    }
}
