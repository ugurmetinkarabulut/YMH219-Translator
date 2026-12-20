using System.Text;
using Translator.Core;

namespace Translator.App;

public sealed class CeviriFormu : Form
{
    private readonly CeviriServisi servis;
    private readonly ComboBox kaynak = DilSecici("Kaynak dil");
    private readonly ComboBox hedef = DilSecici("Hedef dil");
    private readonly TextBox girdi = MetinKutusu("Çevrilecek metin");
    private readonly TextBox cikti = MetinKutusu("Çeviri sonucu");
    private readonly Button cevir = new() { Text = "Çevir", AutoSize = true };
    private readonly Label durum = Etiket("Çevirmek için dil seçip metin yazın.");
    private readonly Label sayac = Etiket("0 / 500 bayt");

    public CeviriFormu(CeviriServisi servis)
    {
        this.servis = servis;
        Text = "YMH219 | Çok Dilli Çeviri";
        ClientSize = new Size(720, 590);
        MinimumSize = new Size(535, 520);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Font;
        Font = new Font("Segoe UI", 11);
        BackColor = Color.FromArgb(241, 245, 250);

        var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 10, Padding = new Padding(22) };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < duzen.RowCount; i++)
            duzen.RowStyles.Add(i is 4 or 7 ? new RowStyle(SizeType.Percent, 50) : new RowStyle(SizeType.AutoSize));

        var baslik = Etiket("Çok Dilli Çeviri");
        baslik.Font = new Font(Font.FontFamily, 18, FontStyle.Bold);
        duzen.Controls.Add(baslik, 0, 0);
        duzen.Controls.Add(Etiket("MyMemory • Metin çevrimiçi servise gönderilir. Özel bilgi girmeyin."), 0, 1);

        var dilSatiri = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
        dilSatiri.Controls.AddRange([Etiket("Kaynak"), kaynak, Etiket("Hedef"), hedef, cevir]);
        duzen.Controls.Add(dilSatiri, 0, 2);
        duzen.Controls.Add(Etiket("Çevrilecek metin"), 0, 3);
        duzen.Controls.Add(girdi, 0, 4);
        duzen.Controls.Add(sayac, 0, 5);
        duzen.Controls.Add(Etiket("Çeviri sonucu"), 0, 6);
        duzen.Controls.Add(cikti, 0, 7);
        duzen.Controls.Add(durum, 0, 8);
        Controls.Add(duzen);

        foreach (Dil dil in CeviriServisi.Diller)
        {
            kaynak.Items.Add(dil);
            hedef.Items.Add(dil);
        }
        kaynak.SelectedIndex = 0;
        hedef.SelectedIndex = 1;
        cikti.ReadOnly = true;
        girdi.TextChanged += (_, _) => sayac.Text = $"{Encoding.UTF8.GetByteCount(girdi.Text.Trim())} / {CeviriServisi.EnCokBayt} bayt";
        cevir.Click += CevirTiklandi;
        Shown += (_, _) => girdi.Focus();
    }

    private async void CevirTiklandi(object? sender, EventArgs e)
    {
        Dil? ilk = kaynak.SelectedItem as Dil;
        Dil? ikinci = hedef.SelectedItem as Dil;
        if (ilk == null || ikinci == null) return;

        // Düğme geçici kilitlenir; await sırasında mesaj döngüsü çalışmaya devam eder.
        cevir.Enabled = false;
        cikti.Clear();
        durum.ForeColor = Color.FromArgb(31, 52, 76);
        durum.Text = "Çevriliyor…";
        try
        {
            string sonuc = await servis.CevirAsync(girdi.Text, ilk.Kod, ikinci.Kod);
            if (IsDisposed) return;
            cikti.Text = sonuc;
            durum.Text = "Çeviri tamamlandı.";
        }
        catch (CeviriHatasi hata)
        {
            if (IsDisposed) return;
            durum.ForeColor = Color.DarkRed;
            durum.Text = hata.Message;
        }
        finally
        {
            if (!IsDisposed) cevir.Enabled = true;
        }
    }

    private static ComboBox DilSecici(string ad) =>
        new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 122, AccessibleName = ad };

    private static TextBox MetinKutusu(string ad) =>
        new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, AccessibleName = ad };

    private static Label Etiket(string metin) =>
        new() { Text = metin, AutoSize = true, Margin = new Padding(3, 6, 3, 6) };
}
