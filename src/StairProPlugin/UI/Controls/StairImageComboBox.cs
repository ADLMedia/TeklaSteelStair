using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace StairProPlugin.UI.Controls
{
    /// <summary>
    /// v19-2026 uyumlu OwnerDraw resimli ComboBox. Tekla degeri secili indeks olarak okur (Integer).
    /// </summary>
    public class StairImageComboBox : ComboBox
    {
        private readonly List<Image> _icons = new List<Image>();

        public StairImageComboBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            DropDownStyle = ComboBoxStyle.DropDownList;
            ItemHeight = 44;
            Font = new Font("Segoe UI", 9f);
        }

        public void AddItem(string text, string iconName)
        {
            Items.Add(text);
            _icons.Add(LoadIcon(iconName));
        }

        public void SetItemTexts(string[] texts)
        {
            int idx = SelectedIndex;
            BeginUpdate();
            try
            {
                for (int i = 0; i < texts.Length && i < Items.Count; i++)
                    Items[i] = texts[i];
                if (idx >= 0 && idx < Items.Count) SelectedIndex = idx;
            }
            finally { EndUpdate(); }
            Invalidate();
        }

        public static Image LoadIcon(string name)
        {
            return LoadResource("StairProPlugin.UI.Resources.Icons." + name + ".png");
        }

        public static Image LoadSchematic(string name)
        {
            return LoadResource("StairProPlugin.UI.Resources.Schematics." + name + ".png");
        }

        private static Image LoadResource(string res)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(res))
            {
                if (s == null) return null;
                using (var tmp = new Bitmap(s)) return new Bitmap(tmp);   // akisi serbest birak
            }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0 || e.Index >= Items.Count) return;
            Rectangle b = e.Bounds;
            if (e.Index < _icons.Count && _icons[e.Index] != null)
                e.Graphics.DrawImage(_icons[e.Index], b.X + 3, b.Y + 2, 80, 40);   // sabit 80x40, olceklenmez
            Color fore = (e.State & DrawItemState.Selected) != 0 ? SystemColors.HighlightText : e.ForeColor;
            using (var br = new SolidBrush(fore))
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                e.Graphics.DrawString(Convert.ToString(Items[e.Index]), Font, br,
                    new RectangleF(b.X + 90, b.Y, b.Width - 92, b.Height), sf);
            e.DrawFocusRectangle();
        }
    }
}

