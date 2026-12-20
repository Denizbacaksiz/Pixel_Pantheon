using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;

public class OyunArayuzVeDuraklatma : MonoBehaviour
{
    public static OyunArayuzVeDuraklatma Instance { get; private set; }

    [Header("Font ve Sahne Ayarları")]
    public TMP_FontAsset pixelifyFont;
    public string anaMenuSahneAdi = "AnaMenu";
    public string karakterSecimSahneAdi = "KarakterSecim";
    public string oyunSahneAdi = "SampleScene 1";

    [Header("Ana Menü Seçenekler Buton Konumu (Sabit)")]
    public Vector2 secenekButonKonumu = new Vector2(41.44495f, -279.37f);
    public Vector2 secenekButonBoyutu = new Vector2(393.8525f, 112.6508f);

    [Header("Ana Menüdeki Mevcut Seçenekler Paneli (Varsa Buraya Sürükle)")]
    public GameObject mevcutSeceneklerPaneli;

    [Header("Gerçek Blur ve Karartma Ayarları")]
    [Range(2, 16)] public int blurKucultmeOrani = 6;
    [Range(0f, 1f)] public float blurKarartmaYogunlugu = 0.45f;

    private Canvas hedefCanvas;
    private GameObject escDuraklatmaPerdesi;
    private RawImage gercekBlurRawImage;
    private Texture2D yakalananBlurDoku;

    private GameObject duraklatmaIcerik;
    private GameObject escSeceneklerIcerik;

    private Slider menuSesSlider;
    private Slider oyunSesSlider;
    private TextMeshProUGUI menuSesYuzdeText;
    private TextMeshProUGUI oyunSesYuzdeText;

    private bool oyunDuraklatildiMi = false;
    private bool blurHazirlaniyorMu = false;
    private bool anaMenudeMiyiz = false;
    private bool savasSahnesindeMiyiz = false;
    private bool sahneGecisiBasladiMi = false;
    private List<GameObject> gizlenenAnaMenuElemanlari = new List<GameObject>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OtomatikBaslat()
    {
        if (Instance == null && FindFirstObjectByType<OyunArayuzVeDuraklatma>() == null)
        {
            GameObject otoObj = new GameObject("OyunArayuzVeDuraklatma_Kalici");
            otoObj.AddComponent<OyunArayuzVeDuraklatma>();
        }
    }

    void Awake()
    {
        if (GetComponent<RectTransform>() != null || GetComponent<Button>() != null)
        {
            if (Instance == null)
            {
                GameObject kaliciObj = new GameObject("OyunArayuzVeDuraklatma_Kalici");
                OyunArayuzVeDuraklatma kopya = kaliciObj.AddComponent<OyunArayuzVeDuraklatma>();
                kopya.KopyalaAyarlar(this);
            }
            Destroy(this);
            return;
        }

        if (transform.parent != null)
            transform.SetParent(null);

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        PixelifyFontuOtomatikBul();
    }

    private void KopyalaAyarlar(OyunArayuzVeDuraklatma kaynak)
    {
        if (kaynak == null) return;
        if (kaynak.pixelifyFont != null) pixelifyFont = kaynak.pixelifyFont;
        anaMenuSahneAdi = kaynak.anaMenuSahneAdi;
        karakterSecimSahneAdi = kaynak.karakterSecimSahneAdi;
        oyunSahneAdi = kaynak.oyunSahneAdi;
        secenekButonKonumu = kaynak.secenekButonKonumu;
        secenekButonBoyutu = kaynak.secenekButonBoyutu;
        blurKucultmeOrani = kaynak.blurKucultmeOrani;
        blurKarartmaYogunlugu = kaynak.blurKarartmaYogunlugu;
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += SahneYuklendiginde;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= SahneYuklendiginde;
    }

    void Start()
    {
        StartCoroutine(GecikmeliSahneHazirla(SceneManager.GetActiveScene()));
    }

    private void SahneYuklendiginde(Scene sahne, LoadSceneMode mode)
    {
        StopAllCoroutines();
        StartCoroutine(GecikmeliSahneHazirla(sahne));
    }

    private IEnumerator GecikmeliSahneHazirla(Scene sahne)
    {
        SahneyeGoreHazirla(sahne);
        yield return null;
        yield return new WaitForEndOfFrame();

        if (anaMenudeMiyiz)
        {
            DontDestroyAltindakiSecenekleriKurtar();
            AnaMenuButonlariniHazirla();
        }
    }

