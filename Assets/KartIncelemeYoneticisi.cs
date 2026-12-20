using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

public class KartIncelemeYoneticisi : MonoBehaviour, IPointerClickHandler
{
    public static KartIncelemeYoneticisi Instance { get; private set; }
    public static bool IncelemeAcikMi => Instance != null && Instance.panelObj != null && Instance.panelObj.activeSelf;

    private Canvas overlayCanvas;
    private GameObject panelObj;
    private RectTransform kartCercesiRect;
    private Image kartGorselImage;
    private TextMeshProUGUI baslikYazisi;
    private TextMeshProUGUI detayYazisi;
    private TextMeshProUGUI kapatIpucuYazisi;
    private TMP_FontAsset pixelifyFont;

    private float acilisZamani = 0f;
    private bool aciliyorMu = false;

    private static KartIncelemeYoneticisi GetOrCreate()
    {
        if (Instance != null) return Instance;

        GameObject obj = new GameObject("KartIncelemeYoneticisi");
        Instance = obj.AddComponent<KartIncelemeYoneticisi>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        PixelifyFontuBul();
        ArayuzuOlustur();
        panelObj.SetActive(false);
    }

    void Update()
    {
        if (panelObj == null || !panelObj.activeSelf) return;

        if (aciliyorMu && kartCercesiRect != null)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - acilisZamani) / 0.14f);
            float egrilik = 1f - Mathf.Pow(1f - t, 3f);
            float olcek = Mathf.Lerp(0.78f, 1f, egrilik);
            kartCercesiRect.localScale = new Vector3(olcek, olcek, 1f);
            if (t >= 1f) aciliyorMu = false;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Kapat();
        }
    }

    private void PixelifyFontuBul()
    {
        if (pixelifyFont != null) return;

        OyunDesteYoneticisi deste = FindFirstObjectByType<OyunDesteYoneticisi>();
        if (deste != null && deste.pixelifyFont != null)
        {
            pixelifyFont = deste.pixelifyFont;
            return;
        }

        TMP_FontAsset[] yukluFontlar = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        for (int i = 0; i < yukluFontlar.Length; i++)
        {
            if (yukluFontlar[i] != null && yukluFontlar[i].name.ToLower().Contains("pixelify"))
            {
                pixelifyFont = yukluFontlar[i];
                break;
            }
        }
    }

    private void ArayuzuOlustur()
    {
        GameObject canvasObj = new GameObject("KartIncelemeCanvas");
        canvasObj.transform.SetParent(transform, false);

        overlayCanvas = canvasObj.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 450;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        panelObj = new GameObject("IncelemeArkaPlan");
        panelObj.transform.SetParent(canvasObj.transform, false);

        RectTransform panelRect = panelObj.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image arkaPlanImg = panelObj.AddComponent<Image>();
        arkaPlanImg.color = new Color(0.03f, 0.03f, 0.07f, 0.78f);
        arkaPlanImg.raycastTarget = true;

        // Tıklayınca kapatma için event yönlendirme
        KartIncelemeTiklamaYakala yakalayici = panelObj.AddComponent<KartIncelemeTiklamaYakala>();
        yakalayici.yonetici = this;

        // Ortadaki büyütülmüş kart konteyneri
        GameObject cerceveObj = new GameObject("BuyutulmusKart");
        cerceveObj.transform.SetParent(panelObj.transform, false);
        kartCercesiRect = cerceveObj.AddComponent<RectTransform>();
        kartCercesiRect.anchorMin = new Vector2(0.5f, 0.5f);
        kartCercesiRect.anchorMax = new Vector2(0.5f, 0.5f);
        kartCercesiRect.pivot = new Vector2(0.5f, 0.5f);
        kartCercesiRect.anchoredPosition = new Vector2(0f, 35f);
        kartCercesiRect.sizeDelta = new Vector2(520f, 750f);

        kartGorselImage = cerceveObj.AddComponent<Image>();
        kartGorselImage.preserveAspect = true;
        kartGorselImage.raycastTarget = false;

        // Alt bilgi kutusu
        GameObject bilgiKutu = new GameObject("KartBilgiKutusu");
        bilgiKutu.transform.SetParent(panelObj.transform, false);
        RectTransform bRect = bilgiKutu.AddComponent<RectTransform>();
        bRect.anchorMin = new Vector2(0.5f, 0.5f);
        bRect.anchorMax = new Vector2(0.5f, 0.5f);
        bRect.pivot = new Vector2(0.5f, 0.5f);
        bRect.anchoredPosition = new Vector2(0f, -415f);
        bRect.sizeDelta = new Vector2(780f, 120f);

        Image bBg = bilgiKutu.AddComponent<Image>();
        bBg.color = new Color(0.08f, 0.08f, 0.13f, 0.90f);
        bBg.raycastTarget = false;

        Outline bOut = bilgiKutu.AddComponent<Outline>();
        bOut.effectColor = new Color(0.95f, 0.78f, 0.30f, 0.85f);
        bOut.effectDistance = new Vector2(2f, -2f);

        baslikYazisi = YaziOlustur(bilgiKutu.transform, "KartBaslik", new Vector2(0f, 28f), new Vector2(740f, 40f), 30f, new Color(1f, 0.90f, 0.50f));
        detayYazisi = YaziOlustur(bilgiKutu.transform, "KartDetay", new Vector2(0f, -18f), new Vector2(740f, 54f), 22f, Color.white);
        kapatIpucuYazisi = YaziOlustur(panelObj.transform, "KapatIpucu", new Vector2(0f, -498f), new Vector2(600f, 34f), 20f, new Color(0.8f, 0.8f, 0.85f, 0.75f));
        kapatIpucuYazisi.text = "Kapatmak için herhangi bir yere tıkla veya ESC";
    }

    private TextMeshProUGUI YaziOlustur(Transform ebeveyn, string ad, Vector2 konum, Vector2 boyut, float fontSize, Color renk)
    {
        GameObject obj = new GameObject(ad);
        obj.transform.SetParent(ebeveyn, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = boyut;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = fontSize;
        tmp.color = renk;
        tmp.raycastTarget = false;
        if (pixelifyFont != null) tmp.font = pixelifyFont;
        return tmp;
    }

    public static void Goster(OyunKartVerisi veri, Sprite yedekSprite = null)
    {
        if (veri == null) return;
        KartIncelemeYoneticisi y = GetOrCreate();

        Sprite gorsel = veri.kartUIResmi != null ? veri.kartUIResmi : yedekSprite;
        string baslik = string.IsNullOrWhiteSpace(veri.kartAdi) ? veri.name : veri.kartAdi;
        string detay = VeriOzetiOlustur(veri, seviye: 1, ozelHasar: veri.temelHasar, ozelHiz: veri.temelSaldiriHizi, ozelMermi: veri.temelFirlatilabilirVeyaBirimSayisi);

        y.Ac(gorsel, baslik, detay);
    }

    public static void GosterHucre(IzgaraHucresi hucre)
    {
        if (hucre == null || hucre.yerlesenKart == null) return;
        KartIncelemeYoneticisi y = GetOrCreate();

        OyunKartVerisi veri = hucre.yerlesenKart;
        Sprite gorsel = veri.kartUIResmi;
        string baslik = $"{(string.IsNullOrWhiteSpace(veri.kartAdi) ? veri.name : veri.kartAdi)}  (Sv.{hucre.mevcutSeviye})";
        string detay = VeriOzetiOlustur(veri, hucre.mevcutSeviye, hucre.guncelHasar, hucre.guncelSaldiriHizi, hucre.guncelMermiSayisi);

        y.Ac(gorsel, baslik, detay);
    }

    public static void GosterGorsel(Sprite gorsel, string baslik, string detay)
    {
        if (gorsel == null) return;
        KartIncelemeYoneticisi y = GetOrCreate();
        y.Ac(gorsel, baslik, detay);
    }

    private static string VeriOzetiOlustur(OyunKartVerisi veri, int seviye, float ozelHasar, float ozelHiz, int ozelMermi)
    {
        if (veri.kartTuru == KartTuru.Buff)
        {
            return $"Tür: Buff  |  +{veri.ekstraHasarBonusu:0.#} Hasar  |  +{veri.ekstraHizBonusu:0.##} Hız  |  +{veri.ekstraCanBonusu:0.#} Can";
        }

        if (veri.kartTuru == KartTuru.Asker)
        {
            string menzilTip = veri.menzilliMi ? $"Menzilli ({veri.saldiriMenzili:0.0})" : "Yakın Dövüş";
            return $"Tür: Asker ({menzilTip})  |  Hasar: {ozelHasar:0.#}  |  Hız: {ozelHiz:0.##}  |  Birim: {seviye * 4}";
        }

        if (veri.kartTuru == KartTuru.AnaBina)
        {
            return $"Tür: Ana Bina  |  Yıldırım Hasarı: {ozelHasar:0.#}";
        }

        return $"Tür: Kule/Bina  |  Hasar: {ozelHasar:0.#}  |  Saldırı Hızı: {ozelHiz:0.##}  |  Hedef: {Mathf.Max(1, ozelMermi)}";
    }

    private void Ac(Sprite gorsel, string baslik, string detay)
    {
        PixelifyFontuBul();
        if (pixelifyFont != null)
        {
            if (baslikYazisi != null) baslikYazisi.font = pixelifyFont;
            if (detayYazisi != null) detayYazisi.font = pixelifyFont;
            if (kapatIpucuYazisi != null) kapatIpucuYazisi.font = pixelifyFont;
        }

        if (kartGorselImage != null)
        {
            kartGorselImage.sprite = gorsel;
            kartGorselImage.enabled = (gorsel != null);
        }

        if (baslikYazisi != null) baslikYazisi.text = baslik;
        if (detayYazisi != null) detayYazisi.text = detay;

        panelObj.SetActive(true);
        overlayCanvas.transform.SetAsLastSibling();
        acilisZamani = Time.unscaledTime;
        aciliyorMu = true;
    }

    public static void Kapat()
    {
        if (Instance != null && Instance.panelObj != null)
            Instance.panelObj.SetActive(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Kapat();
    }
}

public class KartIncelemeTiklamaYakala : MonoBehaviour, IPointerClickHandler
{
    public KartIncelemeYoneticisi yonetici;

    public void OnPointerClick(PointerEventData eventData)
    {
        KartIncelemeYoneticisi.Kapat();
    }
}
