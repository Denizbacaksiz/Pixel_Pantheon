using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class AnaMenuYoneticisi : MonoBehaviour
{
    [Header("Menü Panelleri")]
    public GameObject anaButonlarPaneli;     // Başla, Seçenekler, Çıkış butonlarının olduğu grup
    public GameObject karakterSecimPaneli;   // Zeus, Anubis, Odin vb. seçim ekranı
    public GameObject seceneklerPaneli;      // Ses ve ekran ayarları paneli

    [Header("Oyun Başlığı (PIXEL PANTHEON)")]
    public string oyunBasligiMetni = "PIXEL PANTHEON";
    public float baslikYKonumu = 235f;
    public float baslikFontBoyutu = 112f;

    private RectTransform baslikRect;
    private Vector2 baslikTemelKonum;

    void Start()
    {
        // Oyun açıldığında sadece ana butonlar görünsün, diğer paneller kapalı başlasın
        AnaMenuyeDon();
        OyunBasliginiOlustur();
    }

    void Update()
    {
        if (baslikRect != null && baslikRect.gameObject.activeInHierarchy)
        {
            float t = Time.unscaledTime;
            float salinimY = Mathf.Sin(t * 1.8f) * 7f;
            float olcek = 1f + Mathf.Sin(t * 2.2f) * 0.014f;
            baslikRect.anchoredPosition = baslikTemelKonum + new Vector2(0f, salinimY);
            baslikRect.localScale = new Vector3(olcek, olcek, 1f);
        }
    }

    private void OyunBasliginiOlustur()
    {
        Transform hedefEbeveyn = anaButonlarPaneli != null ? anaButonlarPaneli.transform : null;
        if (hedefEbeveyn == null)
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null) hedefEbeveyn = canvas.transform;
        }
        if (hedefEbeveyn == null) return;

        Transform mevcut = hedefEbeveyn.Find("OyunBasligi_PixelPantheon");
        if (mevcut != null)
        {
            baslikRect = mevcut.GetComponent<RectTransform>();
            baslikTemelKonum = baslikRect.anchoredPosition;
            return;
        }

        TMP_FontAsset pixelFont = PixelFontunuBul(hedefEbeveyn);

        GameObject baslikKonteyner = new GameObject("OyunBasligi_PixelPantheon");
        baslikKonteyner.transform.SetParent(hedefEbeveyn, false);
        baslikKonteyner.transform.SetAsLastSibling();

        baslikRect = baslikKonteyner.AddComponent<RectTransform>();
        baslikRect.anchorMin = new Vector2(0.5f, 0.5f);
        baslikRect.anchorMax = new Vector2(0.5f, 0.5f);
        baslikRect.pivot = new Vector2(0.5f, 0.5f);
        baslikTemelKonum = new Vector2(0f, baslikYKonumu);
        baslikRect.anchoredPosition = baslikTemelKonum;
        baslikRect.sizeDelta = new Vector2(1280f, 240f);

        // 1. Sert Piksel Gölge Katmanı (Derinlik için)
        TextMeshProUGUI golgeTmp = BaslikKatmaniOlustur(
            baslikKonteyner.transform,
            "BaslikGolge",
            new Vector2(8f, -8f),
            pixelFont
        );
        golgeTmp.color = new Color(0.08f, 0.03f, 0.05f, 0.92f);

        // 2. Ana Altın-Fildişi Piksel Başlık Katmanı
        TextMeshProUGUI anaTmp = BaslikKatmaniOlustur(
            baslikKonteyner.transform,
            "BaslikAnaYazi",
            Vector2.zero,
            pixelFont
        );
        anaTmp.color = Color.white;
        anaTmp.enableVertexGradient = true;
        anaTmp.colorGradient = new VertexGradient(
            new Color(1f, 0.96f, 0.72f, 1f),   // Sol Üst: Parlak Fildişi Altın
            new Color(1f, 0.96f, 0.72f, 1f),   // Sağ Üst: Parlak Fildişi Altın
            new Color(0.95f, 0.58f, 0.12f, 1f), // Sol Alt: Sıcak Kehribar
            new Color(0.95f, 0.58f, 0.12f, 1f)  // Sağ Alt: Sıcak Kehribar
        );

        Outline disKontur = anaTmp.gameObject.AddComponent<Outline>();
        disKontur.effectColor = new Color(0.14f, 0.05f, 0.04f, 1f);
        disKontur.effectDistance = new Vector2(4f, -4f);
    }

    private TextMeshProUGUI BaslikKatmaniOlustur(Transform ebeveyn, string ad, Vector2 ofset, TMP_FontAsset font)
    {
        GameObject obj = new GameObject(ad);
        obj.transform.SetParent(ebeveyn, false);

        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = ofset;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = oyunBasligiMetni;
        tmp.fontSize = baslikFontBoyutu;
        tmp.fontStyle = FontStyles.Bold;
        tmp.characterSpacing = 6f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;
        return tmp;
    }

    private TMP_FontAsset PixelFontunuBul(Transform ebeveyn)
    {
        TextMeshProUGUI ornekYazi = ebeveyn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (ornekYazi != null && ornekYazi.font != null)
            return ornekYazi.font;

        TMP_FontAsset[] yukluFontlar = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        for (int i = 0; i < yukluFontlar.Length; i++)
        {
            if (yukluFontlar[i] != null && yukluFontlar[i].name.ToLower().Contains("pixelify"))
                return yukluFontlar[i];
        }
        return null;
    }

    // "BAŞLA" butonuna bağlanacak
    public void KarakterSeciminiAc()
    {
        if (SahneGecisYoneticisi.Instance != null)
        {
            SahneGecisYoneticisi.Instance.SahneyeGec("KarakterSecim");
        }
        else
        {
            SceneManager.LoadScene("KarakterSecim");
        }
    }

    // Karakter seçim ekranındaki "GERİ" veya Seçenekler'deki "GERİ" butonuna bağlanacak
    public void AnaMenuyeDon()
    {
        if (anaButonlarPaneli != null) anaButonlarPaneli.SetActive(true);
        if (karakterSecimPaneli != null) karakterSecimPaneli.SetActive(false);
        if (seceneklerPaneli != null) seceneklerPaneli.SetActive(false);
    }

    // "SEÇENEKLER" butonuna bağlanacak
    public void SecenekleriAc()
    {
        if (anaButonlarPaneli != null) anaButonlarPaneli.SetActive(false);
        if (seceneklerPaneli != null) seceneklerPaneli.SetActive(true);
    }

    // "ÇIKIŞ" butonuna bağlanacak
    public void OyundanCik()
    {
        Debug.Log("Oyundan çıkıldı!");
        Application.Quit();
    }
}