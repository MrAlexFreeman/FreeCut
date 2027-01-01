// FreeCut — быстрая обрезка фото из контекстного меню Проводника.
// Сборка (x64 .NET Framework 4.x, встроен в Windows):
// csc /noconfig /target:winexe /out:FreeCut.exe FreeCut.cs
//   /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll
//   /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll"
//   /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll"
//   /r:System.Xaml.dll
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using System.Windows.Media.Imaging;

static class FreeCut
{
    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        List<string> files = new List<string>();
        foreach (string a in args)
        {
            string f = a.Trim('"');
            if (File.Exists(f)) files.Add(f);
        }
        if (files.Count == 0)
        {
            MessageBox.Show("Перетащите изображение на FreeCut.exe или выберите «Кадрировать» в контекстном меню файла.", "FreeCut",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 1;
        }
        foreach (string f in files)
        {
            CropForm cf;
            try { cf = new CropForm(f); }
            catch { MessageBox.Show("Не удалось открыть «" + Path.GetFileName(f) + "».", "FreeCut"); continue; }
            using (cf) { if (cf.ShowDialog() != DialogResult.OK) return 0; }
        }
        return 0;
    }

    // Загрузка: GDI+; если формат незнаком GDI+ (webp/avif/...), декодируем через WIC в PNG в памяти.
    public static Image LoadImage(string path, out MemoryStream keep)
    {
        keep = null;
        try { return Exif.AutoRotate(Image.FromFile(path)); }
        catch { }
        try
        {
            var dec = BitmapDecoder.Create(new Uri(Path.GetFullPath(path)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            var f = dec.Frames[0];
            var ms = new MemoryStream();
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(f));
            enc.Save(ms);
            ms.Position = 0;
            keep = ms;
            return Exif.AutoRotate(Image.FromStream(ms));
        }
        catch { }
        throw new Exception("unsupported");
    }
}

// Корректировка EXIF-ориентации ДО показа/обрезки, чтобы телефонные фото не сохранялись перевёрнутыми.
static class Exif
{
    public static Image AutoRotate(Image img)
    {
        int id = 0x0112;
        if (Array.IndexOf(img.PropertyIdList, id) < 0) return img;
        PropertyItem pi = img.GetPropertyItem(id);
        int v = BitConverter.ToInt16(pi.Value, 0);
        switch (v)
        {
            case 3: img.RotateFlip(RotateFlipType.Rotate180FlipNone); break;
            case 6: img.RotateFlip(RotateFlipType.Rotate90FlipNone); break;
            case 8: img.RotateFlip(RotateFlipType.Rotate270FlipNone); break;
            case 2: img.RotateFlip(RotateFlipType.RotateNoneFlipX); break;
            case 4: img.RotateFlip(RotateFlipType.Rotate180FlipX); break;
            case 5: img.RotateFlip(RotateFlipType.Rotate90FlipX); break;
            case 7: img.RotateFlip(RotateFlipType.Rotate270FlipX); break;
            default: return img;
        }
        try { img.RemovePropertyItem(id); } catch { }
        return img;
    }
}

class CropForm : Form
{
    PictureBox pb = new PictureBox();
    Button btnOk = new Button();
    Image src;
    MemoryStream keep;
    string path;
    Rectangle sel;
    bool dragging;
    Point down;

    public CropForm(string file)
    {
        path = file;
        Text = "FreeCut - " + Path.GetFileName(file);
        Width = 900; Height = 700; StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        BackColor = Color.FromArgb(32, 32, 32); ForeColor = Color.White;
        Font = new Font("Segoe UI", 9);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        pb.Dock = DockStyle.Fill; pb.SizeMode = PictureBoxSizeMode.Zoom; pb.BackColor = Color.Black; pb.Cursor = Cursors.Cross;
        pb.MouseDown += pb_MouseDown; pb.MouseMove += pb_MouseMove; pb.MouseUp += pb_MouseUp;
        pb.Paint += pb_Paint;
        src = FreeCut.LoadImage(file, out keep);
        pb.Image = src;
        Panel pan = new Panel(); pan.Dock = DockStyle.Bottom; pan.Height = 48;
        pan.BackColor = Color.FromArgb(45, 45, 48);
        btnOk.Text = "Обрезать"; btnOk.Location = new Point(Width - 300, 4); btnOk.Size = new Size(140, 40);
        btnOk.Anchor = AnchorStyles.Right | AnchorStyles.Top; btnOk.Click += btnOk_Click;
        btnOk.FlatStyle = FlatStyle.Flat; btnOk.FlatAppearance.BorderSize = 0;
        btnOk.BackColor = Color.FromArgb(0, 120, 212); btnOk.ForeColor = Color.White;
        btnOk.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 100, 180);
        btnOk.Font = new Font(Font, FontStyle.Bold);
        Button btnCancel = new Button();
        btnCancel.Text = "Отмена"; btnCancel.Location = new Point(Width - 460, 4); btnCancel.Size = new Size(120, 40);
        btnCancel.Anchor = AnchorStyles.Right | AnchorStyles.Top;
        btnCancel.FlatStyle = FlatStyle.Flat; btnCancel.FlatAppearance.BorderSize = 0;
        btnCancel.BackColor = Color.FromArgb(60, 60, 60); btnCancel.ForeColor = Color.White;
        btnCancel.FlatAppearance.MouseOverBackColor = Color.FromArgb(80, 80, 80);
        btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
        pan.Controls.Add(btnOk); pan.Controls.Add(btnCancel);
        Label l = new Label(); l.Location = new Point(8, 14); l.Text = "Выделите область → «Обрезать» — рядом появится «имя (cut)»";
        l.ForeColor = Color.FromArgb(200, 200, 200); l.AutoSize = true;
        pan.Controls.Add(l);
        Controls.Add(pan); Controls.Add(pb);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
        if (e.KeyCode == Keys.Enter) { TrySave(); }
        base.OnKeyDown(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && src != null) src.Dispose();
        if (disposing && keep != null) keep.Dispose();
        base.Dispose(disposing);
    }

