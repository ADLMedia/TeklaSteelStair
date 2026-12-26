using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace StairCore.Models
{
    /// <summary>
    /// Diyalogdan bos veya gecersiz gelen alanlari kullanilabilir degerlerle doldurur; boylece yeni kurulumda ya da
    /// alan silindiginde merdiven yine olusur ve kullanici oradan ayarlayabilir.
    /// Once son kullanilan deger, o da gecersizse yerlesik varsayilan alinir.
    /// </summary>
    public static class BlankInputFiller
    {
        /// <summary>Bos birakilmasi anlamli olan alanlar: bos = "yok" (delik iptali, elle verilen aralik/kot listesi).</summary>
        public static readonly string[] OptionalLists = { "BoltDel", "ColBoltDel", "RlBoltDel", "RlSpcList", "RlMidHList" };

        // Sifir veya negatif girilirse parca olusamayan olculer
        private static readonly HashSet<string> MustBePositive = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "StairWidth", "Going", "LandingLength", "TopLandLen",
            "PlateThickness", "PlateWidth", "PlateWaist", "SeatPlateThk",
            "BasePltThk", "BasePltW", "BasePltL", "ColBpThk", "ColBpW", "ColBpL", "AngLen", "BoltDia",
            "UBentThick", "UBentFront", "UBentBack", "TreadCoverThk", "LandPlateThk", "TLPltThk",
            "RailFlightH", "RailLandH", "RailPostSpc", "RailBalGap",
            "RsEdgeDepth", "RlPltThk", "RlPltW", "RlPltL", "RlBoltDia", "RlPanThk"
        };

        public static bool IsOptionalList(string field)
        {
            return Array.Exists(OptionalLists, f => string.Equals(f, field, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Doldurulmus bir kopya dondurur; gelen nesne degismez. <paramref name="isUnset"/> Tekla'nin "deger yok" isaretini tanir.
        /// </summary>
        public static T Fill<T>(
            T data, IDictionary<string, string> lastUsed, IDictionary<string, string> builtIn,
            Func<object, bool> isUnset, out int replaced) where T : class, new()
        {
            replaced = 0;
            var copy = new T();
            foreach (FieldInfo f in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object v = f.GetValue(data);
                object good = v;
                if (f.FieldType == typeof(string))
                {
                    var s = v as string;
                    if (string.IsNullOrEmpty(s) || s.Trim().Length == 0 || isUnset(v))
                        good = IsOptionalList(f.Name) ? "" : (Text(lastUsed, f.Name) ?? Text(builtIn, f.Name) ?? "");
                }
                else if (f.FieldType == typeof(int))
                {
                    // Secim kutulari ve adetler negatif olamaz (-1 = hicbir sey secilmemis)
                    if (isUnset(v) || (int)v < 0)
                        good = (int)(Number(lastUsed, f.Name, 0.0) ?? Number(builtIn, f.Name, 0.0) ?? 0.0);
                }
                else if (f.FieldType == typeof(double))
                {
                    double d = (double)v;
                    double min = MustBePositive.Contains(f.Name) ? 1e-6 : double.MinValue;
                    if (isUnset(v) || double.IsNaN(d) || double.IsInfinity(d) || d < min)
                        good = Number(lastUsed, f.Name, min) ?? Number(builtIn, f.Name, min) ?? 0.0;
                }
                if (!Equals(good, v) && !(string.IsNullOrEmpty(good as string) && f.FieldType == typeof(string))) replaced++;
                f.SetValue(copy, good);
            }
            return copy;
        }

        private static string Text(IDictionary<string, string> map, string key)
        {
            string s;
            return map.TryGetValue(key, out s) && !string.IsNullOrEmpty(s) && s.Trim().Length > 0 ? s : null;
        }

        private static double? Number(IDictionary<string, string> map, string key, double min)
        {
            string s = Text(map, key);
            double v;
            if (s == null || !double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) || v < min) return null;
            return v;
        }
    }
}