    private void SahneyeGoreHazirla(Scene sahne)
    {
        Time.timeScale = 1f;
        oyunDuraklatildiMi = false;
        blurHazirlaniyorMu = false;
        sahneGecisiBasladiMi = false;

        escDuraklatmaPerdesi = null;
        duraklatmaIcerik = null;
        escSeceneklerIcerik = null;
        mevcutSeceneklerPaneli = null;
        hedefCanvas = null;
        gizlenenAnaMenuElemanlari.Clear();

        PixelifyFontuOtomatikBul();

        string aktifSahne = sahne.name.ToLower();
        anaMenudeMiyiz = aktifSahne.Contains("anamenu") || aktifSahne.Contains("menu");
        bool karakterSecimMi = aktifSahne.Contains("karakter") || aktifSahne.Contains("secim");
        bool dusmanTanitimMi = aktifSahne.Contains("dusman");
        savasSahnesindeMiyiz = !anaMenudeMiyiz && !karakterSecimMi && !dusmanTanitimMi;

        if (anaMenudeMiyiz)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            EventSystemKontrolEt();
            DontDestroyAltindakiSecenekleriKurtar();
            AnaMenuSeceneklerPaneliniHazirlaVeGizle();
            AnaMenuButonlariniHazirla();
        }
        else if (savasSahnesindeMiyiz)
        {
            EventSystemKontrolEt();
            OyunIciEscUIKur();
        }
    }

    private void SecenekRectSabitle(GameObject obj, Vector2 boyutFallback)
    {
        if (obj == null) return;
        RectTransform rt = obj.GetComponent<RectTransform>();
        if (rt == null) return;

        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = secenekButonKonumu;
        rt.sizeDelta = secenekButonBoyutu.sqrMagnitude > 1f ? secenekButonBoyutu : boyutFallback;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    private Canvas SahneCanvasiniBul(Scene hedefSahne)
    {
        Canvas[] canvaslar = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        for (int i = 0; i < canvaslar.Length; i++)
        {
            if (canvaslar[i] != null &&
                canvaslar[i].gameObject.scene == hedefSahne &&
                canvaslar[i].gameObject.name != "EscOtomatikCanvas")
            {
                return canvaslar[i];
            }
        }
        return null;
    }

    private void DontDestroyAltindakiSecenekleriKurtar()
    {
        if (hedefCanvas == null)
            hedefCanvas = SahneCanvasiniBul(SceneManager.GetActiveScene());
        if (hedefCanvas == null) return;

        Transform hedefPanel = hedefCanvas.transform.Find("AnaButonlarPanel");
        if (hedefPanel == null)
            hedefPanel = hedefCanvas.transform;

        GameObject[] tumObjeler = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < tumObjeler.Length; i++)
        {
            GameObject obj = tumObjeler[i];
            if (obj == null || obj.scene.name != "DontDestroyOnLoad") continue;

            string ad = obj.name.ToLower();
            if ((ad.Contains("secenek") || ad.Contains("seçenek")) && obj.GetComponent<RectTransform>() != null && obj.GetComponent<Button>() != null)
            {
                obj.transform.SetParent(hedefPanel, false);
                SecenekRectSabitle(obj, new Vector2(393.8525f, 112.6508f));
                obj.SetActive(true);
            }
        }
    }

    void Update()
    {
        bool escBasildi = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);
        if (!escBasildi) return;

        if (anaMenudeMiyiz)
        {
            if (mevcutSeceneklerPaneli != null && mevcutSeceneklerPaneli.activeSelf)
                AnaMenuSeceneklerdenGeriDon(mevcutSeceneklerPaneli);
            return;
        }

        if (!savasSahnesindeMiyiz || blurHazirlaniyorMu) return;

        if (oyunDuraklatildiMi)
        {
            if (escSeceneklerIcerik != null && escSeceneklerIcerik.activeSelf)
            {
                escSeceneklerIcerik.SetActive(false);
                if (duraklatmaIcerik != null) duraklatmaIcerik.SetActive(true);
            }
            else
            {
                OyunaDevamEt();
            }
        }
        else
        {
            StartCoroutine(BlurluDuraklatmaRutini());
        }
    }

    private void EventSystemKontrolEt()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        Canvas[] tumCanvaslar = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        for (int i = 0; i < tumCanvaslar.Length; i++)
        {
            if (tumCanvaslar[i] != null && tumCanvaslar[i].GetComponent<GraphicRaycaster>() == null)
                tumCanvaslar[i].gameObject.AddComponent<GraphicRaycaster>();
        }
    }

    private void PixelifyFontuOtomatikBul()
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

    private void AnaMenuButonlariniHazirla()
    {
        if (hedefCanvas == null)
            hedefCanvas = SahneCanvasiniBul(SceneManager.GetActiveScene());

        Button[] butonlar = FindObjectsByType<Button>(FindObjectsInactive.Include);
        RectTransform baslaRect = null;
        float ornekFontBoyutu = 36f;
        List<Button> bulunanSecenekButonlari = new List<Button>();

        for (int i = 0; i < butonlar.Length; i++)
        {
            Button btn = butonlar[i];
            if (btn == null) continue;

            if (mevcutSeceneklerPaneli != null && btn.transform.IsChildOf(mevcutSeceneklerPaneli.transform))
                continue;

            if (btn.gameObject.name == "SeceneklerButonu_Garanti")
                continue;

            btn.interactable = true;

            string objAdi = btn.gameObject.name.ToLower();
            TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            string yazi = tmp != null ? tmp.text.ToLower() : "";

            if (objAdi.Contains("secenek") || objAdi.Contains("seçenek") || objAdi.Contains("option") ||
                yazi.Contains("secenek") || yazi.Contains("seçenek") || yazi.Contains("option"))
            {
                bulunanSecenekButonlari.Add(btn);
            }
            else if (objAdi.Contains("basla") || objAdi.Contains("başla") || objAdi.Contains("play") || objAdi.Contains("oyna") ||
                     yazi.Contains("basla") || yazi.Contains("başla") || yazi.Contains("play") || yazi.Contains("oyna"))
            {
                baslaRect = btn.GetComponent<RectTransform>();
                if (tmp != null) ornekFontBoyutu = tmp.fontSize;

                btn.onClick.RemoveListener(OyunaBaslaYedek);
                btn.onClick.AddListener(OyunaBaslaYedek);
            }
        }

        Transform hedefPanel = hedefCanvas != null ? hedefCanvas.transform.Find("AnaButonlarPanel") : null;
        if (hedefPanel == null && hedefCanvas != null) hedefPanel = hedefCanvas.transform;

        for (int i = 0; i < bulunanSecenekButonlari.Count; i++)
        {
            Button btn = bulunanSecenekButonlari[i];
            Transform t = btn.transform;
            while (t != null && (hedefCanvas == null || t != hedefCanvas.transform))
            {
                t.gameObject.SetActive(true);
                t = t.parent;
            }

            if (hedefPanel != null && btn.transform.parent != hedefPanel)
                btn.transform.SetParent(hedefPanel, false);

            SecenekRectSabitle(btn.gameObject, baslaRect != null ? baslaRect.sizeDelta : new Vector2(393.8525f, 112.6508f));

            TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                tmp.gameObject.SetActive(true);
                if (pixelifyFont != null) tmp.font = pixelifyFont;
            }

            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener(SeceneklerMenusuAc);
        }

        if (bulunanSecenekButonlari.Count == 0 && hedefPanel != null)
        {
            Transform eskiOto = hedefPanel.Find("SeceneklerButonu_Garanti");
            if (eskiOto != null) Destroy(eskiOto.gameObject);

            GameObject yeniBtnObj = new GameObject("SeceneklerButonu_Garanti");
            yeniBtnObj.transform.SetParent(hedefPanel, false);

            SecenekRectSabitle(yeniBtnObj, baslaRect != null ? baslaRect.sizeDelta : new Vector2(393.8525f, 112.6508f));

            Image hitImg = yeniBtnObj.AddComponent<Image>();
            hitImg.color = new Color(0f, 0f, 0f, 0.001f);

            Button yeniBtn = yeniBtnObj.AddComponent<Button>();
            yeniBtn.onClick.AddListener(SeceneklerMenusuAc);

            TextMeshProUGUI yeniTmp = YaziOlustur(yeniBtnObj.transform, "Seçenekler", Vector2.zero, ornekFontBoyutu, Color.white);
            yeniTmp.raycastTarget = false;
        }
    }

    private void OyunaBaslaYedek()
    {
        if (sahneGecisiBasladiMi) return;
        StartCoroutine(OyunaBaslaGecikmeliKontrol());
    }

    private IEnumerator OyunaBaslaGecikmeliKontrol()
    {
        sahneGecisiBasladiMi = true;
        Time.timeScale = 1f;
        string baslangicSahnesi = SceneManager.GetActiveScene().name;

        yield return new WaitForSecondsRealtime(0.25f);

        if (SceneManager.GetActiveScene().name == baslangicSahnesi)
        {
            if (!string.IsNullOrEmpty(karakterSecimSahneAdi) && Application.CanStreamedLevelBeLoaded(karakterSecimSahneAdi))
            {
                SceneManager.LoadScene(karakterSecimSahneAdi);
                yield break;
            }

            if (!string.IsNullOrEmpty(oyunSahneAdi) && Application.CanStreamedLevelBeLoaded(oyunSahneAdi))
            {
                SceneManager.LoadScene(oyunSahneAdi);
                yield break;
            }

            if (SceneManager.sceneCountInBuildSettings > 1)
            {
                SceneManager.LoadScene(1);
                yield break;
            }

            sahneGecisiBasladiMi = false;
        }
    }

    private void AnaMenuSeceneklerPaneliniHazirlaVeGizle()
    {
        hedefCanvas = SahneCanvasiniBul(SceneManager.GetActiveScene());
        if (hedefCanvas == null) return;

        Transform eskiPanel = hedefCanvas.transform.Find("SeceneklerBordoPanel");
        if (eskiPanel != null)
        {
            mevcutSeceneklerPaneli = eskiPanel.gameObject;
        }
        else
        {
            GameObject yeniBordoPanel = new GameObject("SeceneklerBordoPanel");
            yeniBordoPanel.transform.SetParent(hedefCanvas.transform, false);
            yeniBordoPanel.transform.SetAsLastSibling();

            RectTransform rect = yeniBordoPanel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image bg = yeniBordoPanel.AddComponent<Image>();
            bg.color = new Color(0.47f, 0.14f, 0.14f, 1f);

            mevcutSeceneklerPaneli = yeniBordoPanel;
        }

        if (mevcutSeceneklerPaneli.transform.Find("PikselSesVeGeriKonteyner") == null)
        {
            SecenekIceriginiOlustur(mevcutSeceneklerPaneli.transform, geriButonuKapatmaHedefi: mevcutSeceneklerPaneli);
        }

        mevcutSeceneklerPaneli.SetActive(false);
    }

    public void SeceneklerMenusuAc()
    {
        PixelifyFontuOtomatikBul();

        if (mevcutSeceneklerPaneli == null)
            AnaMenuSeceneklerPaneliniHazirlaVeGizle();

        gizlenenAnaMenuElemanlari.Clear();
        if (hedefCanvas != null)
        {
            for (int i = 0; i < hedefCanvas.transform.childCount; i++)
            {
                GameObject cocuk = hedefCanvas.transform.GetChild(i).gameObject;
                if (cocuk != mevcutSeceneklerPaneli && cocuk.activeSelf)
                {
                    cocuk.SetActive(false);
                    gizlenenAnaMenuElemanlari.Add(cocuk);
                }
            }
        }

        if (mevcutSeceneklerPaneli != null)
        {
            mevcutSeceneklerPaneli.SetActive(true);
            mevcutSeceneklerPaneli.transform.SetAsLastSibling();
            SliderDegerleriniGuncelle();
        }
    }

    public void AnaMenuSeceneklerdenGeriDon(GameObject kapatilacakPanel)
    {
        if (kapatilacakPanel != null)
            kapatilacakPanel.SetActive(false);

        bool enAzBirElemanAcildiMi = false;
        for (int i = 0; i < gizlenenAnaMenuElemanlari.Count; i++)
        {
            if (gizlenenAnaMenuElemanlari[i] != null)
            {
                gizlenenAnaMenuElemanlari[i].SetActive(true);
                enAzBirElemanAcildiMi = true;
            }
        }
        gizlenenAnaMenuElemanlari.Clear();

        if (!enAzBirElemanAcildiMi)
            AnaMenuyeCik();
    }

    private void SecenekIceriginiOlustur(Transform ebeveynPanel, GameObject geriButonuKapatmaHedefi)
    {
        GameObject konteyner = new GameObject("PikselSesVeGeriKonteyner");
        konteyner.transform.SetParent(ebeveynPanel, false);
        konteyner.transform.SetAsLastSibling();

        RectTransform kRect = konteyner.AddComponent<RectTransform>();
        kRect.anchorMin = Vector2.zero;
        kRect.anchorMax = Vector2.one;
        kRect.offsetMin = Vector2.zero;
        kRect.offsetMax = Vector2.zero;

        YaziOlustur(konteyner.transform, "SEÇENEKLER", new Vector2(0f, 225f), 42f, new Color(1f, 0.90f, 0.55f));

        YaziOlustur(konteyner.transform, "MÜZİK SESİ (MENÜ & OYUN)", new Vector2(-95f, 110f), 26f, Color.white);
        menuSesYuzdeText = YaziOlustur(konteyner.transform, "%70", new Vector2(215f, 110f), 26f, new Color(1f, 0.88f, 0.45f));

        PikselKareButonOlustur(konteyner.transform, "-", new Vector2(-262f, 52f), () =>
        {
            float yeni = Mathf.Clamp01((menuSesSlider != null ? menuSesSlider.value : 0.7f) - 0.1f);
            MenuSesDegisti(yeni);
            if (menuSesSlider != null) menuSesSlider.SetValueWithoutNotify(yeni);
        });

        menuSesSlider = SliderOlustur(konteyner.transform, new Vector2(0f, 52f), MenuSesDegisti);

        PikselKareButonOlustur(konteyner.transform, "+", new Vector2(262f, 52f), () =>
        {
            float yeni = Mathf.Clamp01((menuSesSlider != null ? menuSesSlider.value : 0.7f) + 0.1f);
            MenuSesDegisti(yeni);
            if (menuSesSlider != null) menuSesSlider.SetValueWithoutNotify(yeni);
        });

        YaziOlustur(konteyner.transform, "EFEKT SESİ (SFX)", new Vector2(-95f, -35f), 26f, Color.white);
        oyunSesYuzdeText = YaziOlustur(konteyner.transform, "%80", new Vector2(215f, -35f), 26f, new Color(1f, 0.88f, 0.45f));

        PikselKareButonOlustur(konteyner.transform, "-", new Vector2(-262f, -93f), () =>
        {
            float yeni = Mathf.Clamp01((oyunSesSlider != null ? oyunSesSlider.value : 0.8f) - 0.1f);
            OyunSesDegisti(yeni);
            if (oyunSesSlider != null) oyunSesSlider.SetValueWithoutNotify(yeni);
        });

        oyunSesSlider = SliderOlustur(konteyner.transform, new Vector2(0f, -93f), OyunSesDegisti);

        PikselKareButonOlustur(konteyner.transform, "+", new Vector2(262f, -93f), () =>
        {
            float yeni = Mathf.Clamp01((oyunSesSlider != null ? oyunSesSlider.value : 0.8f) + 0.1f);
            OyunSesDegisti(yeni);
            if (oyunSesSlider != null) oyunSesSlider.SetValueWithoutNotify(yeni);
        });

        ButonOlustur(konteyner.transform, "< GERİ DÖN", new Vector2(0f, -210f), new Vector2(320f, 64f), new Color(0.18f, 0.12f, 0.14f), () =>
        {
            if (anaMenudeMiyiz)
            {
                AnaMenuSeceneklerdenGeriDon(geriButonuKapatmaHedefi);
            }
            else
            {
                if (escSeceneklerIcerik != null) escSeceneklerIcerik.SetActive(false);
                if (duraklatmaIcerik != null) duraklatmaIcerik.SetActive(true);
            }
        });

        SliderDegerleriniGuncelle();
    }

    private void MenuSesDegisti(float val)
    {
        if (SesYoneticisi.Instance != null) SesYoneticisi.Instance.MenuSesiniAyarla(val);
        else PlayerPrefs.SetFloat("Ayar_MenuSesi", val);
        if (menuSesYuzdeText != null) menuSesYuzdeText.text = $"%{Mathf.RoundToInt(val * 100f)}";
    }

    private void OyunSesDegisti(float val)
    {
        if (SesYoneticisi.Instance != null) SesYoneticisi.Instance.OyunSesiniAyarla(val);
        else PlayerPrefs.SetFloat("Ayar_OyunSesi", val);
        if (oyunSesYuzdeText != null) oyunSesYuzdeText.text = $"%{Mathf.RoundToInt(val * 100f)}";
    }

    private void SliderDegerleriniGuncelle()
    {
        float menuVal = SesYoneticisi.Instance != null ? SesYoneticisi.Instance.menuMuzikSesi : PlayerPrefs.GetFloat("Ayar_MenuSesi", 0.7f);
        float oyunVal = SesYoneticisi.Instance != null ? SesYoneticisi.Instance.oyunSesi : PlayerPrefs.GetFloat("Ayar_OyunSesi", 0.8f);

        if (menuSesSlider != null) menuSesSlider.SetValueWithoutNotify(menuVal);
        if (oyunSesSlider != null) oyunSesSlider.SetValueWithoutNotify(oyunVal);
        if (menuSesYuzdeText != null) menuSesYuzdeText.text = $"%{Mathf.RoundToInt(menuVal * 100f)}";
        if (oyunSesYuzdeText != null) oyunSesYuzdeText.text = $"%{Mathf.RoundToInt(oyunVal * 100f)}";
    }

    private void OyunIciEscUIKur()
    {
        GameObject eskiEscCanvas = GameObject.Find("EscOtomatikCanvas");
        if (eskiEscCanvas != null) Destroy(eskiEscCanvas);

        GameObject canvasObj = new GameObject("EscOtomatikCanvas");
        hedefCanvas = canvasObj.AddComponent<Canvas>();
        hedefCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hedefCanvas.sortingOrder = 500;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        canvasObj.AddComponent<GraphicRaycaster>();

        escDuraklatmaPerdesi = new GameObject("EscDuraklatmaBlurPerdesi");
        escDuraklatmaPerdesi.transform.SetParent(hedefCanvas.transform, false);
        escDuraklatmaPerdesi.transform.SetAsLastSibling();

        RectTransform panelRect = escDuraklatmaPerdesi.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        GameObject blurGorselObj = new GameObject("GercekBlurArkaPlan");
        blurGorselObj.transform.SetParent(escDuraklatmaPerdesi.transform, false);
        RectTransform bgRect = blurGorselObj.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        gercekBlurRawImage = blurGorselObj.AddComponent<RawImage>();
        gercekBlurRawImage.color = Color.white;

        GameObject karartmaObj = new GameObject("BlurKarartmaTon");
        karartmaObj.transform.SetParent(escDuraklatmaPerdesi.transform, false);
        RectTransform kTonRect = karartmaObj.AddComponent<RectTransform>();
        kTonRect.anchorMin = Vector2.zero;
        kTonRect.anchorMax = Vector2.one;
        kTonRect.offsetMin = Vector2.zero;
        kTonRect.offsetMax = Vector2.zero;
        Image karartmaImg = karartmaObj.AddComponent<Image>();
        karartmaImg.color = new Color(0.05f, 0.06f, 0.10f, blurKarartmaYogunlugu);

        GameObject kutu = new GameObject("EscOrtaKutu");
        kutu.transform.SetParent(escDuraklatmaPerdesi.transform, false);
        RectTransform kutuRect = kutu.AddComponent<RectTransform>();
        kutuRect.sizeDelta = new Vector2(680f, 540f);

        Image kutuBg = kutu.AddComponent<Image>();
        kutuBg.color = new Color(0.30f, 0.09f, 0.11f, 0.94f);

        Outline cerceve = kutu.AddComponent<Outline>();
        cerceve.effectColor = new Color(0.92f, 0.75f, 0.28f, 1f);
        cerceve.effectDistance = new Vector2(4f, -4f);

        duraklatmaIcerik = new GameObject("DuraklatmaIcerik");
        duraklatmaIcerik.transform.SetParent(kutu.transform, false);
        RectTransform dRect = duraklatmaIcerik.AddComponent<RectTransform>();
        dRect.anchorMin = Vector2.zero;
        dRect.anchorMax = Vector2.one;
        dRect.offsetMin = Vector2.zero;
        dRect.offsetMax = Vector2.zero;

        YaziOlustur(duraklatmaIcerik.transform, "OYUN DURAKLATILDI", new Vector2(0f, 170f), 38f, new Color(1f, 0.90f, 0.55f));

        ButonOlustur(duraklatmaIcerik.transform, "OYUNA DEVAM ET", new Vector2(0f, 55f), new Vector2(380f, 64f), new Color(0.18f, 0.52f, 0.26f), OyunaDevamEt);
        ButonOlustur(duraklatmaIcerik.transform, "SEÇENEKLER", new Vector2(0f, -40f), new Vector2(380f, 64f), new Color(0.22f, 0.34f, 0.55f), () =>
        {
            duraklatmaIcerik.SetActive(false);
            escSeceneklerIcerik.SetActive(true);
            SliderDegerleriniGuncelle();
        });
        ButonOlustur(duraklatmaIcerik.transform, "ÇIKIŞ YAP", new Vector2(0f, -135f), new Vector2(380f, 64f), new Color(0.58f, 0.16f, 0.16f), AnaMenuyeCik);

        escSeceneklerIcerik = new GameObject("EscSeceneklerIcerik");
        escSeceneklerIcerik.transform.SetParent(kutu.transform, false);
        RectTransform sRect = escSeceneklerIcerik.AddComponent<RectTransform>();
        sRect.anchorMin = Vector2.zero;
        sRect.anchorMax = Vector2.one;
        sRect.offsetMin = Vector2.zero;
        sRect.offsetMax = Vector2.zero;

        SecenekIceriginiOlustur(escSeceneklerIcerik.transform, geriButonuKapatmaHedefi: null);

        escDuraklatmaPerdesi.SetActive(false);
    }

    private IEnumerator BlurluDuraklatmaRutini()
    {
        blurHazirlaniyorMu = true;
        yield return new WaitForEndOfFrame();

        try
        {
            Texture2D hamEkran = ScreenCapture.CaptureScreenshotAsTexture();
            if (hamEkran != null)
            {
                if (yakalananBlurDoku != null)
                    Destroy(yakalananBlurDoku);

                yakalananBlurDoku = DokuyuBulaniklastir(hamEkran, blurKucultmeOrani);
                Destroy(hamEkran);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Blur yakalama hatası: " + e.Message);
        }

        if (escDuraklatmaPerdesi == null)
            OyunIciEscUIKur();

        if (gercekBlurRawImage != null && yakalananBlurDoku != null)
        {
            gercekBlurRawImage.texture = yakalananBlurDoku;
            gercekBlurRawImage.color = Color.white;
        }
        else if (gercekBlurRawImage != null)
        {
            gercekBlurRawImage.color = new Color(0.05f, 0.06f, 0.10f, 0.75f);
        }

        oyunDuraklatildiMi = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (escDuraklatmaPerdesi != null)
        {
            escDuraklatmaPerdesi.SetActive(true);
            escDuraklatmaPerdesi.transform.SetAsLastSibling();
        }

        if (duraklatmaIcerik != null) duraklatmaIcerik.SetActive(true);
        if (escSeceneklerIcerik != null) escSeceneklerIcerik.SetActive(false);

        blurHazirlaniyorMu = false;
    }

    private Texture2D DokuyuBulaniklastir(Texture2D kaynak, int kucultme)
    {
        int genislik = Mathf.Max(32, kaynak.width / Mathf.Max(2, kucultme));
        int yukseklik = Mathf.Max(32, kaynak.height / Mathf.Max(2, kucultme));

        RenderTexture rt1 = RenderTexture.GetTemporary(genislik, yukseklik, 0, RenderTextureFormat.ARGB32);
        RenderTexture rt2 = RenderTexture.GetTemporary(genislik / 2, yukseklik / 2, 0, RenderTextureFormat.ARGB32);
        rt1.filterMode = FilterMode.Bilinear;
        rt2.filterMode = FilterMode.Bilinear;

        Graphics.Blit(kaynak, rt1);
        Graphics.Blit(rt1, rt2);
        Graphics.Blit(rt2, rt1);

        RenderTexture onceki = RenderTexture.active;
        RenderTexture.active = rt1;

        Texture2D sonuc = new Texture2D(genislik, yukseklik, TextureFormat.RGB24, false);
        sonuc.filterMode = FilterMode.Bilinear;
        sonuc.wrapMode = TextureWrapMode.Clamp;
        sonuc.ReadPixels(new Rect(0, 0, genislik, yukseklik), 0, 0);
        sonuc.Apply();

        RenderTexture.active = onceki;
        RenderTexture.ReleaseTemporary(rt1);
        RenderTexture.ReleaseTemporary(rt2);

        return sonuc;
    }

    public void DuraklatMenusuAc()
    {
        if (!savasSahnesindeMiyiz || blurHazirlaniyorMu || oyunDuraklatildiMi) return;
        StartCoroutine(BlurluDuraklatmaRutini());
    }

    public void OyunaDevamEt()
    {
        oyunDuraklatildiMi = false;
        blurHazirlaniyorMu = false;
        Time.timeScale = OyunDesteYoneticisi.AktifHizCarpani;
        if (!anaMenudeMiyiz) Cursor.visible = false;
        if (escDuraklatmaPerdesi != null) escDuraklatmaPerdesi.SetActive(false);
    }

    public void OyundanCik()
    {
        Time.timeScale = 1f;
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void AnaMenuyeCik()
    {
        oyunDuraklatildiMi = false;
        blurHazirlaniyorMu = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        string aktifSahne = SceneManager.GetActiveScene().name;
        string hedefSahne = string.IsNullOrEmpty(anaMenuSahneAdi) ? aktifSahne : anaMenuSahneAdi;

        if (SahneGecisYoneticisi.Instance != null)
            SahneGecisYoneticisi.Instance.SahneyeGec(hedefSahne);
        else if (Application.CanStreamedLevelBeLoaded(hedefSahne))
            SceneManager.LoadScene(hedefSahne);
        else if (SceneManager.sceneCountInBuildSettings > 0)
            SceneManager.LoadScene(0);
    }

    private TextMeshProUGUI YaziOlustur(Transform ebeveyn, string metin, Vector2 konum, float boyut, Color renk)
    {
        GameObject obj = new GameObject("Yazi_" + metin);
        obj.transform.SetParent(ebeveyn, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchoredPosition = konum;
        rect.sizeDelta = new Vector2(560f, 52f);

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = metin;
        tmp.fontSize = boyut;
        tmp.color = renk;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        if (pixelifyFont != null) tmp.font = pixelifyFont;
        return tmp;
    }

    private void ButonOlustur(Transform ebeveyn, string etiket, Vector2 konum, Vector2 boyut, Color arkaPlanRengi, UnityEngine.Events.UnityAction tiklamaOlayi)
    {
        GameObject btnObj = new GameObject("Btn_" + etiket);
        btnObj.transform.SetParent(ebeveyn, false);
        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchoredPosition = konum;
        rect.sizeDelta = boyut;

        Image img = btnObj.AddComponent<Image>();
        img.color = arkaPlanRengi;

        Outline kenar = btnObj.AddComponent<Outline>();
        kenar.effectColor = new Color(0.92f, 0.76f, 0.30f, 1f);
        kenar.effectDistance = new Vector2(3f, -3f);

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(tiklamaOlayi);

        YaziOlustur(btnObj.transform, etiket, Vector2.zero, 28f, Color.white);
    }

    private void PikselKareButonOlustur(Transform ebeveyn, string sembol, Vector2 konum, UnityEngine.Events.UnityAction tiklamaOlayi)
    {
        GameObject btnObj = new GameObject("BtnSes_" + sembol);
        btnObj.transform.SetParent(ebeveyn, false);
        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchoredPosition = konum;
        rect.sizeDelta = new Vector2(40f, 40f);

        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0.18f, 0.12f, 0.14f, 1f);

        Outline kenar = btnObj.AddComponent<Outline>();
        kenar.effectColor = new Color(0.92f, 0.76f, 0.30f, 1f);
        kenar.effectDistance = new Vector2(2f, -2f);

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(tiklamaOlayi);

        TextMeshProUGUI sembolTmp = YaziOlustur(btnObj.transform, sembol, Vector2.zero, 28f, new Color(1f, 0.90f, 0.55f));
        sembolTmp.GetComponent<RectTransform>().sizeDelta = new Vector2(36f, 36f);
    }

    private Slider SliderOlustur(Transform ebeveyn, Vector2 konum, UnityEngine.Events.UnityAction<float> degisimOlayi)
    {
        GameObject sliderObj = new GameObject("SesSlider");
        sliderObj.transform.SetParent(ebeveyn, false);
        RectTransform sRect = sliderObj.AddComponent<RectTransform>();
        sRect.anchoredPosition = konum;
        sRect.sizeDelta = new Vector2(440f, 32f);

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.16f, 0.08f, 0.10f, 1f);

        Outline sliderCerceve = bgObj.AddComponent<Outline>();
        sliderCerceve.effectColor = new Color(0.92f, 0.76f, 0.30f, 1f);
        sliderCerceve.effectDistance = new Vector2(2f, -2f);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform faRect = fillArea.AddComponent<RectTransform>();
        faRect.anchorMin = Vector2.zero;
        faRect.anchorMax = Vector2.one;
        faRect.offsetMin = Vector2.zero;
        faRect.offsetMax = Vector2.zero;

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillArea.transform, false);
        RectTransform fRect = fillObj.AddComponent<RectTransform>();
        fRect.anchorMin = Vector2.zero;
        fRect.anchorMax = Vector2.one;
        fRect.offsetMin = Vector2.zero;
        fRect.offsetMax = Vector2.zero;
        Image fImg = fillObj.AddComponent<Image>();
        fImg.color = new Color(0.92f, 0.72f, 0.22f, 1f);

        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderObj.transform, false);
        RectTransform haRect = handleArea.AddComponent<RectTransform>();
        haRect.anchorMin = Vector2.zero;
        haRect.anchorMax = Vector2.one;
        haRect.offsetMin = new Vector2(10f, 0f);
        haRect.offsetMax = new Vector2(-10f, 0f);

        GameObject handleObj = new GameObject("Handle");
        handleObj.transform.SetParent(handleArea.transform, false);
        RectTransform hRect = handleObj.AddComponent<RectTransform>();
        hRect.sizeDelta = new Vector2(24f, 40f);
        Image hImg = handleObj.AddComponent<Image>();
        hImg.color = Color.white;

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.fillRect = fRect;
        slider.handleRect = hRect;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.onValueChanged.AddListener(degisimOlayi);

        return slider;
    }
}