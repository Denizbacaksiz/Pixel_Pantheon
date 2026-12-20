using UnityEngine;

public enum KartTuru
{
    AnaBina,
    Bina,
    Asker,
    Buff
}

public enum KartOzellikTuru
{
    Otomatik,
    ZeusHeykeli,
    BulutKulesi,
    AegisSunagi,
    IlahiGazap,
    FirtinaRuzgari
}

[CreateAssetMenu(fileName = "YeniKart", menuName = "Oyun/Oyun Karti Verisi")]
public class OyunKartVerisi : ScriptableObject
{
    [Header("Kimlik ve Tür")]
    public string kartID;
    public string kartAdi;
    public KartTuru kartTuru;
    public KartOzellikTuru ozellikTuru = KartOzellikTuru.Otomatik;

    [Header("Görseller")]
    public Sprite kartUIResmi;
    public Sprite[] seviyeGorselleri;

    [Header("Asker Savaş Tipi (Sadece Tür = Asker ise)")]
    public bool menzilliMi = false;
    public float saldiriMenzili = 0.65f;
    public Sprite ozelMermiSprite;
    public Color mermiRengi = new Color(1f, 0.9f, 0.3f, 1f);

    [Header("Bina / Asker Statları (Seviye 1)")]
    public float temelHasar = 10f;
    public float temelSaldiriHizi = 1.0f;
    public int temelFirlatilabilirVeyaBirimSayisi = 1;

    [Header("Seviye Başına Artış")]
    public float seviyeBasiHasarArtisi = 6f;
    public float seviyeBasiHizArtisi = 0.25f;
    public int kacSeviyedeBirEkstraMermi = 2;

    [Header("Buff Kartı Ayarları (Sadece Tür = Buff ise)")]
    public float ekstraHasarBonusu = 5f;
    public float ekstraHizBonusu = 0.3f;
    public float ekstraCanBonusu = 15f;
    public int ekstraMermiBonusu = 0;

    [Header("Özel Kule / Büyü Ayarları (Otomatik Varsayılanlı)")]
    public float kacinmaSansi = 0.30f;          // Bulut Kulesi (Seviye 1 temel dodge)
    public float kalkanMiktari = 25f;           // Aegis Sunağı (Seviye 1 temel kalkan)
    public float kritikCarpaniArtisi = 0.50f;   // İlahi Gazap (Kalıcı kritik çarpan artışı)
    public float firtinaSuresi = 6.0f;          // Fırtına Rüzgarı (Zirve hız süresi)
    public float ozelEtkiYaricapi = 2.6f;       // Alan etkileri için yarıçap

    public KartOzellikTuru OzellikTurunuGetir()
    {
        if (ozellikTuru != KartOzellikTuru.Otomatik)
            return ozellikTuru;

        string birlesik = NormalizeMetin($"{kartID} {kartAdi} {name}");
        if (birlesik.Contains("bulut")) return KartOzellikTuru.BulutKulesi;
        if (birlesik.Contains("aegis") || birlesik.Contains("sunak") || birlesik.Contains("sunag")) return KartOzellikTuru.AegisSunagi;
        if (birlesik.Contains("zeus") && (birlesik.Contains("heykel") || kartTuru == KartTuru.Bina)) return KartOzellikTuru.ZeusHeykeli;
        if (birlesik.Contains("ilahi") || birlesik.Contains("gazap")) return KartOzellikTuru.IlahiGazap;
        if (birlesik.Contains("firtina") || birlesik.Contains("ruzgar")) return KartOzellikTuru.FirtinaRuzgari;

        return KartOzellikTuru.Otomatik;
    }

    private static string NormalizeMetin(string metin)
    {
        if (string.IsNullOrEmpty(metin)) return "";
        return metin
            .Replace('İ', 'i').Replace('I', 'i').Replace('ı', 'i')
            .Replace('Ş', 's').Replace('ş', 's')
            .Replace('Ğ', 'g').Replace('ğ', 'g')
            .Replace('Ü', 'u').Replace('ü', 'u')
            .Replace('Ö', 'o').Replace('ö', 'o')
            .Replace('Ç', 'c').Replace('ç', 'c')
            .ToLowerInvariant();
    }
}