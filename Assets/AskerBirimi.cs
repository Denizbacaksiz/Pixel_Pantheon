using System.Collections;
using UnityEngine;
using TMPro;

public class AskerBirimi : MonoBehaviour
{
    [Header("Statlar")]
    public bool dusmanMi = false;
    public bool menzilliMi = false;
    public float can = 30f;
    public float hasar = 8f;
    public float saldiriHizi = 1.2f;
    public float hareketHizi = 1.9f;
    public float saldiriMenzili = 0.65f;

    [Header("Özel Kart Efektleri")]
    public float menzilliKacinmaSansi = 0f;
    public float kalkanCani = 0f;
    public float kritikSans = 0f;
    public float kritikHasarCarpani = 1.5f;

    public Sprite mermiSprite;
    public Color mermiRengi = Color.yellow;
    public float mermiBoyutu = 0.09f;

    [Header("Senkron ve Yavaş Nefes Alma")]
    public float nefesHizi = 2.8f;
    public float nefesMiktari = 0.08f;
    public float ziplamaHizi = 14f;
    public float ziplamaYuksekligi = 0.04f;

    [Header("Yan Yana Durma / İç İçe Girmeme")]
    public float kisiselAlanYaricapi = 0.17f;
    public float ayristirmaGucu = 1.8f;

    private Vector3 temelOlcek;
    private SpriteRenderer sr;
    private SpriteRenderer beyazSiluetSr;
    private Transform gorselTransform;
    private Coroutine parlamaRutini;
    private Coroutine saldiriStretchRutini;
    private Vector3 saldiriEkOlcek = Vector3.one;

    private bool savasAktifMi = false;
    private Vector3 hedefCepheKonumu;
    private bool cepheyeYerlesiyorMu = false;
    private AskerBirimi hedefDusman;
    private float saldiriSayaci = 0f;
    private float taramaSayaci = 0f;

    private SpriteRenderer[] kalkanKonturSr;
    private Coroutine firtinaRutini;
    private float firtinaHareketCarpani = 1f;
    private float firtinaSaldiriCarpani = 1f;

    public bool CepheyeYerlesiyorMu => cepheyeYerlesiyorMu;

    private static AudioClip globalHasarSesi;
    private static AudioClip globalFirlaticiSesi;
    private static AudioSource globalSesKaynagi;
    private static float sonHasarSesiZamani = -10f;
    private static float sonFirlaticiSesiZamani = -10f;

    public static void SesleriAyarla(AudioClip hasarKlip, AudioClip firlaticiKlip, AudioSource kaynak)
    {
        globalHasarSesi = hasarKlip;
        globalFirlaticiSesi = firlaticiKlip;
        globalSesKaynagi = kaynak;
        sonHasarSesiZamani = -10f;
        sonFirlaticiSesiZamani = -10f;
    }

    public static void FirlaticiSesiCal()
    {
        if (globalFirlaticiSesi != null && globalSesKaynagi != null && Time.unscaledTime - sonFirlaticiSesiZamani >= 0.08f)
        {
            sonFirlaticiSesiZamani = Time.unscaledTime;
            globalSesKaynagi.pitch = Random.Range(0.93f, 1.07f);
            globalSesKaynagi.PlayOneShot(globalFirlaticiSesi, 0.55f);
        }
    }

