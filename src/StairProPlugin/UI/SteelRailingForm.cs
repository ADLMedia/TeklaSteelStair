using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using StairCore.Engines;
using StairCore.Models;
using StairCore.Output;
using StairCore.Preview;
using StairProPlugin.Localization;
using StairProPlugin.Plugin;

namespace StairProPlugin.UI
{
    /// <summary>
    /// Merdivensiz korkuluk penceresi: Pro penceresinin uc korkuluk sekmesi + kenar ayarlari.
    /// Kendi alanlari private kalabilir (kendi sinifinda taranir); devralinanlar taban sinifta protected olmalidir.
    /// </summary>
    public class SteelRailingForm : StairProPluginForm
    {
        private ComboBox _cmbRsFloorSide, _cmbRsType, _cmbRsClosed;
        private TextBox _txtRsEdgeDepth, _txtRsFloorFin;
        private CheckBox _chkRsFloorSide, _chkRsType, _chkRsClosed, _chkRsEdgeDepth, _chkRsFloorFin;

        // Merdivene ait olanlar; SteelRailingData'da da yoktur
        private static readonly string[] StairOnly = { "RlLeftMode", "RlRightMode", "RailAsmMode", "RailLandBack", "RailTopSides", "RlLandMount", "RlEveryNTrd", "RlBalPerStp" };

        public SteelRailingForm()
        {
            Name = "SteelRailingForm";
            _loading = true;
            KeepOnly(new[] { _tabRailing, _tabRailPosts, _tabRailInfill }, StairOnly);
            _loading = false;

            Control line = _cmbRlPreset.Parent, geo = _txtRailLandH.Parent;
            AddInlineCombo(_tabRailing, line, ref _cmbRsFloorSide, ref _chkRsFloorSide, "RsFloorSide", "RsFloorSide", 12, 54, 92, 168, new[] { T("RsSide0"), T("RsSide1") }, 0);
            AddInlineCombo(_tabRailing, line, ref _cmbRsType, ref _chkRsType, "RsType", "RsType", 310, 54, 50, 210, new[] { T("RsType0"), T("RsType1") }, 0);
            AddInlineCombo(_tabRailing, line, ref _cmbRsClosed, ref _chkRsClosed, "RsClosed", "RsClosed", 610, 54, 190, 80, new[] { T("No"), T("Yes") }, 0);
            AddInlineText(_tabRailing, geo, ref _txtRsEdgeDepth, ref _chkRsEdgeDepth, "RsEdgeDepth", "RsEdgeDepth", "Distance", 12, 118, 134, 62, "200");
            AddInlineText(_tabRailing, geo, ref _txtRsFloorFin, ref _chkRsFloorFin, "RsFloorFin", "RsFloorFin", "Distance", 236, 118, 134, 62, "0");
            foreach (ComboBox cb in new[] { _cmbRsFloorSide, _cmbRsType, _cmbRsClosed })
            {
                WatchForPreview(cb);
                cb.SelectedIndexChanged += delegate { UpdateFieldStates(); UpdateSchematics(); };
            }
            WatchForPreview(_txtRsEdgeDepth);
            WatchForPreview(_txtRsFloorFin);
            _cmbRlMountType.SelectedIndex = 2;
            _cmbRailTopEnd.SelectedIndex = 0;
            _txtRlBoltY.Text = "120";
            ApplyLanguage();
            UpdateFieldStates();
        }

        protected override string StoreFile { get { return UserDefaultsStore.RailingFile; } }

        protected override bool NothingLoadedYet() { return IsBlank(_txtRlTopProf) && IsBlank(_txtRlPostProf); }

        /// <summary>Merdiven sozcugu gecen metinlerin bu pencereye ozel karsiligi "Rs:" onekiyle durur.</summary>
        protected override string T(string key) { return UiStrings.T(_lang, "Rs:" + key, key); }

        protected override void ApplyLanguage()
        {
            base.ApplyLanguage();
            if (_txtRsFloorFin == null) return; // taban kurucusundan cagrildi
            _loading = true;
            try
            {
                UpdateComboItems(_cmbRsFloorSide, new[] { T("RsSide0"), T("RsSide1") });
                UpdateComboItems(_cmbRsType, new[] { T("RsType0"), T("RsType1") });
                UpdateComboItems(_cmbRsClosed, new[] { T("No"), T("Yes") });
            }
            finally { _loading = false; }
            UpdateSchematics();
        }

