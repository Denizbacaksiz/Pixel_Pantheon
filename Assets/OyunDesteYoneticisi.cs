using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;

[System.Serializable]
public class DusmanAskerProfili
{
    public string dusmanAdi = "Düşman Asker";
    public Sprite sprite;
    public bool uzakciMenzilliMi = false;
    public float saldiriMenzili = 2.9f;
    public float temelCan = 20f;
    public float temelHasar = 5f;
    public float saldiriHizi = 0.95f;
    public Sprite ozelMermiSprite;
    public Color mermiRengi = new Color(1f, 0.35f, 0.35f);
}

public class OyunDesteYoneticisi : MonoBehaviour
{
    [Header("Font ve Görsel Stil (Pixelify Sans)")]
    public TMP_FontAsset pixelifyFont;

    [Header("Ses Efektleri (Ses Dosyalarını Buraya Sürükle)")]
    public AudioClip yildirimSesi;
    public AudioClip karakterHasarSesi;
    public AudioClip firlaticiSesi;
    private AudioSource sesKaynagi;

    [Header("Kral Deste Profili")]
    public List<KralDesteProfili> kralDesteleri = new List<KralDesteProfili>();

    [Header("Düşman Asker Profilleri (Yakıncı / Uzakçı Ayarlarını Buradan Düzenle)")]
    public List<DusmanAskerProfili> dusmanProfilleri = new List<DusmanAskerProfili>();
    [Tooltip("Yukarıdaki Düşman Profilleri boş bırakılırsa yedek olarak buradaki spriteları kullanır.")]
    public List<Sprite> dusmanAskerSpritelari = new List<Sprite>();

    [Header("Ortak Asker ve Mermi Boyutu (Dost & Düşman Birebir Aynı)")]
    public float ortakKarakterBoyutu = 0.15f;
    public float ortakMermiBoyutu = 0.065f;

    [Header("İzometrik Savaş ve Kamera Ayarları (Nine Kings Tarzı Saf Dizilimi)")]
    public Vector3 normalKameraKonumu = new Vector3(0f, 0f, -10f);
    public Vector3 savasKameraKaymasi = new Vector3(2.2f, -1.25f, 0f);
    public Vector2 dostCepheMerkezi = new Vector2(1.8f, -0.95f);
    public Vector2 dusmanCepheMerkezi = new Vector2(6.2f, -3.15f);
    public Vector2 dusmanSpawnBaslangic = new Vector2(10.6f, -5.35f);
    public float savasOncesiDizilimBeklemesi = 1.85f;

    [Header("Ay Başı Buff Kulesi Ayarları")]
    public float buffEtkiYaricapi = 2.6f;

    [Header("Ana Bina Manuel Yıldırım & İzometrik Cursor Ayarları")]
    public List<Sprite> ozelYildirimKareleri = new List<Sprite>();
    public Sprite ozelCursorSprite;
    [Range(0.2f, 1f)] public float cursorOpaklik = 0.88f;
    public float yildirimBeklemeSuresi = 1f;
    public float yildirimEtkiYaricapi = 0.72f;
    public float yildirimGorselOlcegi = 1.0f;

    [Header("Eldeki 3 Kart Slotu")]
    public List<SuruklenebilirBinaKarti> eldekiKartSlotlari;
    public Vector2 kartBoyutu = new Vector2(230f, 335f);
    public float altYKonumu = -395f;
    public float kartlarArasiBosluk = 235f;

    [Header("12 Aylık Demo ve Sol Üst Piksel Kalp Ayarları")]
    public int toplamAy = 12;
    public int baslangicCani = 3;
    public Sprite ozelDoluKalpSprite;
    public Sprite ozelBosKalpSprite;
    public Vector2 solUstKalpKonumu = new Vector2(36f, -36f);
    public float kalpBoyutu = 46f;
    public float kalplerArasiBosluk = 12f;
    public TextMeshProUGUI ayGostergeYazisi;

    [Header("12. Ay Kırmızı Boss Uyarısı ve Oyun Sonu UI")]
    public Image kirmiziAlarmPerdesi;
    public TextMeshProUGUI uyariVeSonucYazisi;

    private KralDesteProfili aktifKralDestesi;
    private IzgaraHucresi anaBinaHucresi;
    private bool anaBinaKurulduMu = false;
    private int mevcutAy = 1;
    private int kalanCan;
    private bool kartOynamaKilidi = false;
    private bool savasSuAnAktifMi = false;
    private bool dizilimTamamlandiMi = false;
    private bool anaBinaSaldiriyaUgradiMi = false;
    private float anaBinaAtisSayaci = 0f;

    private RectTransform uiCursorRect;
    private Image uiCursorImage;

    private List<Image> solUstKalpIkonlari = new List<Image>();
    private Sprite doluPikselKalpSprite;
    private Sprite bosPikselKalpSprite;

    private bool otoSaldiriAktif = false;
    private Image otoButonArkaPlan;
    private TextMeshProUGUI otoButonYazisi;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;

        sesKaynagi = GetComponent<AudioSource>();
        if (sesKaynagi == null) sesKaynagi = gameObject.AddComponent<AudioSource>();
        sesKaynagi.priority = 160;
        sesKaynagi.volume = SesYoneticisi.Instance != null
            ? SesYoneticisi.Instance.oyunSesi
            : PlayerPrefs.GetFloat("Ayar_OyunSesi", 0.8f);
        AskerBirimi.SesleriAyarla(karakterHasarSesi, firlaticiSesi, sesKaynagi);

        UstAyVeUyariArayuzunuHazirla();
        SolUstPikselKalpleriOlustur();
        OtoSaldiriButonuOlustur();
        UIIzometrikCursorOlustur();

        if (Camera.main != null)
            normalKameraKonumu = Camera.main.transform.position;

        TumFontlariPixelifyYap();

        baslangicCani = Mathf.Max(3, baslangicCani);
        kalanCan = baslangicCani;
        UIGuncelle();

        if (kirmiziAlarmPerdesi != null)
            kirmiziAlarmPerdesi.color = new Color(0.85f, 0.05f, 0.05f, 0f);
        if (uyariVeSonucYazisi != null)
            uyariVeSonucYazisi.gameObject.SetActive(false);