    public void Kur(
        Sprite sprite,
        float hedefBoyut,
        bool dusman,
        float hp,
        float dmg,
        float atkSpd,
        bool menzilli = false,
        float menzil = 0.65f,
        Sprite ozelMermi = null,
        Color? mermiRenk = null,
        float mermiOlcek = 0.09f)
    {
        dusmanMi = dusman;
        can = hp;
        hasar = dmg;
        saldiriHizi = atkSpd;
        menzilliMi = menzilli;
        saldiriMenzili = menzilli ? Mathf.Max(2.8f, menzil) : 0.55f;
        mermiSprite = ozelMermi;
        mermiRengi = mermiRenk ?? (dusman ? new Color(1f, 0.35f, 0.35f) : new Color(0.4f, 0.9f, 1f));
        mermiBoyutu = mermiOlcek;

        GameObject gorselObj = new GameObject("AskerGorseli");
        gorselObj.transform.SetParent(transform);
        gorselObj.transform.localPosition = Vector3.zero;
        gorselTransform = gorselObj.transform;

        sr = gorselObj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 14;
        if (dusmanMi) sr.flipX = true;

        GameObject flasObj = new GameObject("BeyazParlamaKatmani");
        flasObj.transform.SetParent(gorselTransform);
        flasObj.transform.localPosition = Vector3.zero;
        flasObj.transform.localScale = Vector3.one;

        beyazSiluetSr = flasObj.AddComponent<SpriteRenderer>();
        beyazSiluetSr.sprite = sprite;
        beyazSiluetSr.sortingOrder = 15;
        beyazSiluetSr.flipX = sr.flipX;
        Shader beyazShader = Shader.Find("GUI/Text Shader");
        if (beyazShader != null)
            beyazSiluetSr.material = new Material(beyazShader);
        beyazSiluetSr.color = new Color(1f, 1f, 1f, 0f);

        if (sprite != null && sprite.bounds.size.x > 0f && sprite.bounds.size.y > 0f)
        {
            float enBuyukKenar = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            float oran = hedefBoyut / enBuyukKenar;
            temelOlcek = new Vector3(oran, oran, 1f);
            gorselTransform.localScale = temelOlcek;
        }
        else
        {
            temelOlcek = Vector3.one * hedefBoyut;
        }
    }

    public void CepheyeDizil(Vector3 cepheNoktasi)
    {
        savasAktifMi = false;
        hedefCepheKonumu = cepheNoktasi;
        cepheyeYerlesiyorMu = true;
        SavasFaziYoneticisi.Instance?.BirimDiziliminiKaydet(this);    }

    public void SavasiBaslat()
    {
        cepheyeYerlesiyorMu = false;
        savasAktifMi = true;
        saldiriSayaci = Random.Range(0f, 0.35f);
    }

    public void HasarBuffAl(float miktar)
    {
        hasar += miktar;
    }

    public void CanBuffAl(float miktar)
    {
        can += miktar;
    }

    public void HizBuffAl(float miktar)
    {
        saldiriHizi = Mathf.Max(0.15f, saldiriHizi + miktar);
    }

    public void KacinmaSansiAyarla(float sans)
    {
        menzilliKacinmaSansi = Mathf.Clamp(Mathf.Max(menzilliKacinmaSansi, sans), 0f, 0.80f);
    }

    public void KritikBuffAl(float sansArtisi, float carpanArtisi)
    {
        kritikSans = Mathf.Clamp(kritikSans + sansArtisi, 0f, 0.85f);
        kritikHasarCarpani += carpanArtisi;
    }

    public void KalkanVer(float miktar)
    {
        if (miktar <= 0f) return;
        kalkanCani += miktar;
        KalkanGorseliniGuncelle();
    }

    public void GeciciZirveHizVer(float sure)
    {
        if (firtinaRutini != null) StopCoroutine(firtinaRutini);
        firtinaRutini = StartCoroutine(FirtinaZirveHizRutini(sure));
    }

    private IEnumerator FirtinaZirveHizRutini(float sure)
    {
        firtinaHareketCarpani = 1.85f;
        firtinaSaldiriCarpani = 2.20f;
        if (sr != null) sr.color = new Color(0.75f, 0.98f, 1f, 1f);
        UcusanYaziOlustur("FIRTINA!", new Color(0.50f, 0.95f, 1f));

        yield return new WaitForSeconds(sure);

        firtinaHareketCarpani = 1f;
        firtinaSaldiriCarpani = 1f;
        if (sr != null) sr.color = Color.white;
        firtinaRutini = null;
    }

    public void MenzilliSaldiridanKacin()
    {
        UcusanYaziOlustur("DODGE!", new Color(0.45f, 0.95f, 1f));
        if (parlamaRutini != null) StopCoroutine(parlamaRutini);
        parlamaRutini = StartCoroutine(YumusakBeyazParlamaEfekti());
    }

