using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace StairCore.Engines
{
    /// <summary>
    /// Tekla civata/delik aralik sozdizimini ("140", "2*70", "60 100 60") ve
    /// 1-tabanli delik iptal listesini ("2 4", "1,3") cozumler.
    /// </summary>
    public static class BoltGridHelper
    {
        /// <summary>
        /// Virgul hem ayirici ("60,100") hem ondalik ("62,5") yazilabiliyor: virgulden sonra tek rakam varsa ondaliktir.
        /// </summary>
        internal static string NormalizeDecimalComma(string spec)
        {
            return string.IsNullOrEmpty(spec) ? spec : Regex.Replace(spec, @"(?<=\d),(?=\d(?!\d))", ".");
        }

        public static List<double> ParseSpacings(string spec)
        {
            spec = NormalizeDecimalComma(spec);
            var gaps = new List<double>();
            if (!string.IsNullOrEmpty(spec))
            {
                string[] tokens = spec.Trim().Split(new[] { ' ', ';', ',' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string rawTok in tokens)
                {
                    string tok = rawTok.Trim().Replace(',', '.');
                    int star = tok.IndexOf('*');
                    if (star > 0 && star < tok.Length - 1)
                    {
                        int count;
                        double dist;
                        if (int.TryParse(tok.Substring(0, star), NumberStyles.Integer, CultureInfo.InvariantCulture, out count) &&
                            double.TryParse(tok.Substring(star + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out dist) &&
                            count > 0 && dist > 0.0)
                        {
                            for (int k = 0; k < count; k++) gaps.Add(dist);
                        }
                    }
                    else
                    {
                        double dist;
                        if (double.TryParse(tok, NumberStyles.Float, CultureInfo.InvariantCulture, out dist) && dist > 0.0)
                            gaps.Add(dist);
                    }
                }
            }

            if (gaps.Count == 0)
                return new List<double> { 0.0 };

            double total = 0.0;
            for (int i = 0; i < gaps.Count; i++) total += gaps[i];

            var coords = new List<double>(gaps.Count + 1);
            double cur = -total / 2.0;
            coords.Add(cur);
            for (int i = 0; i < gaps.Count; i++)
            {
                cur += gaps[i];
                coords.Add(cur);
            }
            return coords;
        }

        public static HashSet<int> ParseDeletedIndices(string deleteSpec)
        {
            var set = new HashSet<int>();
            if (string.IsNullOrEmpty(deleteSpec)) return set;
            string[] tokens = deleteSpec.Trim().Split(new[] { ' ', ',', ';', '-', '|' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string tok in tokens)
            {
                int idx;
                if (int.TryParse(tok.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out idx) && idx >= 1)
                    set.Add(idx);
            }
            return set;
        }

        /// <summary>
        /// Merkezlenmis 2B civata/delik gridi olusturur ve deleteSpec icindeki 1-tabanli delikleri cikarir.
        /// Numaralandirma: Y dis dongu (alt -> ust), X ic dongu (sol -> sag): 1, 2, ..., N.
        /// </summary>
        public static void BuildXY(
            string distXSpec, string distYSpec, string deleteSpec,
            out List<double> xs, out List<double> ys)
        {
            List<double> gx = ParseSpacings(distXSpec);
            List<double> gy = ParseSpacings(distYSpec);
            HashSet<int> deleted = ParseDeletedIndices(deleteSpec);

            xs = new List<double>();
            ys = new List<double>();
            int idx = 0;
            for (int j = 0; j < gy.Count; j++)
            {
                for (int i = 0; i < gx.Count; i++)
                {
                    idx++;
                    if (deleted.Contains(idx)) continue;
                    xs.Add(gx[i]);
                    ys.Add(gy[j]);
                }
            }
        }
    }
}
