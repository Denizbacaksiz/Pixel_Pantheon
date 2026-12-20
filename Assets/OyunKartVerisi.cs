using UnityEngine;

public enum KartTuru
{
    AnaBina,
    Bina,
    Asker,
    Buff
}

[CreateAssetMenu(fileName = "YeniKart", menuName = "Oyun/Oyun Karti Verisi")]
public class OyunKartVerisi : ScriptableObject
{
    [Header("Kimlik ve Tür")]
    public string kartID;
    public string kartAdi;
    public KartTuru kartTuru;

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
}