    private void KalkanGorseliniGuncelle()
    {
        if (sr == null || sr.sprite == null || gorselTransform == null) return;

        if (kalkanCani > 0f)
        {
            if (kalkanKonturSr == null)
            {
                kalkanKonturSr = new SpriteRenderer[4];
                float pikselBoyutu = (sr.sprite.rect.width > 0f) ? (sr.sprite.bounds.size.x / sr.sprite.rect.width) : 0.04f;
                Vector3[] yonler = new Vector3[]
                {
                    new Vector3(pikselBoyutu, 0f, 0f),
                    new Vector3(-pikselBoyutu, 0f, 0f),
                    new Vector3(0f, pikselBoyutu, 0f),
                    new Vector3(0f, -pikselBoyutu, 0f)
                };

                Shader duzShader = Shader.Find("GUI/Text Shader");
                Material kalkanMat = duzShader != null ? new Material(duzShader) : null;

                for (int i = 0; i < 4; i++)
                {
                    GameObject kObj = new GameObject($"KalkanPikselKontur_{i}");
                    kObj.transform.SetParent(gorselTransform, false);
                    kObj.transform.localPosition = yonler[i];
                    kObj.transform.localScale = Vector3.one;

                    SpriteRenderer kSr = kObj.AddComponent<SpriteRenderer>();
                    kSr.sprite = sr.sprite;
                    kSr.flipX = sr.flipX;
                    kSr.sortingOrder = sr.sortingOrder - 1;
                    if (kalkanMat != null) kSr.material = kalkanMat;
                    kSr.color = new Color(0.28f, 0.85f, 1f, 0.92f);
                    kalkanKonturSr[i] = kSr;
                }
            }

            for (int i = 0; i < kalkanKonturSr.Length; i++)
            {
                if (kalkanKonturSr[i] != null)
                {
                    kalkanKonturSr[i].enabled = true;
                    kalkanKonturSr[i].flipX = sr.flipX;
                    kalkanKonturSr[i].sortingOrder = sr.sortingOrder - 1;
                }
            }
        }
        else if (kalkanKonturSr != null)
        {
            for (int i = 0; i < kalkanKonturSr.Length; i++)
            {
                if (kalkanKonturSr[i] != null)
                    kalkanKonturSr[i].enabled = false;
            }
        }
    }

    public void UcusanYaziOlustur(string metin, Color renk)
    {
        GameObject yaziObj = new GameObject("UcusanYazi");
        yaziObj.transform.position = transform.position + new Vector3(0f, 0.36f, 0f);
        TextMeshPro tmp = yaziObj.AddComponent<TextMeshPro>();
        tmp.text = metin;
        tmp.fontSize = 1.45f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = renk;
        tmp.sortingOrder = 110;

        OyunDesteYoneticisi deste = FindFirstObjectByType<OyunDesteYoneticisi>();
        if (deste != null && deste.pixelifyFont != null)
            tmp.font = deste.pixelifyFont;

        UcusanYaziEfekti efekt = yaziObj.AddComponent<UcusanYaziEfekti>();
        efekt.Baslat(tmp);
    }

