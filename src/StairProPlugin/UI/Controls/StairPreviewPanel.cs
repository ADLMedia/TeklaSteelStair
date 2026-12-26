using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using StairCore.Preview;

namespace StairProPlugin.UI.Controls
{
    /// <summary>
    /// Girilen degerlerle merdivenin canli goruntusu ve uyarilari. Tekla verisine dokunmaz, yalnizca gosterir.
    /// Fare: surukle = dondur, sag tusla surukle = kaydir, tekerlek = buyut, cift tik = sigdir.
    /// </summary>
    public class StairPreviewPanel : UserControl
    {
        private readonly PictureBox _pic = new PictureBox();
        private readonly Button[] _views = new Button[3];
        private readonly Label _info = new Label();
        private readonly Panel _noticeBox = new Panel();
        private readonly Label _notices = new Label();
        private readonly Timer _settle = new Timer();
        private PreviewScene _scene;
        private PreviewCamera _cam = PreviewCamera.Iso();
        private Point _last;
        private int _view;

        public StairPreviewPanel()
        {
            Font = new Font("Segoe UI", 9f);
            for (int i = 0; i < 3; i++)
            {
                int view = i;
                _views[i] = new Button { Location = new Point(i * 84, 0), Size = new Size(80, 25), FlatStyle = FlatStyle.Flat };
                _views[i].FlatAppearance.BorderColor = Color.FromArgb(180, 190, 200);
                _views[i].Click += delegate { SetView(view); };
                Controls.Add(_views[i]);
            }
            _pic.BorderStyle = BorderStyle.FixedSingle;
            _pic.Cursor = Cursors.SizeAll;
            _pic.MouseDown += delegate(object s, MouseEventArgs e) { _last = e.Location; _pic.Focus(); };
            _pic.MouseMove += OnDrag;
            _pic.MouseUp += delegate { Draw(true); };
            _pic.MouseEnter += delegate { if (Form.ActiveForm == FindForm()) _pic.Focus(); };
            _pic.MouseWheel += OnWheel;
            _pic.DoubleClick += delegate { SetView(_view); };
            Controls.Add(_pic);
            _info.ForeColor = Color.FromArgb(16, 42, 67);
            Controls.Add(_info);
            _noticeBox.AutoScroll = true;
            _noticeBox.Controls.Add(_notices);
            _notices.AutoSize = true;
            Controls.Add(_noticeBox);
            _settle.Interval = 200;
            _settle.Tick += delegate { _settle.Stop(); Draw(true); };
        }

        public void SetTexts(string iso, string side, string plan)
        {
            _views[0].Text = iso; _views[1].Text = side; _views[2].Text = plan;
            Highlight();
        }

        public void ShowScene(PreviewScene scene, string info, string notices, Color noticeColor)
        {
            _scene = scene;
            _info.Text = info;
            _notices.ForeColor = noticeColor;
            _notices.Text = notices;
            Draw(true);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_pic == null || Width < 60 || Height < 200) return;
            int h = Height - 25 - 6 - 26 - 104;
            _pic.SetBounds(0, 31, Width, h);
            _info.SetBounds(0, 31 + h + 6, Width, 20);
            _noticeBox.SetBounds(0, Height - 100, Width, 100);
            _notices.MaximumSize = new Size(Width - 22, 0);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _settle.Dispose();
                if (_pic.Image != null) { Image old = _pic.Image; _pic.Image = null; old.Dispose(); }
            }
            base.Dispose(disposing);
        }

        private void SetView(int v)
        {
            _view = v;
            _cam = v == 1 ? PreviewCamera.Side() : (v == 2 ? PreviewCamera.Plan() : PreviewCamera.Iso());
            Highlight();
            Draw(true);
        }

        private void Highlight()
        {
            for (int i = 0; i < 3; i++) _views[i].BackColor = i == _view ? Color.FromArgb(205, 225, 245) : Color.White;
        }

        private void OnDrag(object sender, MouseEventArgs e)
        {
            int dx = e.X - _last.X, dy = e.Y - _last.Y;
            if (e.Button == MouseButtons.None || (dx == 0 && dy == 0)) return;
            _last = e.Location;
            if (e.Button == MouseButtons.Left)
            {
                _cam.Yaw -= dx * 0.5;
                _cam.Pitch = Math.Max(-89.0, Math.Min(90.0, _cam.Pitch + dy * 0.5));
            }
            else { _cam.PanX += dx; _cam.PanY += dy; }
            Draw(false);
        }

        private void OnWheel(object sender, MouseEventArgs e)
        {
            double k = e.Delta > 0 ? 1.2 : 1.0 / 1.2, z = Math.Max(0.5, Math.Min(20.0, _cam.Zoom * k));
            k = z / _cam.Zoom;
            // Imlecin altindaki nokta yerinde kalir
            double mx = e.X - _pic.ClientSize.Width / 2.0, my = e.Y - _pic.ClientSize.Height / 2.0;
            _cam.PanX = mx - (mx - _cam.PanX) * k;
            _cam.PanY = my - (my - _cam.PanY) * k;
            _cam.Zoom = z;
            Draw(false);
            _settle.Stop();
            _settle.Start();
        }

        private void Draw(bool smooth)
        {
            int w = _pic.ClientSize.Width, h = _pic.ClientSize.Height;
            if (_scene == null || w < 20 || h < 20) return;
            int[] px = PreviewRenderer.Render(_scene, _cam, w, h, smooth);
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            BitmapData d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, bmp.PixelFormat);
            try { Marshal.Copy(px, 0, d.Scan0, px.Length); } finally { bmp.UnlockBits(d); }
            Image old = _pic.Image;
            _pic.Image = bmp;
            if (old != null) old.Dispose();
        }
    }
}
