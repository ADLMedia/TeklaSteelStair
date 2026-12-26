using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace StairCore.Models
{
    /// <summary>Hesaptan gelen uyarilarin Ingilizce karsiliklari; Turkce metin aynen kullanilir.</summary>
    public static class NoticeText
    {
        private static readonly string[] Map =
        {
            "^(\\d+) korkuluk dikmesinin arkasında bağlanacak parça bulunamadı.*", "$1 railing post(s) have nothing behind them to connect to; connect their feet by hand.",
            "^Basamağa dikilen parmaklıkta.*", "With balusters on the steps the posts also stand on the steps; side mounting was not used.",
            "^Döner basamaklı düz sac limonda.*", "On plate stringers with winders the railing cannot stand on the plate; posts are side-mounted.",
            "^Kova boşluğu iki korkuluk için dar.*", "The well is too narrow for two railings; the inner posts were moved onto the treads.",
            "^Sahanlık dikme bağlantısı kol.*", "The landing post mount cannot stay in line with the flight; the flight mount was used.",
            "^Dönüşlü tiplerde G.*\\(([\\d.,]+) mm\\).*", "Going cannot be taken from the picked points on turning stairs; the entered going ($1 mm) was used.",
            "^Seçilen iki nokta arası.*\\(([\\d.,]+) mm\\).*", "The picked points are too close for this stair; the entered going ($1 mm) was used.",
            "^Mesafeden hesaplanan G = ([\\d.,]+) mm.*", "Going from distance is $1 mm, outside the usual 200-400 mm.",
            "^Bu merdiven tipi için en az (\\d+) rıht gerekir \\(şu an (\\d+)\\).*", "This stair type needs at least $1 risers (now $2). Increase the risers or choose a straight stair.",
            "^İlk koldaki rıht adedi (\\d+) olamadı, (\\d+) kullanıldı.*", "The first flight cannot have $1 risers; $2 were used.",
            "^(\\d+) parça oluşturulamadı; [^:]*: (.*)", "$1 parts could not be created; check the profile/material catalog: $2",
            "^(\\d+) uç kesimi uygulanamadı.*", "$1 end cuts could not be applied; check the length and end angle of those parts in the model.",
            "^(\\d+) cıvata/delik grubu.*", "$1 bolt/hole groups could not be created; check the bolt catalog.",
            "^İstenen cıvata standardı katalogda yok; [^:]*: (.*)", "The requested bolt standard is not in the catalog; used instead: $1",
            "^(\\d+) kaynak oluşturulamadı.*", "$1 welds could not be created; check the assemblies in the model.",
            "^Korkuluk için birbirinden.*", "Pick at least two different points for the railing.",
            "^Kapalı hat için en az üç.*", "A closed line needs at least three points; the railing was left open.",
            "^Seçilen noktalardan ikisi.*", "Two of the picked points are closer than 200 mm; the railing cannot be made.",
            "^Seçilen hat 50 dereceden dik.*", "The picked line is steeper than 50 degrees; this railing is for level or sloped edges.",
            "^Hat bir köşede 40 dereceden.*", "The line turns by less than 40 degrees at a corner; make that corner with two railings.",
            "^Kenarlardan biri bu bağlantı.*", "One of the edges is too short for this mount; change the points or the edge distance.",
            "^Rıht adedi en az 2.*", "At least 2 risers are needed.",
            "^Merdiven genişliği.*", "Stair width must be greater than 0.",
            "^Basamak genişliği \\(G\\).*", "Going must be greater than 0.",
            "^Ara kayıt adedi.*", "The number of stiffeners cannot be negative.",
            "^Düz yan limon sacı.*", "Stringer plate thickness and width must be greater than 0.",
            "^Testere dişli limon.*", "Sawtooth plate thickness and waist must be greater than 0.",
            "^Taban plakası kalınlığı.*", "Base plate thickness, width and length must be greater than 0.",
            "^U bükümlü sac.*", "Bent plate thickness and lips must be greater than 0.",
            "^Basamak kaplama sac.*", "Tread cover plate thickness must be greater than 0.",
            "^Üst sahanlık boyu.*", "Top landing length must be greater than 0.",
            "^Toplam yükseklik farkı.*", "The upper elevation must be above the lower one.",
            "^İlk rıhta eklenen yükseklik.*", "The height added to the first riser is too large for this rise.",
            "^İlk rıht en az 20 mm.*", "The first riser must be at least 20 mm; use a smaller negative value.",
            "^Başlangıç ve bitiş arasında kot farkı yok; yükseklik (\\d+) mm.*", "The picked points are at the same level; a rise of $1 mm was used.",
            "^İki nokta arası yatay mesafe yok.*", "No horizontal distance between the points; the entered going was used."
        };

        public static string Localize(string text, bool turkish)
        {
            if (turkish || string.IsNullOrEmpty(text)) return text;
            for (int i = 0; i < Map.Length; i += 2)
                if (Regex.IsMatch(text, Map[i])) return Regex.Replace(text, Map[i], Map[i + 1]);
            return text;
        }
    }
}