    void Update()
    {
        if (gorselTransform == null) return;

        float nefes = Mathf.Sin(Time.time * nefesHizi) * nefesMiktari;
        gorselTransform.localScale = new Vector3(
            temelOlcek.x * (1f - nefes * 0.55f) * saldiriEkOlcek.x,
            temelOlcek.y * (1f + nefes) * saldiriEkOlcek.y,
            1f
        );

        if (sr != null)
        {
            int derinlikSirasi = Mathf.Max(6, 40 - Mathf.RoundToInt(transform.position.y * 10f));
            sr.sortingOrder = derinlikSirasi;
            if (beyazSiluetSr != null) beyazSiluetSr.sortingOrder = derinlikSirasi + 1;
            if (kalkanKonturSr != null)
            {
                for (int i = 0; i < kalkanKonturSr.Length; i++)
                {
                    if (kalkanKonturSr[i] != null)
                    {
                        kalkanKonturSr[i].sortingOrder = derinlikSirasi - 1;
                        kalkanKonturSr[i].flipX = sr.flipX;
                    }
                }
            }
        }

        if (cepheyeYerlesiyorMu)
        {
            transform.position = Vector2.MoveTowards(transform.position, hedefCepheKonumu, 3.6f * Time.deltaTime);
            float zip = Mathf.Abs(Mathf.Sin(Time.time * ziplamaHizi)) * ziplamaYuksekligi;
            gorselTransform.localPosition = new Vector3(0f, zip, 0f);

            if (Vector2.Distance(transform.position, hedefCepheKonumu) < 0.04f)
            {
                transform.position = hedefCepheKonumu;
                cepheyeYerlesiyorMu = false;
                gorselTransform.localPosition = Vector3.zero;
                SavasFaziYoneticisi.Instance?.BirimDizilimiBitti(this);            }
            return;
        }

        bool fazIzniVar = SavasFaziYoneticisi.Instance == null || SavasFaziYoneticisi.HasarVeyaAtesIzniVarMi();
        if (!savasAktifMi || !fazIzniVar)
        {
            gorselTransform.localPosition = Vector3.zero;
            return;
        }

        taramaSayaci -= Time.deltaTime;
        if (hedefDusman == null || !hedefDusman.gameObject.activeInHierarchy || taramaSayaci <= 0f)
        {
            EnYakinRakibiBul();
            taramaSayaci = 0.25f;
        }

        if (hedefDusman != null)
        {
            float mesafe = Vector2.Distance(transform.position, hedefDusman.transform.position);

            if (sr != null)
            {
                bool solaBak = (hedefDusman.transform.position.x < transform.position.x);
                sr.flipX = solaBak;
                if (beyazSiluetSr != null) beyazSiluetSr.flipX = solaBak;
            }

            float guncelHareketHizi = hareketHizi * firtinaHareketCarpani;
            float guncelAtkHizi = saldiriHizi * firtinaSaldiriCarpani;

            if (mesafe > saldiriMenzili)
            {
                transform.position = Vector2.MoveTowards(transform.position, hedefDusman.transform.position, guncelHareketHizi * Time.deltaTime);
                float ziplama = Mathf.Abs(Mathf.Sin(Time.time * ziplamaHizi)) * ziplamaYuksekligi;
                gorselTransform.localPosition = new Vector3(0f, ziplama, 0f);
            }
            else
            {
                gorselTransform.localPosition = Vector3.zero;
                saldiriSayaci += Time.deltaTime;
                if (saldiriSayaci >= (1f / Mathf.Max(0.15f, guncelAtkHizi)))
                {
                    saldiriSayaci = 0f;
                    VurusYap(hedefDusman);
                }
            }
        }
        else if (dusmanMi)
        {
            OyunDesteYoneticisi yonetici = FindFirstObjectByType<OyunDesteYoneticisi>();
            Vector3 anaBinaKonumu = (yonetici != null) ? yonetici.AnaBinaKonumunuGetir() : Vector3.zero;

            if (sr != null)
            {
                bool solaBak = (anaBinaKonumu.x < transform.position.x);
                sr.flipX = solaBak;
                if (beyazSiluetSr != null) beyazSiluetSr.flipX = solaBak;
            }

            transform.position = Vector2.MoveTowards(transform.position, anaBinaKonumu, hareketHizi * Time.deltaTime);
            float ziplama = Mathf.Abs(Mathf.Sin(Time.time * ziplamaHizi)) * ziplamaYuksekligi;
            gorselTransform.localPosition = new Vector3(0f, ziplama, 0f);

            if (Vector2.Distance(transform.position, anaBinaKonumu) < 0.55f)
            {
                if (yonetici != null)
                    yonetici.AnaBinayaDusmanDegdi();
                Destroy(gameObject);
                return;
            }
        }

        IcIceGirmeyiOnle();
    }

    private void IcIceGirmeyiOnle()
    {
        AskerBirimi[] tumAskerler = FindObjectsByType<AskerBirimi>(FindObjectsSortMode.None);
        Vector2 itmeVektoru = Vector2.zero;

        for (int i = 0; i < tumAskerler.Length; i++)
        {
            AskerBirimi diger = tumAskerler[i];
            if (diger == null || diger == this || diger.dusmanMi != this.dusmanMi) continue;

            Vector2 fark = (Vector2)transform.position - (Vector2)diger.transform.position;
            fark.y *= 1.5f;
            float mesafe = fark.magnitude;

            if (mesafe < kisiselAlanYaricapi)
            {
                Vector2 yon = (mesafe > 0.001f) ? (fark / mesafe) : Random.insideUnitCircle.normalized;
                yon.y /= 1.5f;
                float siddet = (kisiselAlanYaricapi - mesafe) / kisiselAlanYaricapi;
                itmeVektoru += yon * siddet;
            }
        }

        if (itmeVektoru.sqrMagnitude > 0.0001f)
        {
            transform.position += (Vector3)(itmeVektoru * ayristirmaGucu * Time.deltaTime);
        }
    }

