using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum SavasFazi
{
    DizilimOncesi,
    SavasAktif
}

public class SavasFaziYoneticisi : MonoBehaviour
{
    public static SavasFaziYoneticisi Instance { get; private set; }

    [Header("Dizilim Ayarları")]
    [Tooltip("Tüm birimlerin hareket/yerleşme animasyonunun bitmesini beklemek için ufak tampon (sn)")]
    public float yerlesimTamponSuresi = 0.2f;

    [Tooltip("Dizilim sinyali hiç gelmezse güvenlik için yedek süre (0 = kapalı)")]
    public float guvenlikZamanAsimi = 4f;

    [Tooltip("Sahne açılır açılmaz otomatik dizilim kontrolü başlasın mı?")]
    public bool otomatikBaslat = true;

    public SavasFazi AktifFaz { get; private set; } = SavasFazi.DizilimOncesi;
    public bool SavasBasladiMi => AktifFaz == SavasFazi.SavasAktif;

    public event Action<SavasFazi> FazDegisti;

    private readonly HashSet<AskerBirimi> beklenenBirimler = new HashSet<AskerBirimi>();
    private Coroutine beklemeRutini;
    private Coroutine zamanAsimiRutini;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        AktifFaz = SavasFazi.DizilimOncesi;
    }

    void Start()
    {
        if (otomatikBaslat)
            DizilimFaziniBaslat();
    }

    public void DizilimFaziniBaslat(IEnumerable<AskerBirimi> beklenenBirimListesi = null)
    {
        if (beklemeRutini != null) StopCoroutine(beklemeRutini);
        if (zamanAsimiRutini != null) StopCoroutine(zamanAsimiRutini);

        beklenenBirimler.Clear();
        if (beklenenBirimListesi != null)
        {
            foreach (AskerBirimi birim in beklenenBirimListesi)
            {
                if (birim != null)
                    beklenenBirimler.Add(birim);
            }
        }

        AktifFaz = SavasFazi.DizilimOncesi;
        FazDegisti?.Invoke(AktifFaz);

        if (guvenlikZamanAsimi > 0f)
            zamanAsimiRutini = StartCoroutine(GuvenlikZamanAsimiRutini());
    }

    public void BirimDiziliminiKaydet(AskerBirimi birim)
    {
        if (AktifFaz == SavasFazi.SavasAktif || birim == null) return;
        beklenenBirimler.Add(birim);
    }

    public void BirimDizilimiBitti(AskerBirimi birim)
    {
        if (AktifFaz == SavasFazi.SavasAktif) return;

        if (birim != null)
            beklenenBirimler.Remove(birim);

        beklenenBirimler.RemoveWhere(b => b == null);

        if (beklenenBirimler.Count == 0)
            DizilimiTamamla();
    }

    public void DizilimiTamamla()
    {
        if (AktifFaz == SavasFazi.SavasAktif) return;
        if (beklemeRutini != null) StopCoroutine(beklemeRutini);
        beklemeRutini = StartCoroutine(SavasiBaslatRutini());
    }

    private IEnumerator SavasiBaslatRutini()
    {
        if (yerlesimTamponSuresi > 0f)
            yield return new WaitForSeconds(yerlesimTamponSuresi);

        if (zamanAsimiRutini != null) StopCoroutine(zamanAsimiRutini);

        beklenenBirimler.Clear();
        AktifFaz = SavasFazi.SavasAktif;
        FazDegisti?.Invoke(AktifFaz);
    }

    private IEnumerator GuvenlikZamanAsimiRutini()
    {
        yield return new WaitForSeconds(guvenlikZamanAsimi);
        if (AktifFaz != SavasFazi.SavasAktif)
            DizilimiTamamla();
    }

    public static bool HasarVeyaAtesIzniVarMi()
    {
        return Instance != null && Instance.SavasBasladiMi;
    }
}