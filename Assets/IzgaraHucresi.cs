using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class IzgaraHucresi : MonoBehaviour
{
    [Header("Yerleşim ve Boyut Ayarları")]
    public SpriteRenderer binaGorseli;
    public Vector3 binaOfset = new Vector3(0f, 0.25f, 0f);
    public float hedefGorselYuksekligi = 1.65f;
    public float yedekAskerBoyutu = 0.22f;
    public float yedekMermiBoyutu = 0.09f;

    [Header("Seviye Yazı Fontu (Pixelify Sans)")]
    public TMP_FontAsset seviyeYaziFontu;

    [Header("Güncel Hücre Durumu")]
    public OyunKartVerisi yerlesenKart;
    public int mevcutSeviye = 0;
    public float guncelHasar;
    public float guncelSaldiriHizi;
    public int guncelMermiSayisi;

    private float buffHasarBonusu = 0f;
    private float buffHizBonusu = 0f;
    private float buffCanBonusu = 0f;
    private int buffMermiBonusu = 0;
    private float kritikSans = 0f;
    private float kritikHasarCarpani = 1.5f;
    private bool buffAldiMi = false;

    private Material orijinalMateryal;
    private Material beyazFlasMateryali;
    private Vector3 hedefNormalOlcek = Vector3.one;
    private TextMeshPro seviyeEtiketi;
    private SpriteRenderer zeminRenderer;
    private float kuleAtisSayaci = 0f;

    private List<AskerBirimi> manganinAskerleri = new List<AskerBirimi>();

    void Awake()
    {
        zeminRenderer = GetComponent<SpriteRenderer>();
        if (zeminRenderer != null)
            zeminRenderer.color = new Color(1f, 1f, 1f, 0.12f);

        if (binaGorseli == null)
        {
            GameObject binaObj = new GameObject("YerlesenBinaGorseli");
            binaObj.transform.SetParent(transform);
            binaObj.transform.localPosition = binaOfset;
            binaGorseli = binaObj.AddComponent<SpriteRenderer>();
            binaGorseli.sortingOrder = 10;
        }

        GameObject yaziObj = new GameObject("SeviyeEtiketiTMP");
        yaziObj.transform.SetParent(transform);
        yaziObj.transform.localPosition = binaOfset + new Vector3(0f, 0.72f, 0f);

        seviyeEtiketi = yaziObj.AddComponent<TextMeshPro>();
        seviyeEtiketi.alignment = TextAlignmentOptions.Center;
        seviyeEtiketi.fontSize = 2.6f;
        seviyeEtiketi.color = Color.white;
        seviyeEtiketi.sortingOrder = 25;
        seviyeEtiketi.text = "";
        yaziObj.SetActive(false);

        if (seviyeYaziFontu != null)
            seviyeEtiketi.font = seviyeYaziFontu;

        orijinalMateryal = binaGorseli.material;

        Shader beyazShader = Shader.Find("GUI/Text Shader");
        if (beyazShader != null)
            beyazFlasMateryali = new Material(beyazShader);

        DerinlikSirasiniGuncelle();
    }

    private void DerinlikSirasiniGuncelle()
    {
        int derinlikSirasi = Mathf.Max(6, 40 - Mathf.RoundToInt(transform.position.y * 10f));
        if (binaGorseli != null)
            binaGorseli.sortingOrder = derinlikSirasi;
        if (seviyeEtiketi != null)
            seviyeEtiketi.sortingOrder = derinlikSirasi + 2;
    }

    public void SeviyeFontuAyarla(TMP_FontAsset yeniFont)
    {
        seviyeYaziFontu = yeniFont;
        if (seviyeEtiketi != null && yeniFont != null)
            seviyeEtiketi.font = yeniFont;
    }

    void Update()
    {
        if (yerlesenKart == null || yerlesenKart.kartTuru != KartTuru.Bina) return;

        KartOzellikTuru ozellik = yerlesenKart.OzellikTurunuGetir();
        if (ozellik == KartOzellikTuru.BulutKulesi || ozellik == KartOzellikTuru.AegisSunagi)
            return;

        OyunDesteYoneticisi yonetici = FindFirstObjectByType<OyunDesteYoneticisi>();
        if (yonetici == null || !yonetici.SavasAktifMi()) return;

        kuleAtisSayaci += Time.deltaTime;
        float bekleme = 1f / Mathf.Max(0.2f, guncelSaldiriHizi);

        if (kuleAtisSayaci >= bekleme)
        {
            float menzil = (ozellik == KartOzellikTuru.ZeusHeykeli)
                ? (yerlesenKart.saldiriMenzili > 1f ? yerlesenKart.saldiriMenzili : 5.5f)
                : float.MaxValue;

            List<AskerBirimi> hedefler = EnYakinDusmanlariBul(Mathf.Max(1, guncelMermiSayisi), menzil);
            if (hedefler.Count > 0)
            {
                kuleAtisSayaci = 0f;
                float mBoyut = (yonetici != null) ? yonetici.ortakMermiBoyutu : yedekMermiBoyutu;
                Vector3 cikisNoktasi = transform.position + binaOfset + new Vector3(0f, 0.35f, 0f);

                for (int i = 0; i < hedefler.Count; i++)
                {
                    bool kritikMi = (kritikSans > 0f && Random.value < kritikSans);
                    float vurulanHasar = kritikMi ? (guncelHasar * kritikHasarCarpani) : guncelHasar;

                    if (ozellik == KartOzellikTuru.ZeusHeykeli)
                    {
                        StartCoroutine(ElektrikArkiEfekti(cikisNoktasi, hedefler[i].transform.position));
                        hedefler[i].HasarAl(vurulanHasar);
                        if (kritikMi)
                            hedefler[i].UcusanYaziOlustur("KRİTİK!", new Color(1f, 0.85f, 0.2f));
                    }
                    else
                    {
                        MermiObjesi.Firlat(
                            cikisNoktasi,
                            hedefler[i].transform,
                            vurulanHasar,
                            yerlesenKart.ozelMermiSprite,
                            yerlesenKart.mermiRengi,
                            dusmanMi: false,
                            boyut: mBoyut
                        );
                    }
                }
            }
        }
    }

    private IEnumerator ElektrikArkiEfekti(Vector3 baslangic, Vector3 bitis)
    {
        GameObject arkObj = new GameObject("ZeusElektrikArki");
        LineRenderer lr = arkObj.AddComponent<LineRenderer>();
        lr.positionCount = 6;
        for (int i = 0; i < 6; i++)
        {
            float t = i / 5f;
            Vector3 p = Vector3.Lerp(baslangic, bitis, t);
            if (i > 0 && i < 5)
            {
                p.x += Random.Range(-0.16f, 0.16f);
                p.y += Random.Range(-0.16f, 0.16f);
            }
            lr.SetPosition(i, p);
        }
        lr.startWidth = 0.09f;
        lr.endWidth = 0.05f;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = new Color(0.45f, 0.92f, 1f, 1f);
        lr.endColor = Color.white;
        lr.sortingOrder = 95;

        yield return new WaitForSeconds(0.14f);
        if (arkObj != null) Destroy(arkObj);
    }

    private List<AskerBirimi> EnYakinDusmanlariBul(int adet, float maksMenzil = float.MaxValue)
    {
        AskerBirimi[] tumAskerler = FindObjectsByType<AskerBirimi>();
        List<AskerBirimi> dusmanListesi = new List<AskerBirimi>();

        for (int i = 0; i < tumAskerler.Length; i++)
        {
            if (tumAskerler[i] == null || !tumAskerler[i].dusmanMi) continue;
            if (maksMenzil < float.MaxValue && Vector2.Distance(transform.position, tumAskerler[i].transform.position) > maksMenzil)
                continue;
            dusmanListesi.Add(tumAskerler[i]);
        }

        dusmanListesi.Sort((a, b) =>
            Vector2.Distance(transform.position, a.transform.position)
            .CompareTo(Vector2.Distance(transform.position, b.transform.position))
        );

        if (dusmanListesi.Count > adet)
            dusmanListesi.RemoveRange(adet, dusmanListesi.Count - adet);

        return dusmanListesi;
    }

    public void SecimVurgusuAyarla(bool goster)
    {
        if (zeminRenderer == null) return;
        zeminRenderer.color = goster
            ? new Color(1f, 1f, 1f, 0.65f)
            : new Color(1f, 1f, 1f, 0.12f);
    }

    public bool KartKabulEdilirMi(OyunKartVerisi gelenKart)
    {
        if (gelenKart == null) return false;

        KartOzellikTuru ozellik = gelenKart.OzellikTurunuGetir();

        // Fırtına Rüzgarı herhangi bir kareye (alan seçimi olarak) oynanabilir
        if (ozellik == KartOzellikTuru.FirtinaRuzgari)
            return true;

        // İlahi Gazap hem kulelere hem asker birimlerine kalıcı olarak uygulanabilir
        if (ozellik == KartOzellikTuru.IlahiGazap)
            return yerlesenKart != null;

        // Diğer Buff kartları sadece ASKER birimlerine basılabilir; binalara basılamaz
        if (gelenKart.kartTuru == KartTuru.Buff)
            return yerlesenKart != null && yerlesenKart.kartTuru == KartTuru.Asker;

        if (yerlesenKart == null)
        {
            // Sahnede zaten bir Ana Bina varsa, boş bir kareye ikinci bir Ana Bina kesinlikle kurulamaz!
            if (gelenKart.kartTuru == KartTuru.AnaBina)
            {
                OyunDesteYoneticisi yonetici = FindFirstObjectByType<OyunDesteYoneticisi>();
                if (yonetici != null && yonetici.AnaBinaKurulduMu())
                    return false;
            }
            return true;
        }

        // Mevcut aynı kartın üzerine koyulursa seviye yükseltir
        if (yerlesenKart.kartID == gelenKart.kartID)
        {
            if (yerlesenKart.kartTuru == KartTuru.AnaBina)
                return true;

            if (mevcutSeviye < 3)
                return true;
        }

        return false;
    }

    public bool KartiUygula(OyunKartVerisi gelenKart)
    {
        if (!KartKabulEdilirMi(gelenKart)) return false;

        KartOzellikTuru ozellik = gelenKart.OzellikTurunuGetir();

        if (ozellik == KartOzellikTuru.FirtinaRuzgari)
        {
            OyunDesteYoneticisi yonetici = FindFirstObjectByType<OyunDesteYoneticisi>();
            if (yonetici != null)
                yonetici.FirtinaRuzgariUygula(transform.position, gelenKart.ozelEtkiYaricapi, gelenKart.firtinaSuresi);
            return true;
        }

        if (ozellik == KartOzellikTuru.IlahiGazap)
        {
            kritikSans = (kritikSans <= 0f) ? 0.25f : Mathf.Min(0.85f, kritikSans + 0.15f);
            kritikHasarCarpani += Mathf.Max(0.25f, gelenKart.kritikCarpaniArtisi);
            buffAldiMi = true;
        }
        else if (gelenKart.kartTuru == KartTuru.Buff)
        {
            buffHasarBonusu += gelenKart.ekstraHasarBonusu;
            buffHizBonusu += gelenKart.ekstraHizBonusu;
            buffCanBonusu += gelenKart.ekstraCanBonusu;
            buffMermiBonusu += gelenKart.ekstraMermiBonusu;
            buffAldiMi = true;
        }
        else if (yerlesenKart == null)
        {
            yerlesenKart = gelenKart;
            mevcutSeviye = 1;
        }
        else
        {
            mevcutSeviye++;
        }

        StatlariVeGorseliGuncelle();
        DerinlikSirasiniGuncelle();

        if (yerlesenKart.kartTuru != KartTuru.Asker)
            StartCoroutine(BeyazFlasVePunchEfekti());

        return true;
    }

    private void StatlariVeGorseliGuncelle()
    {
        int artisKademesi = mevcutSeviye - 1;

        guncelHasar = yerlesenKart.temelHasar + (artisKademesi * yerlesenKart.seviyeBasiHasarArtisi) + buffHasarBonusu;
        guncelSaldiriHizi = yerlesenKart.temelSaldiriHizi + (artisKademesi * yerlesenKart.seviyeBasiHizArtisi) + buffHizBonusu;

        int ekstraMermi = (yerlesenKart.kacSeviyedeBirEkstraMermi > 0)
            ? (artisKademesi / yerlesenKart.kacSeviyedeBirEkstraMermi)
            : 0;
        guncelMermiSayisi = yerlesenKart.temelFirlatilabilirVeyaBirimSayisi + ekstraMermi + buffMermiBonusu;

        if (yerlesenKart.kartTuru == KartTuru.Asker)
        {
            binaGorseli.sprite = null;
            AskerMangasiniOlustur(mevcutSeviye * 4);
        }
        else if (yerlesenKart.seviyeGorselleri != null && yerlesenKart.seviyeGorselleri.Length > 0)
        {
            if (yerlesenKart.kartTuru == KartTuru.AnaBina)
            {
                int gorselIndex = Mathf.Clamp(mevcutSeviye - 1, 0, Mathf.Min(2, yerlesenKart.seviyeGorselleri.Length - 1));
                binaGorseli.sprite = yerlesenKart.seviyeGorselleri[gorselIndex];
            }
            else
            {
                binaGorseli.sprite = yerlesenKart.seviyeGorselleri[0];
            }

            if (binaGorseli.sprite != null && binaGorseli.sprite.bounds.size.y > 0f)
            {
                float turCarpani = yerlesenKart.kartTuru == KartTuru.AnaBina ? 1.25f : 1.0f;
                float oran = (hedefGorselYuksekligi * turCarpani) / binaGorseli.sprite.bounds.size.y;
                hedefNormalOlcek = new Vector3(oran, oran, 1f);
                binaGorseli.transform.localScale = hedefNormalOlcek;
            }
        }

        if (seviyeEtiketi != null)
        {
            seviyeEtiketi.gameObject.SetActive(true);
            if (seviyeYaziFontu != null)
                seviyeEtiketi.font = seviyeYaziFontu;

            string maxIsareti = (yerlesenKart.kartTuru != KartTuru.AnaBina && mevcutSeviye >= 3) ? " (MAX)" : "";
            string buffIsareti = buffAldiMi ? " +" : "";
            seviyeEtiketi.text = $"Lv.{mevcutSeviye}{maxIsareti}{buffIsareti}";
            seviyeEtiketi.color = buffAldiMi ? new Color(0.45f, 1f, 0.55f) : Color.white;
        }
    }

    public void AskerMangasiniOlustur(int askerSayisi)
    {
        for (int i = manganinAskerleri.Count - 1; i >= 0; i--)
        {
            if (manganinAskerleri[i] != null)
                Destroy(manganinAskerleri[i].gameObject);
        }
        manganinAskerleri.Clear();

        // Düşman tarafı için ayarlanan ortakKarakterBoyutu ve ortakMermiBoyutu değerlerini birebir kullan!
        OyunDesteYoneticisi yonetici = FindFirstObjectByType<OyunDesteYoneticisi>();
        float hedefAskerBoyutu = (yonetici != null) ? yonetici.ortakKarakterBoyutu : yedekAskerBoyutu;
        float hedefMermiBoyutu = (yonetici != null) ? yonetici.ortakMermiBoyutu : yedekMermiBoyutu;

        Sprite askerSprite = (yerlesenKart.seviyeGorselleri != null && yerlesenKart.seviyeGorselleri.Length > 0)
            ? yerlesenKart.seviyeGorselleri[0] : null;

        int sutunSayisi = Mathf.CeilToInt(Mathf.Sqrt(askerSayisi));
        int satirSayisi = Mathf.CeilToInt((float)askerSayisi / sutunSayisi);
        float ortaSutun = (sutunSayisi - 1) * 0.5f;
        float ortaSatir = (satirSayisi - 1) * 0.5f;

        float adimX = 0.18f;
        float adimY = 0.09f;

        for (int i = 0; i < askerSayisi; i++)
        {
            int r = i / sutunSayisi;
            int c = i % sutunSayisi;

            float dc = c - ortaSutun;
            float dr = r - ortaSatir;

            float isoX = (dc - dr) * adimX;
            float isoY = -(dc + dr) * adimY + 0.10f;

            Vector3 dunyaKonumu = transform.position + new Vector3(isoX, isoY, 0f);

            GameObject askerObj = new GameObject($"DostAsker_{i}");
            askerObj.transform.position = dunyaKonumu;

            AskerBirimi birim = askerObj.AddComponent<AskerBirimi>();
            birim.Kur(
                askerSprite,
                hedefAskerBoyutu,
                dusman: false,
                hp: 25f + (mevcutSeviye * 12f) + buffCanBonusu,
                dmg: guncelHasar,
                atkSpd: guncelSaldiriHizi,
                menzilli: yerlesenKart.menzilliMi,
                menzil: yerlesenKart.saldiriMenzili,
                ozelMermi: yerlesenKart.ozelMermiSprite,
                mermiRenk: yerlesenKart.mermiRengi,
                mermiOlcek: hedefMermiBoyutu
            );
            if (kritikSans > 0f)
            {
                birim.kritikSans = kritikSans;
                birim.kritikHasarCarpani = kritikHasarCarpani;
            }
            manganinAskerleri.Add(birim);
        }
    }

    public List<AskerBirimi> ManganinAskerleriniGetir()
    {
        manganinAskerleri.RemoveAll(a => a == null);
        return manganinAskerleri;
    }

    private IEnumerator BeyazFlasVePunchEfekti()
    {
        Transform t = binaGorseli.transform;

        if (beyazFlasMateryali != null)
            binaGorseli.material = beyazFlasMateryali;
        binaGorseli.color = Color.white;
        t.localScale = hedefNormalOlcek * 1.25f;

        yield return new WaitForSeconds(0.09f);

        binaGorseli.material = orijinalMateryal;

        float gecen = 0f;
        float sure = 0.14f;
        while (gecen < sure)
        {
            gecen += Time.deltaTime;
            t.localScale = Vector3.Lerp(hedefNormalOlcek * 1.25f, hedefNormalOlcek, gecen / sure);
            yield return null;
        }
        t.localScale = hedefNormalOlcek;
    }
}