    private void EnYakinRakibiBul()
    {
        AskerBirimi[] tumAskerler = FindObjectsByType<AskerBirimi>(FindObjectsSortMode.None);
        float enKisaMesafe = float.MaxValue;
        AskerBirimi secilen = null;

        for (int i = 0; i < tumAskerler.Length; i++)
        {
            if (tumAskerler[i] == null || tumAskerler[i].dusmanMi == this.dusmanMi) continue;
            float d = Vector2.Distance(transform.position, tumAskerler[i].transform.position);
            if (d < enKisaMesafe)
            {
                enKisaMesafe = d;
                secilen = tumAskerler[i];
            }
        }
        hedefDusman = secilen;
    }

    private void VurusYap(AskerBirimi rakip)
    {
        Vector3 yon = (rakip.transform.position - transform.position).normalized;

        bool kritikMi = (kritikSans > 0f && Random.value < kritikSans);
        float vurulanHasar = kritikMi ? (hasar * kritikHasarCarpani) : hasar;
        if (kritikMi)
            UcusanYaziOlustur("KRİTİK!", new Color(1f, 0.85f, 0.2f));

        if (menzilliMi)
        {
            gorselTransform.localPosition = -yon * 0.04f;
            MermiObjesi.Firlat(transform.position + new Vector3(0f, 0.06f, 0f), rakip.transform, vurulanHasar, mermiSprite, mermiRengi, dusmanMi, mermiBoyutu);
        }
        else
        {
            if (saldiriStretchRutini != null) StopCoroutine(saldiriStretchRutini);
            saldiriStretchRutini = StartCoroutine(YakinDovusStretchEfekti(yon));
            rakip.HasarAl(vurulanHasar);
        }
    }

    private IEnumerator YakinDovusStretchEfekti(Vector3 yon)
    {
        float sure = 0.16f;
        float gecen = 0f;
        while (gecen < sure)
        {
            gecen += Time.deltaTime;
            float t = gecen / sure;
            float egri = Mathf.Sin(t * Mathf.PI);
            saldiriEkOlcek = new Vector3(1f + (0.26f * egri), 1f - (0.15f * egri), 1f);
            if (gorselTransform != null)
                gorselTransform.localPosition = yon * (0.10f * egri);
            yield return null;
        }
        saldiriEkOlcek = Vector3.one;
        if (gorselTransform != null)
            gorselTransform.localPosition = Vector3.zero;
    }

    public void HasarAl(float miktar)
    {
        if (kalkanCani > 0f)
        {
            float emilen = Mathf.Min(kalkanCani, miktar);
            kalkanCani -= emilen;
            miktar -= emilen;
            KalkanGorseliniGuncelle();
            if (miktar <= 0f)
            {
                if (parlamaRutini != null) StopCoroutine(parlamaRutini);
                parlamaRutini = StartCoroutine(YumusakBeyazParlamaEfekti());
                return;
            }
        }

        can -= miktar;

        if (globalHasarSesi != null && globalSesKaynagi != null && Time.unscaledTime - sonHasarSesiZamani >= 0.07f)
        {
            sonHasarSesiZamani = Time.unscaledTime;
            globalSesKaynagi.pitch = Random.Range(0.92f, 1.08f);
            globalSesKaynagi.PlayOneShot(globalHasarSesi, 0.65f);
        }

        if (can <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        if (parlamaRutini != null) StopCoroutine(parlamaRutini);
        parlamaRutini = StartCoroutine(YumusakBeyazParlamaEfekti());
    }

    private IEnumerator YumusakBeyazParlamaEfekti()
    {
        if (beyazSiluetSr == null) yield break;

        float yukselisSuresi = 0.06f;
        float inisSuresi = 0.18f;
        float gecen = 0f;

        while (gecen < yukselisSuresi)
        {
            gecen += Time.deltaTime;
            float alfa = Mathf.Lerp(0f, 0.85f, gecen / yukselisSuresi);
            beyazSiluetSr.color = new Color(1f, 1f, 1f, alfa);
            yield return null;
        }

        gecen = 0f;
        while (gecen < inisSuresi)
        {
            gecen += Time.deltaTime;
            float alfa = Mathf.Lerp(0.85f, 0f, gecen / inisSuresi);
            beyazSiluetSr.color = new Color(1f, 1f, 1f, alfa);
            yield return null;
        }

        beyazSiluetSr.color = new Color(1f, 1f, 1f, 0f);
    }
}

public class MermiObjesi : MonoBehaviour
{
    private Transform hedefTransform;
    private Vector3 hedefSonKonum;
    private float hasar;
    private float hiz = 7.5f;
    private bool dusmanMermisiMi;