    void pb_MouseDown(object s, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { dragging = true; down = e.Location; sel = new Rectangle(e.Location, new Size(0, 0)); pb.Invalidate(); }
    }
    void pb_MouseMove(object s, MouseEventArgs e)
    {
        if (!dragging) return;
        int x = Math.Min(down.X, e.X), y = Math.Min(down.Y, e.Y);
        sel = new Rectangle(x, y, Math.Abs(e.X - down.X), Math.Abs(e.Y - down.Y));
        pb.Invalidate();
    }
    void pb_MouseUp(object s, MouseEventArgs e) { dragging = false; pb.Invalidate(); }

    void pb_Paint(object s, PaintEventArgs e)
    {
        if (sel.Width <= 0 || sel.Height <= 0) return;
        using (Pen pen = new Pen(Color.FromArgb(0, 120, 212), 2)) e.Graphics.DrawRectangle(pen, sel);
        using (Pen pen2 = new Pen(Color.White, 1)) { pen2.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash; e.Graphics.DrawRectangle(pen2, sel); }
    }

    void btnOk_Click(object s, EventArgs ea) { TrySave(); }

    void TrySave()
    {
        if (sel.Width < 4 || sel.Height < 4) { MessageBox.Show("Выделите область побольше.", "FreeCut"); return; }
        Rectangle r = ImageRect(sel);
        if (r.Width < 4 || r.Height < 4) { MessageBox.Show("Выделите область побольше.", "FreeCut"); return; }
        string dest = DestPath(path);
        try
        {
            Bitmap bmp = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp)) g.DrawImage(src, new Rectangle(0, 0, r.Width, r.Height), r, GraphicsUnit.Pixel);
            SaveImage(bmp, dest, Path.GetExtension(path).ToLowerInvariant());
            bmp.Dispose();
        }
        catch (Exception ex) { MessageBox.Show("Ошибка сохранения: " + ex.Message, "FreeCut"); return; }
        DialogResult = DialogResult.OK; Close();
    }

    Rectangle ImageRect(Rectangle c)
    {
        int iw = src.Width, ih = src.Height;
        float scale = Math.Min((float)pb.Width / iw, (float)pb.Height / ih);
        float dw = iw * scale, dh = ih * scale;
        float dx = (pb.Width - dw) / 2f, dy = (pb.Height - dh) / 2f;
        int x = (int)((c.X - dx) / scale), y = (int)((c.Y - dy) / scale);
        int w = (int)(c.Width / scale), h = (int)(c.Height / scale);
        x = Math.Max(0, x); y = Math.Max(0, y);
        w = Math.Min(w, iw - x); h = Math.Min(h, ih - y);
        return new Rectangle(x, y, Math.Max(1, w), Math.Max(1, h));
    }

    static string DestPath(string srcPath)
    {
        string dir = Path.GetDirectoryName(srcPath);
        string name = Path.GetFileNameWithoutExtension(srcPath);
        string ext = Path.GetExtension(srcPath);
        string cand = Path.Combine(dir, name + " (cut)" + ext);
        int n = 2;
        while (File.Exists(cand)) { cand = Path.Combine(dir, name + " (cut) " + n++ + ext); }
        return cand;
    }

    // shortcut: webp/avif/heic сохраняются как PNG рядом (GDI+ их не кодирует); апгрейд — энкодер через WIC
    static void SaveImage(Bitmap bmp, string dest, string ext)
    {
        if (ext != ".jpg" && ext != ".jpeg" && ext != ".jpe" && ext != ".jfif" && ext != ".png" &&
            ext != ".bmp" && ext != ".dib" && ext != ".rle" && ext != ".gif" && ext != ".tif" && ext != ".tiff")
            dest = Path.ChangeExtension(dest, ".png");
        try
        {
            if (ext == ".jpg" || ext == ".jpeg" || ext == ".jpe" || ext == ".jfif")
            {
                EncoderParameters eps = new EncoderParameters(1);
                eps.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 92L);
                bmp.Save(dest, GetCodec("image/jpeg"), eps);
            }
            else if (ext == ".bmp" || ext == ".dib" || ext == ".rle") bmp.Save(dest, ImageFormat.Bmp);
            else if (ext == ".gif") bmp.Save(dest, ImageFormat.Gif);
            else if (ext == ".tif" || ext == ".tiff") bmp.Save(dest, ImageFormat.Tiff);
            else bmp.Save(dest, ImageFormat.Png);
        }
        catch
        {
            bmp.Save(Path.ChangeExtension(dest, ".png"), ImageFormat.Png);
        }
    }

    static ImageCodecInfo GetCodec(string mime)
    {
        foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == mime) return c;
        return null;
    }
}