        protected override void UpdateFieldStates()
        {
            if (_txtRsFloorFin == null || _loading) return;
            _loading = true;
            try
            {
                SetRailingSides(_cmbRsType.SelectedIndex == 1 ? 2 : 1, 0);
                // Merdivene ozel secimler (sablondan gelebilir) burada karsiligina cevrilir
                if (_cmbRlSpcMode.SelectedIndex == 2) _cmbRlSpcMode.SelectedIndex = 0;
                if (_cmbRlMountType.SelectedIndex == 0) _cmbRlMountType.SelectedIndex = 2;
                if (_cmbRlMountType.SelectedIndex == 5) _cmbRlMountType.SelectedIndex = 7;
            }
            finally { _loading = false; }
            base.UpdateFieldStates();

            bool full = _cmbRsType.SelectedIndex != 1, closed = _cmbRsClosed.SelectedIndex == 1;
            int mount = _cmbRlMountType.SelectedIndex;
            SetEnabled("RsEdgeDepth", full && mount > 2);
            foreach (string a in new[] { "RailStartEnd", "RailTopEnd", "RailEndExt", "RlEndCaps", "RlStartOff", "RlEndOff" }) if (closed) SetEnabled(a, false);
        }

        protected override StairGeometryResult Calculate(List<string> lines, out Func<StairGeometryResult, PreviewScene> scene)
        {
            RailingRunInput input;
            StairParameters p = RailingMapper.Map(ReadControls<SteelRailingData>(), IsUnsetValue, out input);
            if (!RailingMapper.TryLoadLine(input.Points)) RailingMapper.SampleLine(input);
            scene = delegate(StairGeometryResult r) { return PreviewScene.BuildRailing(r, input); };
            return StandaloneRailing.Build(p, input);
        }

        protected override string InfoLine(StairGeometryResult r)
        {
            int posts = 0;
            foreach (BeamSpec b in r.Beams) if (b.Role == BeamRole.RailingPost) posts++;
            return string.Format(CultureInfo.InvariantCulture, T("RsInfoFmt"), r.TotalRun, posts, r.Beams.Count + r.Plates.Count + r.PolyBeams.Count);
        }

        protected override void UpdateSchematics()
        {
            base.UpdateSchematics();
            if (_txtRsFloorFin == null) return;
            Image old = _picRailing.Image;
            _picRailing.Image = DrawPicking(_picRailing.Width, _picRailing.Height, _cmbRsFloorSide.SelectedIndex == 1);
            if (old != null) old.Dispose();
        }

        /// <summary>Noktalar hangi sirayla secilir, doseme hangi yanda kalir: planda gosterim.</summary>
        private Image DrawPicking(int w, int h, bool right)
        {
            var bmp = new Bitmap(Math.Max(50, w), Math.Max(50, h));
            using (Graphics g = Graphics.FromImage(bmp))
            using (var navy = new Pen(Color.FromArgb(27, 58, 107), 3f))
            using (var arrow = new Pen(Color.FromArgb(200, 40, 40), 2f))
            using (var floor = new HatchBrush(HatchStyle.BackwardDiagonal, Color.FromArgb(120, 150, 190), Color.FromArgb(232, 240, 250)))
            using (var ink = new SolidBrush(Color.FromArgb(40, 50, 70)))
            using (var f = new Font("Segoe UI", 9f, FontStyle.Bold))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; // saydam zeminde ClearType harfleri kalinlasir
                // Ekranda y asagidir: 1-2 soldan saga giderken sol taraf yukaridadir
                var a = new PointF(70, right ? 30 : 140); var b = new PointF(330, right ? 30 : 140); var c = new PointF(330, right ? 140 : 30);
                g.FillPolygon(floor, new[] { a, b, c, new PointF(70, c.Y) });
                g.DrawLines(navy, new[] { a, b, c });
                arrow.CustomEndCap = new AdjustableArrowCap(5, 6);
                float oy = right ? -16 : 16;
                g.DrawLine(arrow, a.X + 30, a.Y + oy, b.X - 60, b.Y + oy);
                g.DrawLine(arrow, b.X + 16, b.Y + (c.Y - b.Y) * 0.2f, c.X + 16, c.Y - (c.Y - b.Y) * 0.2f);
                int n = 1;
                foreach (PointF q in new[] { a, b, c })
                {
                    g.FillEllipse(Brushes.White, q.X - 11, q.Y - 11, 22, 22);
                    g.DrawEllipse(navy, q.X - 11, q.Y - 11, 22, 22);
                    g.DrawString((n++).ToString(CultureInfo.InvariantCulture), f, ink, q.X - 5, q.Y - 8);
                }
                using (var mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    SizeF s = g.MeasureString(T("RsPicFloor"), f);
                    var box = new RectangleF(200 - s.Width / 2 - 6, 85 - s.Height / 2 - 3, s.Width + 12, s.Height + 6);
                    g.FillRectangle(Brushes.White, box);
                    g.DrawString(T("RsPicFloor"), f, ink, box, mid);
                }
                g.DrawString(T("RsPicHint"), Font, ink, new RectangleF(10, 178, bmp.Width - 20, bmp.Height - 180));
            }
            return bmp;
        }
    }
}