    public static void Firlat(Vector3 baslangic, Transform hedef, float dmg, Sprite ozelSprite, Color renk, bool dusmanMi, float boyut = 0.09f)
    {
        AskerBirimi.FirlaticiSesiCal();

        GameObject mObj = new GameObject("Mermi");
        mObj.transform.position = baslangic;

        SpriteRenderer sr = mObj.AddComponent<SpriteRenderer>();
        sr.sprite = ozelSprite != null ? ozelSprite : VarsayilanOkSpriteOlustur();
        sr.color = ozelSprite != null ? Color.white : renk;
        sr.sortingOrder = 90;

        if (sr.sprite != null && sr.sprite.bounds.size.x > 0f)
        {
            float enBuyukKenar = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
            float oran = boyut / enBuyukKenar;
            mObj.transform.localScale = new Vector3(oran, oran, 1f);
        }

        MermiObjesi mermi = mObj.AddComponent<MermiObjesi>();
        mermi.hedefTransform = hedef;
        mermi.hedefSonKonum = hedef != null ? hedef.position : baslangic + Vector3.right;
        mermi.hasar = dmg;
        mermi.dusmanMermisiMi = dusmanMi;
    }

    void Update()
    {
        if (hedefTransform != null)
            hedefSonKonum = hedefTransform.position;

        Vector3 yon = (hedefSonKonum - transform.position).normalized;
        float aci = Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, aci);
        transform.position = Vector2.MoveTowards(transform.position, hedefSonKonum, hiz * Time.deltaTime);

        if (Vector2.Distance(transform.position, hedefSonKonum) < 0.14f)
        {
            if (hedefTransform != null)
            {
                AskerBirimi hedefAsker = hedefTransform.GetComponent<AskerBirimi>();
                if (hedefAsker != null)
                {
                    if (dusmanMermisiMi && !hedefAsker.dusmanMi && hedefAsker.menzilliKacinmaSansi > 0f && Random.value < hedefAsker.menzilliKacinmaSansi)
                    {
                        hedefAsker.MenzilliSaldiridanKacin();
                    }
                    else
                    {
                        hedefAsker.HasarAl(hasar);
                    }
                }
            }
            Destroy(gameObject);
        }
    }

    private static Sprite VarsayilanOkSpriteOlustur()
    {
        Texture2D tex = new Texture2D(10, 3, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 10; x++)
                tex.SetPixel(x, y, (y == 1 || x > 7) ? Color.white : Color.clear);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 10, 3), new Vector2(0.5f, 0.5f), 16f);
    }
}

public class UcusanYaziEfekti : MonoBehaviour
{
    private TextMeshPro tmp;
    private Vector3 baslangic;
    private Color basRenk;
    private float gecen = 0f;
    private float sure = 0.55f;

    public void Baslat(TextMeshPro yaziTmp)
    {
        tmp = yaziTmp;
        baslangic = transform.position;
        basRenk = tmp != null ? tmp.color : Color.white;
    }

    void Update()
    {
        gecen += Time.deltaTime;
        float t = Mathf.Clamp01(gecen / sure);
        transform.position = baslangic + new Vector3(0f, t * 0.42f, 0f);
        if (tmp != null)
            tmp.color = new Color(basRenk.r, basRenk.g, basRenk.b, Mathf.Lerp(1f, 0f, t));

        if (gecen >= sure)
            Destroy(gameObject);
    }
}