        if (kralDesteleri.Count == 0 || eldekiKartSlotlari.Count == 0) return;

        int secilenKralIdx = Mathf.Clamp(PlayerPrefs.GetInt("SecilenKralIndex", 0), 0, kralDesteleri.Count - 1);
        aktifKralDestesi = kralDesteleri[secilenKralIdx];

        for (int i = 0; i < eldekiKartSlotlari.Count; i++)
        {
            if (eldekiKartSlotlari[i] != null)
            {
                eldekiKartSlotlari[i].GetComponent<RectTransform>().sizeDelta = kartBoyutu;
                eldekiKartSlotlari[i].gameObject.SetActive(false);
            }
        }

        if (aktifKralDestesi.anaBinaKarti != null && eldekiKartSlotlari[0] != null)
        {
            SuruklenebilirBinaKarti ilkKart = eldekiKartSlotlari[0];
            ilkKart.gameObject.SetActive(true);
            ilkKart.KartiGorsellestir(aktifKralDestesi.anaBinaKarti);
            ilkKart.DesteYuvasinaGonder(new Vector2(0f, altYKonumu), 0f, 0f);
        }
    }

    private Canvas SahneCanvasiniBul()
    {
        Canvas[] canvaslar = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        for (int i = 0; i < canvaslar.Length; i++)
        {
            if (canvaslar[i] != null &&
                canvaslar[i].gameObject.scene == gameObject.scene &&
                canvaslar[i].gameObject.name != "EscOtomatikCanvas")
            {
                return canvaslar[i];
            }
        }
        return null;
    }

    private void UstAyVeUyariArayuzunuHazirla()
    {
        Canvas hedefCanvas = SahneCanvasiniBul();
        if (hedefCanvas == null) return;

        if (kirmiziAlarmPerdesi == null)
        {
            GameObject perdeObj = new GameObject("KirmiziAlarmPerdesi_Oto");
            perdeObj.transform.SetParent(hedefCanvas.transform, false);
            perdeObj.transform.SetAsFirstSibling();

            RectTransform pRect = perdeObj.AddComponent<RectTransform>();
            pRect.anchorMin = Vector2.zero;
            pRect.anchorMax = Vector2.one;
            pRect.offsetMin = Vector2.zero;
            pRect.offsetMax = Vector2.zero;

            kirmiziAlarmPerdesi = perdeObj.AddComponent<Image>();
            kirmiziAlarmPerdesi.color = new Color(0.85f, 0.05f, 0.05f, 0f);
            kirmiziAlarmPerdesi.raycastTarget = false;
        }

        if (ayGostergeYazisi == null)
        {
            GameObject ayPanel = new GameObject("UstAyGostergePaneli");
            ayPanel.transform.SetParent(hedefCanvas.transform, false);

            RectTransform panelRect = ayPanel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 1f);
            panelRect.anchorMax = new Vector2(0.5f, 1f);
            panelRect.pivot = new Vector2(0.5f, 1f);
            panelRect.anchoredPosition = new Vector2(0f, -26f);
            panelRect.sizeDelta = new Vector2(340f, 56f);

            Image arkaPlan = ayPanel.AddComponent<Image>();
            arkaPlan.color = new Color(0.08f, 0.08f, 0.10f, 0.65f);
            arkaPlan.raycastTarget = false;

            GameObject yaziObj = new GameObject("AyGostergeTMP");
            yaziObj.transform.SetParent(ayPanel.transform, false);

            RectTransform yRect = yaziObj.AddComponent<RectTransform>();
            yRect.anchorMin = Vector2.zero;
            yRect.anchorMax = Vector2.one;
            yRect.offsetMin = Vector2.zero;
            yRect.offsetMax = Vector2.zero;

            ayGostergeYazisi = yaziObj.AddComponent<TextMeshProUGUI>();
            ayGostergeYazisi.alignment = TextAlignmentOptions.Center;
            ayGostergeYazisi.fontSize = 30f;
            ayGostergeYazisi.color = new Color(1f, 0.92f, 0.65f);
            ayGostergeYazisi.raycastTarget = false;
            if (pixelifyFont != null) ayGostergeYazisi.font = pixelifyFont;
        }

        if (uyariVeSonucYazisi == null)
        {
            GameObject uyariObj = new GameObject("UyariVeSonucYazisi_Oto");
            uyariObj.transform.SetParent(hedefCanvas.transform, false);

            RectTransform uRect = uyariObj.AddComponent<RectTransform>();
            uRect.anchorMin = new Vector2(0.5f, 0.5f);
            uRect.anchorMax = new Vector2(0.5f, 0.5f);
            uRect.pivot = new Vector2(0.5f, 0.5f);
            uRect.anchoredPosition = new Vector2(0f, 95f);
            uRect.sizeDelta = new Vector2(960f, 220f);

            uyariVeSonucYazisi = uyariObj.AddComponent<TextMeshProUGUI>();
            uyariVeSonucYazisi.alignment = TextAlignmentOptions.Center;
            uyariVeSonucYazisi.fontSize = 38f;
            uyariVeSonucYazisi.color = new Color(1f, 0.25f, 0.25f);
            uyariVeSonucYazisi.raycastTarget = false;
            if (pixelifyFont != null) uyariVeSonucYazisi.font = pixelifyFont;
            uyariObj.SetActive(false);
        }
    }

    private void SolUstPikselKalpleriOlustur()
    {
        Canvas hedefCanvas = SahneCanvasiniBul();
        if (hedefCanvas == null) return;

        doluPikselKalpSprite = ozelDoluKalpSprite != null ? ozelDoluKalpSprite : PikselKalpSpriteOlustur(doluMu: true);
        bosPikselKalpSprite = ozelBosKalpSprite != null ? ozelBosKalpSprite : PikselKalpSpriteOlustur(doluMu: false);

        GameObject kalpKonteyner = new GameObject("SolUstCanKalpleri");
        kalpKonteyner.transform.SetParent(hedefCanvas.transform, false);

        RectTransform konteynerRect = kalpKonteyner.AddComponent<RectTransform>();
        konteynerRect.anchorMin = new Vector2(0f, 1f);
        konteynerRect.anchorMax = new Vector2(0f, 1f);
        konteynerRect.pivot = new Vector2(0f, 1f);
        konteynerRect.anchoredPosition = solUstKalpKonumu;

        int kalpAdedi = Mathf.Max(3, baslangicCani);
        solUstKalpIkonlari.Clear();

        for (int i = 0; i < kalpAdedi; i++)
        {
            GameObject kalpObj = new GameObject($"PikselKalp_{i + 1}");
            kalpObj.transform.SetParent(kalpKonteyner.transform, false);

            RectTransform kRect = kalpObj.AddComponent<RectTransform>();
            kRect.anchorMin = new Vector2(0f, 1f);
            kRect.anchorMax = new Vector2(0f, 1f);
            kRect.pivot = new Vector2(0f, 1f);
            kRect.sizeDelta = new Vector2(kalpBoyutu, kalpBoyutu);
            kRect.anchoredPosition = new Vector2(i * (kalpBoyutu + kalplerArasiBosluk), 0f);

            Image kImg = kalpObj.AddComponent<Image>();
            kImg.sprite = doluPikselKalpSprite;
            kImg.raycastTarget = false;
            solUstKalpIkonlari.Add(kImg);
        }
    }

    private Sprite PikselKalpSpriteOlustur(bool doluMu)
    {
        string[] harita = new string[]
        {
            "..OOO...OOO..",
            ".OXXXO.OXXXO.",
            "OXWXXXOXXXXXO",
            "OXWXXXXXXXXXO",
            "OXXXXXXXXXXXO",
            "OXXXXXXXXXXXO",
            ".OXXXXXXXXXO.",
            "..OXXXXXXXO..",
            "...OXXXXXO...",
            "....OXXXO....",
            ".....OXO.....",
            "......O......"
        };

        int yukseklik = harita.Length;
        int genislik = harita[0].Length;
        Texture2D tex = new Texture2D(genislik, yukseklik, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color konturRengi = new Color(0.12f, 0.04f, 0.06f, 1f);
        Color icRenk = doluMu ? new Color(0.92f, 0.14f, 0.18f, 1f) : new Color(0.24f, 0.22f, 0.25f, 0.75f);
        Color parlamaRengi = doluMu ? new Color(1f, 0.72f, 0.74f, 1f) : new Color(0.36f, 0.34f, 0.38f, 0.75f);

        for (int y = 0; y < yukseklik; y++)
        {
            string satir = harita[yukseklik - 1 - y];
            for (int x = 0; x < genislik; x++)
            {
                char c = satir[x];
                if (c == 'O') tex.SetPixel(x, y, konturRengi);
                else if (c == 'X') tex.SetPixel(x, y, icRenk);
                else if (c == 'W') tex.SetPixel(x, y, parlamaRengi);
                else tex.SetPixel(x, y, Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, genislik, yukseklik), new Vector2(0.5f, 0.5f), 16f);
    }

    private void OtoSaldiriButonuOlustur()
    {
        Canvas hedefCanvas = SahneCanvasiniBul();
        if (hedefCanvas == null) return;

        GameObject btnObj = new GameObject("OtoSaldiriButonu");
        btnObj.transform.SetParent(hedefCanvas.transform, false);

        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-36f, -36f);
        rect.sizeDelta = new Vector2(165f, 52f);

        otoButonArkaPlan = btnObj.AddComponent<Image>();
        otoButonArkaPlan.color = new Color(0.14f, 0.14f, 0.18f, 0.88f);

        Outline kenar = btnObj.AddComponent<Outline>();
        kenar.effectColor = new Color(0.92f, 0.76f, 0.30f, 1f);
        kenar.effectDistance = new Vector2(2f, -2f);

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(OtoSaldiriyiDegistir);

        GameObject yaziObj = new GameObject("OtoButonYazi");
        yaziObj.transform.SetParent(btnObj.transform, false);
        RectTransform yRect = yaziObj.AddComponent<RectTransform>();
        yRect.anchorMin = Vector2.zero;
        yRect.anchorMax = Vector2.one;
        yRect.offsetMin = Vector2.zero;
        yRect.offsetMax = Vector2.zero;

        otoButonYazisi = yaziObj.AddComponent<TextMeshProUGUI>();
        otoButonYazisi.alignment = TextAlignmentOptions.Center;
        otoButonYazisi.fontSize = 24f;
        otoButonYazisi.raycastTarget = false;
        if (pixelifyFont != null) otoButonYazisi.font = pixelifyFont;

        OtoButonGorseliniGuncelle();
    }

    private void OtoSaldiriyiDegistir()
    {
        otoSaldiriAktif = !otoSaldiriAktif;
        OtoButonGorseliniGuncelle();
    }

    private void OtoButonGorseliniGuncelle()
    {
        if (otoButonArkaPlan != null)
        {
            otoButonArkaPlan.color = otoSaldiriAktif
                ? new Color(0.16f, 0.56f, 0.28f, 0.95f)
                : new Color(0.14f, 0.14f, 0.18f, 0.88f);
        }
        if (otoButonYazisi != null)
        {
            otoButonYazisi.text = otoSaldiriAktif ? "OTO: AÇIK" : "OTO: KAPALI";
            otoButonYazisi.color = otoSaldiriAktif ? new Color(1f, 0.95f, 0.65f) : Color.white;
        }
    }

    private void UIIzometrikCursorOlustur()
    {
        Canvas hedefCanvas = SahneCanvasiniBul();
        if (hedefCanvas == null) return;

        GameObject cursorObj = new GameObject("IzometrikHedefCursorUI");
        cursorObj.transform.SetParent(hedefCanvas.transform, false);
        cursorObj.transform.SetAsLastSibling();

        uiCursorRect = cursorObj.AddComponent<RectTransform>();
        uiCursorRect.sizeDelta = new Vector2(96f, 50f);

        uiCursorImage = cursorObj.AddComponent<Image>();
        uiCursorImage.sprite = ozelCursorSprite != null ? ozelCursorSprite : OtomatikIzometrikAlanOlustur();
        uiCursorImage.color = new Color(0.55f, 0.95f, 1f, cursorOpaklik);
        uiCursorImage.raycastTarget = false;

        cursorObj.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Time.timeScale == 0f)
        {
            if (uiCursorImage != null) uiCursorImage.enabled = false;
            return;
        }

        if (Cursor.lockState != CursorLockMode.None)
            Cursor.lockState = CursorLockMode.None;

        if (Camera.main != null)
        {
            Vector3 hedefKamera = savasSuAnAktifMi ? (normalKameraKonumu + savasKameraKaymasi) : normalKameraKonumu;
            Camera.main.transform.position = Vector3.Lerp(Camera.main.transform.position, hedefKamera, Time.deltaTime * 4.2f);
        }

        Vector2 fareEkranPozisyonu = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        bool solTikBasildiMi = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        if (uiCursorRect != null)
        {
            if (!uiCursorRect.gameObject.activeSelf)
                uiCursorRect.gameObject.SetActive(true);

            uiCursorRect.transform.SetAsLastSibling();
            uiCursorRect.position = fareEkranPozisyonu;
        }

        if (savasSuAnAktifMi && dizilimTamamlandiMi)
        {
            anaBinaAtisSayaci += Time.deltaTime;
            bool atisaHazirMi = (anaBinaAtisSayaci >= yildirimBeklemeSuresi);

            if (uiCursorImage != null)
            {
                uiCursorImage.enabled = true;
                uiCursorImage.color = atisaHazirMi
                    ? new Color(0.45f, 0.95f, 1f, cursorOpaklik)
                    : new Color(0.85f, 0.95f, 1f, cursorOpaklik * 0.72f);
            }

            if (otoSaldiriAktif)
            {
                if (atisaHazirMi)
                {
                    AskerBirimi hedefDusman = EnYakinCanliDusmaniBul();
                    if (hedefDusman != null)
                    {
                        anaBinaAtisSayaci = 0f;
                        GokyuzundenYildirimCak(hedefDusman.transform.position);
                    }
                }
            }
            else if (solTikBasildiMi && atisaHazirMi)
            {
                bool uiUzerindeMi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (!uiUzerindeMi)
                {
                    anaBinaAtisSayaci = 0f;
                    Cursor.lockState = CursorLockMode.None;
                    StartCoroutine(CursorVurusNabzi());

                    Vector2 hedefDunyaNoktasi = FareDunyaNoktasiBul(fareEkranPozisyonu);
                    GokyuzundenYildirimCak(hedefDunyaNoktasi);
                }
            }
        }
        else if (uiCursorImage != null)
        {
            uiCursorImage.enabled = true;
            uiCursorImage.color = savasSuAnAktifMi
                ? new Color(1f, 0.85f, 0.35f, cursorOpaklik * 0.55f)
                : new Color(1f, 1f, 1f, cursorOpaklik);
        }
    }

    private AskerBirimi EnYakinCanliDusmaniBul()
    {
        AskerBirimi[] tumAskerler = FindObjectsByType<AskerBirimi>(FindObjectsSortMode.None);
        Vector3 referansNokta = AnaBinaKonumunuGetir();
        float enKisaMesafe = float.MaxValue;
        AskerBirimi enYakin = null;

        for (int i = 0; i < tumAskerler.Length; i++)
        {
            AskerBirimi asker = tumAskerler[i];
            if (asker == null || !asker.dusmanMi || asker.can <= 0f) continue;

            float mesafe = Vector2.Distance(referansNokta, asker.transform.position);
            if (mesafe < enKisaMesafe)
            {
                enKisaMesafe = mesafe;
                enYakin = asker;
            }
        }
        return enYakin;
    }

    private Vector2 FareDunyaNoktasiBul(Vector2 fareEkranPos)
    {
        if (Camera.main == null) return Vector2.zero;
        Ray isin = Camera.main.ScreenPointToRay(fareEkranPos);
        if (Mathf.Abs(isin.direction.z) > 0.0001f)
        {
            float mesafe = -isin.origin.z / isin.direction.z;
            Vector3 kesim = isin.GetPoint(mesafe);
            return new Vector2(kesim.x, kesim.y);
        }
        return Camera.main.ScreenToWorldPoint(fareEkranPos);
    }

    private IEnumerator CursorVurusNabzi()
    {
        if (uiCursorRect == null) yield break;
        uiCursorRect.localScale = Vector3.one * 1.25f;
        yield return new WaitForSeconds(0.08f);
        if (uiCursorRect != null)
            uiCursorRect.localScale = Vector3.one;
    }

    private void GokyuzundenYildirimCak(Vector2 hedefNokta)
    {
        if (!savasSuAnAktifMi || !dizilimTamamlandiMi)
            return;

        float temelDmg = (anaBinaHucresi != null && anaBinaHucresi.guncelHasar > 0f) ? anaBinaHucresi.guncelHasar : 15f;

        if (yildirimSesi != null && sesKaynagi != null)
        {
            sesKaynagi.pitch = Random.Range(0.95f, 1.05f);
            sesKaynagi.PlayOneShot(yildirimSesi, 0.8f);
        }

        if (ozelYildirimKareleri != null && ozelYildirimKareleri.Count > 0 && ozelYildirimKareleri[0] != null)
        {
            GameObject animObj = new GameObject("OzelYildirimAnimasyonu");
            animObj.transform.position = new Vector3(hedefNokta.x, hedefNokta.y, 0f);

            SpriteRenderer sr = animObj.AddComponent<SpriteRenderer>();
            sr.sprite = ozelYildirimKareleri[0];
            sr.color = Color.white;
            sr.sortingOrder = 100;

            float spriteYuksekligi = sr.sprite.bounds.size.y;
            float otomatikOlcek = (spriteYuksekligi > 0f) ? (2.6f / spriteYuksekligi) : 1f;
            animObj.transform.localScale = Vector3.one * (otomatikOlcek * yildirimGorselOlcegi);

            StartCoroutine(OzelYildirimKareleriniOynat(animObj, sr));
        }
        else
        {
            StartCoroutine(YedekSimsekCak(hedefNokta));
        }

        AskerBirimi[] tumAskerler = FindObjectsByType<AskerBirimi>(FindObjectsSortMode.None);
        for (int i = 0; i < tumAskerler.Length; i++)
        {
            if (tumAskerler[i] != null && tumAskerler[i].dusmanMi)
            {
                Vector2 askerAyakNoktasi = (Vector2)tumAskerler[i].transform.position;
                Vector2 fark = askerAyakNoktasi - hedefNokta;
                fark.y *= 1.8f;
                if (fark.magnitude <= yildirimEtkiYaricapi)
                {
                    tumAskerler[i].HasarAl(temelDmg);
                }
            }
        }
    }

    private IEnumerator YedekSimsekCak(Vector2 hedefNokta)
    {
        GameObject simsekObj = new GameObject("YedekSimsek");
        LineRenderer lr = simsekObj.AddComponent<LineRenderer>();
        lr.positionCount = 6;
        Vector3 ust = new Vector3(hedefNokta.x + Random.Range(-0.2f, 0.2f), hedefNokta.y + 6f, 0f);
        Vector3 alt = new Vector3(hedefNokta.x, hedefNokta.y, 0f);
        for (int i = 0; i < 6; i++)
        {
            float t = i / 5f;
            Vector3 p = Vector3.Lerp(ust, alt, t);
            if (i > 0 && i < 5) p.x += Random.Range(-0.22f, 0.22f);
            lr.SetPosition(i, p);
        }
        lr.startWidth = 0.16f;
        lr.endWidth = 0.08f;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = new Color(0.55f, 0.92f, 1f, 1f);
        lr.endColor = Color.white;
        lr.sortingOrder = 100;
        yield return new WaitForSeconds(0.18f);
        Destroy(simsekObj);
    }

    private IEnumerator OzelYildirimKareleriniOynat(GameObject obj, SpriteRenderer sr)
    {
        for (int i = 0; i < ozelYildirimKareleri.Count; i++)
        {
            if (obj == null) yield break;
            if (ozelYildirimKareleri[i] != null)
                sr.sprite = ozelYildirimKareleri[i];
            yield return new WaitForSeconds(0.06f);
        }
        if (obj != null)
            Destroy(obj);
    }

    private Sprite OtomatikIzometrikAlanOlustur()
    {
        int boyut = 64;
        Texture2D tex = new Texture2D(boyut, boyut, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        float merkez = boyut * 0.5f;

        for (int y = 0; y < boyut; y++)
        {
            for (int x = 0; x < boyut; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(merkez, merkez)) / merkez;
                if (dist <= 1.0f)
                {
                    float alfa = Mathf.Lerp(0.85f, 0.45f, dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alfa));
                }
                else
                {
                    tex.SetPixel(x, y, Color.clear);
                }
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, boyut, boyut), new Vector2(0.5f, 0.5f), 64f);
    }

    public Vector3 AnaBinaKonumunuGetir()
    {
        return anaBinaHucresi != null ? anaBinaHucresi.transform.position : Vector3.zero;
    }

    public bool AnaBinaKurulduMu()
    {
        return anaBinaKurulduMu;
    }

    public bool KartOynanabilirMi()
    {
        return !kartOynamaKilidi;
    }

    public bool SavasAktifMi()
    {
        return savasSuAnAktifMi && dizilimTamamlandiMi;
    }

    public void KartOynandi(OyunKartVerisi oynananKart)
    {
        if (!anaBinaKurulduMu && oynananKart.kartTuru == KartTuru.AnaBina)
        {
            anaBinaKurulduMu = true;
            IzgaraHucresi[] hucreler = FindObjectsByType<IzgaraHucresi>(FindObjectsSortMode.None);
            foreach (var h in hucreler)
            {
                if (h.yerlesenKart != null && h.yerlesenKart.kartTuru == KartTuru.AnaBina)
                {
                    anaBinaHucresi = h;
                    break;
                }
            }
            EliUceTamamlaVeHizala(garantiAsker: true);
            return;
        }

        AktifKartlariOrtala();

        if (mevcutAy < toplamAy)
        {
            if (AktifKartSayisi() <= 2)
            {
                kartOynamaKilidi = true;
                StartCoroutine(AylikSavasRutini(sonSavasMi: false));
            }
        }
        else
        {
            if (AktifKartSayisi() == 0)
            {
                kartOynamaKilidi = true;
                StartCoroutine(AylikSavasRutini(sonSavasMi: true));
            }
        }
    }

    private int AktifKartSayisi()
    {
        int sayac = 0;
        for (int i = 0; i < eldekiKartSlotlari.Count; i++)
        {
            if (eldekiKartSlotlari[i] != null && eldekiKartSlotlari[i].gameObject.activeSelf)
                sayac++;
        }
        return sayac;
    }

    private void EliUceTamamlaVeHizala(bool garantiAsker = false)
    {
        if (aktifKralDestesi == null) return;
        List<OyunKartVerisi> havuz = aktifKralDestesi.TumHavuzuGetir(anaBinaDahil: true);
        if (havuz.Count == 0) return;

        List<OyunKartVerisi> agirlikliHavuz = new List<OyunKartVerisi>(havuz);
        IzgaraHucresi[] hucreler = FindObjectsByType<IzgaraHucresi>(FindObjectsSortMode.None);
        foreach (var h in hucreler)
        {
            if (h.yerlesenKart != null && h.mevcutSeviye < 3)
            {
                agirlikliHavuz.Add(h.yerlesenKart);
            }
        }

        bool askerVerildi = false;
        if (garantiAsker)
        {
            for (int i = 0; i < eldekiKartSlotlari.Count; i++)
            {
                if (eldekiKartSlotlari[i] != null &&
                    eldekiKartSlotlari[i].gameObject.activeSelf &&
                    eldekiKartSlotlari[i].kartVerisi != null &&
                    eldekiKartSlotlari[i].kartVerisi.kartTuru == KartTuru.Asker)
                {
                    askerVerildi = true;
                    break;
                }
            }
        }

        for (int i = 0; i < eldekiKartSlotlari.Count; i++)
        {
            if (eldekiKartSlotlari[i] != null && !eldekiKartSlotlari[i].gameObject.activeSelf)
            {
                OyunKartVerisi yeniKart;
                if (garantiAsker && !askerVerildi && aktifKralDestesi.askerKartlari != null && aktifKralDestesi.askerKartlari.Count > 0)
                {
                    yeniKart = aktifKralDestesi.askerKartlari[Random.Range(0, aktifKralDestesi.askerKartlari.Count)];
                    askerVerildi = true;
                }
                else
                {
                    yeniKart = agirlikliHavuz[Random.Range(0, agirlikliHavuz.Count)];
                }

                eldekiKartSlotlari[i].gameObject.SetActive(true);
                eldekiKartSlotlari[i].KartiGorsellestir(yeniKart);
            }
        }
        AktifKartlariOrtala();
    }

    private void AktifKartlariOrtala()
    {
        List<SuruklenebilirBinaKarti> aktifler = new List<SuruklenebilirBinaKarti>();
        for (int i = 0; i < eldekiKartSlotlari.Count; i++)
        {
            if (eldekiKartSlotlari[i] != null && eldekiKartSlotlari[i].gameObject.activeSelf)
                aktifler.Add(eldekiKartSlotlari[i]);
        }

        int adet = aktifler.Count;
        float baslangicX = -((adet - 1) * kartlarArasiBosluk) * 0.5f;

        for (int i = 0; i < adet; i++)
        {
            float merkezdenUzaklik = i - ((adet - 1) * 0.5f);
            float yelpazeAcisi = -merkezdenUzaklik * 5.5f;
            float kavisY = -Mathf.Abs(merkezdenUzaklik) * 16f;

            Vector2 yuva = new Vector2(baslangicX + (i * kartlarArasiBosluk), altYKonumu + kavisY);
            aktifler[i].DesteYuvasinaGonder(yuva, yelpazeAcisi, i * 0.15f);
        }
    }

    private void AyBasiBufflariniUygula(IzgaraHucresi[] tumHucreler, List<AskerBirimi> dostOrdu)
    {
        for (int i = 0; i < tumHucreler.Length; i++)
        {
            IzgaraHucresi buffHucre = tumHucreler[i];
            if (buffHucre == null || buffHucre.yerlesenKart == null) continue;
            if (buffHucre.yerlesenKart.kartTuru != KartTuru.Buff) continue;

            OyunKartVerisi buffKart = buffHucre.yerlesenKart;
            int seviyeCarpani = Mathf.Max(1, buffHucre.mevcutSeviye);

            float hasarBuff = buffKart.ekstraHasarBonusu * seviyeCarpani;
            float hizBuff = buffKart.ekstraHizBonusu * seviyeCarpani;
            float canBuff = buffKart.ekstraCanBonusu * seviyeCarpani;

            for (int a = 0; a < dostOrdu.Count; a++)
            {
                AskerBirimi asker = dostOrdu[a];
                if (asker == null || asker.dusmanMi) continue;
                if (Vector2.Distance(buffHucre.transform.position, asker.transform.position) <= buffEtkiYaricapi)
                {
                    if (hasarBuff > 0f) asker.HasarBuffAl(hasarBuff);
                    if (hizBuff > 0f) asker.HizBuffAl(hizBuff);
                    if (canBuff > 0f) asker.CanBuffAl(canBuff);
                }
            }
        }
    }

    private IEnumerator AylikSavasRutini(bool sonSavasMi)
    {
        savasSuAnAktifMi = true;
        dizilimTamamlandiMi = false;
        anaBinaSaldiriyaUgradiMi = false;
        anaBinaAtisSayaci = 0f;

        IzgaraHucresi[] tumHucreler = FindObjectsByType<IzgaraHucresi>(FindObjectsSortMode.None);
        List<AskerBirimi> dostOrdu = new List<AskerBirimi>();
        foreach (var h in tumHucreler)
        {
            if (h.yerlesenKart != null && h.yerlesenKart.kartTuru == KartTuru.Asker)
                dostOrdu.AddRange(h.ManganinAskerleriniGetir());
        }

        AyBasiBufflariniUygula(tumHucreler, dostOrdu);

        int cepheGenisligi = 6;
        for (int i = 0; i < dostOrdu.Count; i++)
        {
            int saf = i / cepheGenisligi;
            int yanSira = i % cepheGenisligi;
            float yanOfset = yanSira - ((cepheGenisligi - 1) * 0.5f);

            float isoX = (yanOfset * 0.20f) - (saf * 0.25f);
            float isoY = (yanOfset * 0.10f) + (saf * 0.125f);
            Vector3 cephePos = new Vector3(dostCepheMerkezi.x + isoX, dostCepheMerkezi.y + isoY, 0f);
            dostOrdu[i].CepheyeDizil(cephePos);
        }

        List<AskerBirimi> dusmanlar = new List<AskerBirimi>();
        List<DusmanAskerProfili> uygunDusmanProfilleri = AyinDusmanProfilleriniGetir();
        bool profilKullan = (uygunDusmanProfilleri.Count > 0);

        if (profilKullan || dusmanAskerSpritelari.Count > 0)
        {
            int toplamDusman = sonSavasMi ? 24 : Mathf.RoundToInt(1.5f + (mevcutAy * 1.4f));

            List<DusmanAskerProfili> yakinProfiller = new List<DusmanAskerProfili>();
            List<DusmanAskerProfili> uzakProfiller = new List<DusmanAskerProfili>();
            Sprite birincilSprite = null;
            Sprite ikincilSprite = null;

            if (profilKullan)
            {
                for (int p = 0; p < uygunDusmanProfilleri.Count; p++)
                {
                    if (!uygunDusmanProfilleri[p].uzakciMenzilliMi)
                        yakinProfiller.Add(uygunDusmanProfilleri[p]);
                    else
                        uzakProfiller.Add(uygunDusmanProfilleri[p]);
                }

                if (yakinProfiller.Count == 0) yakinProfiller.AddRange(uygunDusmanProfilleri);
                if (uzakProfiller.Count == 0) uzakProfiller.AddRange(uygunDusmanProfilleri);
            }
            else
            {
                birincilSprite = dusmanAskerSpritelari[Random.Range(0, dusmanAskerSpritelari.Count)];
                ikincilSprite = dusmanAskerSpritelari[Random.Range(0, dusmanAskerSpritelari.Count)];
            }

            int yakinSayac = 0;
            int uzakSayac = 0;

            for (int i = 0; i < toplamDusman; i++)
            {
                bool uzakciMi = (mevcutAy >= 2 && i >= Mathf.CeilToInt(toplamDusman * 0.65f));

                int grupIndex = uzakciMi ? uzakSayac++ : yakinSayac++;
                int saf = grupIndex / cepheGenisligi;
                int yanSira = grupIndex % cepheGenisligi;
                float yanOfset = yanSira - ((cepheGenisligi - 1) * 0.5f);

                float safKaymasiX = uzakciMi ? (saf + 2) * 0.30f : saf * 0.25f;
                float safKaymasiY = uzakciMi ? -(saf + 2) * 0.15f : -saf * 0.125f;

                float isoX = (yanOfset * 0.20f) + safKaymasiX;
                float isoY = (yanOfset * 0.10f) + safKaymasiY;

                Vector3 baslangicPos = new Vector3(dusmanSpawnBaslangic.x + isoX, dusmanSpawnBaslangic.y + isoY, 0f);
                Vector3 hedefCephePos = new Vector3(dusmanCepheMerkezi.x + isoX, dusmanCepheMerkezi.y + isoY, 0f);

                GameObject dObj = new GameObject($"DusmanAsker_{i}");
                dObj.transform.position = baslangicPos;
                AskerBirimi dBirim = dObj.AddComponent<AskerBirimi>();

                if (profilKullan)
                {
                    List<DusmanAskerProfili> liste = uzakciMi ? uzakProfiller : yakinProfiller;
                    DusmanAskerProfili secilen = liste[grupIndex % liste.Count];
                    float dusmanCan = secilen.temelCan + (mevcutAy * 4.5f);
                    float dusmanHasar = secilen.temelHasar + (mevcutAy * 0.9f);

                    dBirim.Kur(
                        secilen.sprite,
                        ortakKarakterBoyutu,
                        dusman: true,
                        hp: dusmanCan,
                        dmg: dusmanHasar,
                        atkSpd: secilen.saldiriHizi,
                        menzilli: secilen.uzakciMenzilliMi,
                        menzil: secilen.saldiriMenzili,
                        ozelMermi: secilen.ozelMermiSprite,
                        mermiRenk: secilen.mermiRengi,
                        mermiOlcek: ortakMermiBoyutu
                    );
                }
                else
                {
                    Sprite secilenSprite = uzakciMi ? ikincilSprite : birincilSprite;
                    float dusmanCan = 16f + (mevcutAy * 4.5f);
                    float dusmanHasar = 4f + (mevcutAy * 0.9f);

                    dBirim.Kur(
                        secilenSprite,
                        ortakKarakterBoyutu,
                        dusman: true,
                        hp: dusmanCan,
                        dmg: dusmanHasar,
                        atkSpd: 0.95f,
                        menzilli: uzakciMi,
                        menzil: 2.9f,
                        mermiOlcek: ortakMermiBoyutu
                    );
                }

                dBirim.CepheyeDizil(hedefCephePos);
                dusmanlar.Add(dBirim);
            }
        }

        yield return new WaitForSeconds(savasOncesiDizilimBeklemesi);

        dizilimTamamlandiMi = true;
        SavasFaziYoneticisi.Instance?.DizilimiTamamla();

        foreach (var d in dostOrdu) if (d != null) d.SavasiBaslat();
        foreach (var e in dusmanlar) if (e != null) e.SavasiBaslat();

        float maksimumSure = 35f;
        float gecen = 0f;
        while (gecen < maksimumSure && !anaBinaSaldiriyaUgradiMi)
        {
            gecen += Time.deltaTime;
            bool dusmanKaldiMi = false;
            for (int i = 0; i < dusmanlar.Count; i++)
            {
                if (dusmanlar[i] != null)
                {
                    dusmanKaldiMi = true;
                    break;
                }
            }
            if (!dusmanKaldiMi) break;
            yield return null;
        }

        for (int i = 0; i < dusmanlar.Count; i++)
        {
            if (dusmanlar[i] != null) Destroy(dusmanlar[i].gameObject);
        }

        savasSuAnAktifMi = false;
        dizilimTamamlandiMi = false;

        if (kalanCan <= 0)
            yield break;

        foreach (var h in tumHucreler)
        {
            if (h.yerlesenKart != null && h.yerlesenKart.kartTuru == KartTuru.Asker)
                h.AskerMangasiniOlustur(h.mevcutSeviye * 4);
        }

        if (sonSavasMi)
        {
            OyunuBitir(kazandiMi: true);
            yield break;
        }

        mevcutAy++;
        UIGuncelle();

        if (mevcutAy == toplamAy)
        {
            yield return StartCoroutine(KirmiziFinalUyarisiRutini());
        }

        EliUceTamamlaVeHizala();
        kartOynamaKilidi = false;
    }

    private List<DusmanAskerProfili> AyinDusmanProfilleriniGetir()
    {
        List<DusmanAskerProfili> sonuc = new List<DusmanAskerProfili>();

        int secilenKralIdx = PlayerPrefs.GetInt("SecilenKralIndex", 0);
        int[] dusmanKrallar = new int[]
        {
            PlayerPrefs.GetInt("Dusman1Index", 1),
            PlayerPrefs.GetInt("Dusman2Index", 2),
            PlayerPrefs.GetInt("Dusman3Index", 3)
        };
        int aktifDusmanKralIdx = dusmanKrallar[(mevcutAy - 1) % dusmanKrallar.Length];

        // Eğer kralDesteleri içinde rakip kralın kendi deste profili tanımlıysa doğrudan onun asker kartlarını kullan
        if (kralDesteleri != null &&
            aktifDusmanKralIdx >= 0 &&
            aktifDusmanKralIdx < kralDesteleri.Count &&
            aktifDusmanKralIdx != secilenKralIdx &&
            kralDesteleri[aktifDusmanKralIdx] != null &&
            kralDesteleri[aktifDusmanKralIdx].askerKartlari != null &&
            kralDesteleri[aktifDusmanKralIdx].askerKartlari.Count > 0)
        {
            foreach (var kart in kralDesteleri[aktifDusmanKralIdx].askerKartlari)
            {
                if (kart == null) continue;
                Sprite spr = (kart.seviyeGorselleri != null && kart.seviyeGorselleri.Length > 0) ? kart.seviyeGorselleri[0] : null;
                if (spr == null) continue;

                sonuc.Add(new DusmanAskerProfili
                {
                    dusmanAdi = kart.kartAdi,
                    sprite = spr,
                    uzakciMenzilliMi = kart.menzilliMi,
                    saldiriMenzili = kart.menzilliMi ? Mathf.Max(2.8f, kart.saldiriMenzili) : 1.2f,
                    temelCan = 25f + kart.temelHasar * 2f,
                    temelHasar = kart.temelHasar,
                    saldiriHizi = kart.temelSaldiriHizi,
                    ozelMermiSprite = kart.ozelMermiSprite,
                    mermiRengi = kart.mermiRengi
                });
            }
            if (sonuc.Count > 0) return sonuc;
        }

        // Seçili kralın kendi asker spritelarını düşman havuzundan çıkar
        HashSet<Sprite> oyuncuAskerSpritelari = new HashSet<Sprite>();
        if (aktifKralDestesi != null && aktifKralDestesi.askerKartlari != null)
        {
            foreach (var kart in aktifKralDestesi.askerKartlari)
            {
                if (kart != null && kart.seviyeGorselleri != null)
                {
                    foreach (var s in kart.seviyeGorselleri)
                        if (s != null) oyuncuAskerSpritelari.Add(s);
                }
            }
        }

        List<DusmanAskerProfili> filtrelenmis = new List<DusmanAskerProfili>();
        if (dusmanProfilleri != null)
        {
            for (int i = 0; i < dusmanProfilleri.Count; i++)
            {
                var p = dusmanProfilleri[i];
                if (p != null && p.sprite != null && !oyuncuAskerSpritelari.Contains(p.sprite))
                    filtrelenmis.Add(p);
            }
        }

        if (filtrelenmis.Count == 0 && dusmanProfilleri != null)
            filtrelenmis.AddRange(dusmanProfilleri);

        // Her rakip kral için farklı bir alt grup döndür
        if (filtrelenmis.Count > 2)
        {
            int baslangic = ((aktifDusmanKralIdx - 1) * 2) % filtrelenmis.Count;
            if (baslangic < 0) baslangic = 0;
            for (int k = 0; k < 2; k++)
                sonuc.Add(filtrelenmis[(baslangic + k) % filtrelenmis.Count]);
            return sonuc;
        }

        return filtrelenmis;
    }

    public void AnaBinayaDusmanDegdi()
    {
        if (anaBinaSaldiriyaUgradiMi) return;
        anaBinaSaldiriyaUgradiMi = true;

        kalanCan = Mathf.Max(0, kalanCan - 1);
        UIGuncelle();

        if (kalanCan <= 0)
        {
            OyunuBitir(kazandiMi: false);
        }
    }

    private IEnumerator KirmiziFinalUyarisiRutini()
    {
        if (uyariVeSonucYazisi != null)
        {
            uyariVeSonucYazisi.gameObject.SetActive(true);
            uyariVeSonucYazisi.transform.SetAsLastSibling();
            uyariVeSonucYazisi.color = new Color(1f, 0.22f, 0.22f);
            uyariVeSonucYazisi.text = "SON TUR!\nTÜM KARTLARI OYNAYIN !!\n(BÜYÜK SAVAŞ YAKLAŞIYOR!)";
        }

        float gecen = 0f;
        float sure = 2.8f;
        while (gecen < sure)
        {
            gecen += Time.deltaTime;
            if (kirmiziAlarmPerdesi != null)
            {
                float nabiz = 0.14f + Mathf.Abs(Mathf.Sin(gecen * 5.5f)) * 0.22f;
                kirmiziAlarmPerdesi.color = new Color(0.90f, 0.04f, 0.04f, nabiz);
            }
            yield return null;
        }

        if (kirmiziAlarmPerdesi != null)
            kirmiziAlarmPerdesi.color = new Color(0.90f, 0.04f, 0.04f, 0.16f);
        if (uyariVeSonucYazisi != null)
            uyariVeSonucYazisi.gameObject.SetActive(false);
    }

    private void OyunuBitir(bool kazandiMi)
    {
        kartOynamaKilidi = true;
        savasSuAnAktifMi = false;
        dizilimTamamlandiMi = false;

        if (!kazandiMi && kirmiziAlarmPerdesi != null)
            kirmiziAlarmPerdesi.color = new Color(0.85f, 0.02f, 0.02f, 0.55f);

        if (uyariVeSonucYazisi != null)
        {
            uyariVeSonucYazisi.gameObject.SetActive(true);
            uyariVeSonucYazisi.transform.SetAsLastSibling();
            uyariVeSonucYazisi.color = kazandiMi ? new Color(1f, 0.85f, 0.25f) : Color.white;
            uyariVeSonucYazisi.text = kazandiMi
                ? "ZAFER!\nTÜM DÜŞMAN KRALLARI PÜSKÜRTTÜN!"
                : "KRALLIĞIN YOK EDİLDİ";
        }
        StartCoroutine(AnaMenuyeDonRutini());
    }

    private IEnumerator AnaMenuyeDonRutini()
    {
        yield return new WaitForSeconds(3.5f);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (SahneGecisYoneticisi.Instance != null)
            SahneGecisYoneticisi.Instance.SahneyeGec("AnaMenu");
        else
            SceneManager.LoadScene("AnaMenu");
    }

    private void TumFontlariPixelifyYap()
    {
        if (pixelifyFont == null) return;

        TextMeshProUGUI[] tumTMPYazilari = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include);
        foreach (var yazi in tumTMPYazilari)
        {
            yazi.font = pixelifyFont;
        }

        IzgaraHucresi[] tumHucreler = FindObjectsByType<IzgaraHucresi>(FindObjectsInactive.Include);
        foreach (var hucre in tumHucreler)
        {
            hucre.SeviyeFontuAyarla(pixelifyFont);
        }
    }

    private void UIGuncelle()
    {
        for (int i = 0; i < solUstKalpIkonlari.Count; i++)
        {
            if (solUstKalpIkonlari[i] != null)
            {
                solUstKalpIkonlari[i].sprite = (i < kalanCan) ? doluPikselKalpSprite : bosPikselKalpSprite;
            }
        }

        if (ayGostergeYazisi != null)
            ayGostergeYazisi.text = $"AY {mevcutAy} / {toplamAy}";
    }
}