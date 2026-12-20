using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

[System.Serializable]
public class KralTanimi
{
    public string kralAdi;
    public Sprite kartGorseli;
    public Color temaRengi = new Color(0.55f, 0.35f, 0.95f, 1f);
    public string haritaSahneAdi = "SampleScene 1";
    public bool kilitliMi = false; // Zeus için false, diğer 3 kral için true işaretle
}

public class KralKaruselYoneticisi : MonoBehaviour
{
    [Header("4 Kralın Bilgileri")]
    public List<KralTanimi> krallar = new List<KralTanimi>();

    [Header("Referanslar")]
    public RectTransform kartSablonu;
    public Transform kartKonteyneri;
    public TextMeshProUGUI seciliKralAdiYazisi;
    public SpotArkaPlanEfekti spotArkaPlan;

    [Header("Kademeli Dizilim (9 Kings Vitrini)")]
    public float yatayAralik = 215f;
    public float dikeyBasamakFarki = 20f;
    public float merkezScale = 1.0f;
    public float yanScale = 0.86f;
    public float uzakYanScale = 0.72f;
    public float gecisHizi = 10f;

    private int sanalAktifIndex = 0;
    private List<RectTransform> kartObjeleri = new List<RectTransform>();
    private List<Image> kartResimleri = new List<Image>();
    private List<Outline> kartCerceveleri = new List<Outline>();
    private List<RectTransform> kilitIkonlari = new List<RectTransform>();
    private Sprite pikselKilitSprite;

    private int GercekKralIndex(int sanalIdx)
    {
        if (krallar.Count == 0) return 0;
        return ((sanalIdx % krallar.Count) + krallar.Count) % krallar.Count;
    }

    void Start()
    {
        if (krallar.Count == 0 || kartSablonu == null) return;

        pikselKilitSprite = PikselKilitIkonuOlustur();
        int sanalToplam = krallar.Count * 2;

        for (int i = 0; i < sanalToplam; i++)
        {
            int gercekIdx = i % krallar.Count;
            bool kilitli = krallar[gercekIdx].kilitliMi;

            RectTransform yeniKart = Instantiate(kartSablonu, kartKonteyneri);
            yeniKart.gameObject.SetActive(true);
            yeniKart.name = "KralKart_Sanal_" + i;

            Image img = yeniKart.GetComponent<Image>();
            img.sprite = krallar[gercekIdx].kartGorseli;

            Outline cerceve = yeniKart.GetComponent<Outline>();
            if (cerceve == null) cerceve = yeniKart.gameObject.AddComponent<Outline>();
            cerceve.effectColor = Color.white;
            cerceve.effectDistance = new Vector2(4f, 4f);
            cerceve.enabled = false;

            // Kilitli karakterse kartın tam ortasına piksel art kilit ikonu ekle
            RectTransform kilitRect = null;
            if (kilitli)
            {
                GameObject kilitObj = new GameObject("PikselKilitIkonu");
                kilitObj.transform.SetParent(yeniKart, false);

                Image kilitImg = kilitObj.AddComponent<Image>();
                kilitImg.sprite = pikselKilitSprite;
                kilitImg.raycastTarget = false;

                kilitRect = kilitObj.GetComponent<RectTransform>();
                kilitRect.sizeDelta = new Vector2(64f, 64f);
                kilitRect.anchoredPosition = Vector2.zero;
            }

            Button btn = yeniKart.GetComponent<Button>();
            if (btn == null) btn = yeniKart.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;

            int sabitSanalIndex = i;
            btn.onClick.AddListener(() => SanalKartaTiklandi(sabitSanalIndex));

            KralKartSagTikYakala sagTik = yeniKart.gameObject.AddComponent<KralKartSagTikYakala>();
            sagTik.kral = krallar[gercekIdx];

            kartObjeleri.Add(yeniKart);
            kartResimleri.Add(img);
            kartCerceveleri.Add(cerceve);
            kilitIkonlari.Add(kilitRect);
        }

        kartSablonu.gameObject.SetActive(false);

        // Oyuna girildiğinde açık olan ilk karakteri (Zeus) merkeze getir
        for (int i = 0; i < krallar.Count; i++)
        {
            if (!krallar[i].kilitliMi)
            {
                sanalAktifIndex = i;
                break;
            }
        }

        AtmosferiGuncelle();
    }

    void Update()
    {
        int toplam = kartObjeleri.Count;
        if (toplam == 0) return;

        for (int i = 0; i < toplam; i++)
        {
            int gercekIdx = i % krallar.Count;
            bool kilitli = krallar[gercekIdx].kilitliMi;

            int fark = i - sanalAktifIndex;
            if (fark > toplam / 2) fark -= toplam;
            if (fark < -toplam / 2) fark += toplam;

            int mutlakFark = Mathf.Abs(fark);

            float hedefX = fark * yatayAralik;
            float hedefY = -mutlakFark * dikeyBasamakFarki;
            Vector2 hedefPos = new Vector2(hedefX, hedefY);

            float hedefOlcekDegeri;
            Color hedefRenk;
            bool gorunurMu = mutlakFark <= 2;

            // Kilitli karakterler her konumda ekstra karartılmış görünür
            float kilitKarartmaCarpani = kilitli ? 0.38f : 1.0f;

            if (mutlakFark == 0)
            {
                hedefOlcekDegeri = merkezScale;
                hedefRenk = new Color(1f * kilitKarartmaCarpani, 1f * kilitKarartmaCarpani, 1f * kilitKarartmaCarpani, 1f);
            }
            else if (mutlakFark == 1)
            {
                hedefOlcekDegeri = yanScale;
                hedefRenk = new Color(0.78f * kilitKarartmaCarpani, 0.78f * kilitKarartmaCarpani, 0.82f * kilitKarartmaCarpani, 1f);
            }
            else if (mutlakFark == 2)
            {
                hedefOlcekDegeri = uzakYanScale;
                hedefRenk = new Color(0.28f * kilitKarartmaCarpani, 0.28f * kilitKarartmaCarpani, 0.34f * kilitKarartmaCarpani, 0.9f);
            }
            else
            {
                hedefOlcekDegeri = 0.5f;
                hedefRenk = new Color(0f, 0f, 0f, 0f);
            }

            if (mutlakFark >= 3)
                kartObjeleri[i].anchoredPosition = hedefPos;
            else
                kartObjeleri[i].anchoredPosition = Vector2.Lerp(kartObjeleri[i].anchoredPosition, hedefPos, Time.deltaTime * gecisHizi);

            kartObjeleri[i].localScale = Vector3.Lerp(kartObjeleri[i].localScale, Vector3.one * hedefOlcekDegeri, Time.deltaTime * gecisHizi);
            kartResimleri[i].color = Color.Lerp(kartResimleri[i].color, hedefRenk, Time.deltaTime * gecisHizi);
            kartResimleri[i].raycastTarget = gorunurMu;
            kartCerceveleri[i].enabled = (mutlakFark == 0);

            if (kilitIkonlari[i] != null)
            {
                Image kilitImg = kilitIkonlari[i].GetComponent<Image>();
                kilitImg.color = new Color(1f, 1f, 1f, gorunurMu ? 0.95f : 0f);
            }
        }

        KatmanSiralamasiniDuzenle();
    }

    private void KatmanSiralamasiniDuzenle()
    {
        int toplam = kartObjeleri.Count;
        for (int uzaklik = toplam / 2; uzaklik >= 0; uzaklik--)
        {
            for (int i = 0; i < toplam; i++)
            {
                int fark = i - sanalAktifIndex;
                if (fark > toplam / 2) fark -= toplam;
                if (fark < -toplam / 2) fark += toplam;

                if (Mathf.Abs(fark) == uzaklik)
                {
                    kartObjeleri[i].SetAsLastSibling();
                }
            }
        }
    }

    public void SanalKartaTiklandi(int tiklananSanalIndex)
    {
        if (tiklananSanalIndex == sanalAktifIndex)
        {
            int gercekIdx = GercekKralIndex(sanalAktifIndex);
            if (krallar[gercekIdx].kilitliMi)
            {
                // Kilitli karta tıklandıysa kilit ikonunu sağa-sola titret
                if (kilitIkonlari[tiklananSanalIndex] != null)
                    StartCoroutine(KilitTitremeEfekti(kilitIkonlari[tiklananSanalIndex]));
                return;
            }
            SeciliKrallaBasla();
        }
        else
        {
            sanalAktifIndex = tiklananSanalIndex;
            AtmosferiGuncelle();
        }
    }

    private IEnumerator KilitTitremeEfekti(RectTransform kilitRect)
    {
        float gecen = 0f;
        float sure = 0.28f;
        while (gecen < sure)
        {
            gecen += Time.deltaTime;
            float sallanti = Mathf.Sin(gecen * 55f) * 10f * (1f - (gecen / sure));
            kilitRect.anchoredPosition = new Vector2(sallanti, 0f);
            yield return null;
        }
        kilitRect.anchoredPosition = Vector2.zero;
    }

    public void SonrakiKral()
    {
        if (kartObjeleri.Count == 0) return;
        sanalAktifIndex = (sanalAktifIndex + 1) % kartObjeleri.Count;
        AtmosferiGuncelle();
    }

    public void OncekiKral()
    {
        if (kartObjeleri.Count == 0) return;
        sanalAktifIndex = (sanalAktifIndex - 1 + kartObjeleri.Count) % kartObjeleri.Count;
        AtmosferiGuncelle();
    }

    public void SeciliKrallaBasla()
    {
        if (krallar.Count < 4) return;

        int secilenGercekIdx = GercekKralIndex(sanalAktifIndex);
        PlayerPrefs.SetInt("SecilenKralIndex", secilenGercekIdx);
        PlayerPrefs.SetString("SecilenKral", krallar[secilenGercekIdx].kralAdi);

        List<int> kalan3Dusman = new List<int>();
        for (int i = 0; i < krallar.Count; i++)
        {
            if (i != secilenGercekIdx) kalan3Dusman.Add(i);
        }

        for (int i = 0; i < kalan3Dusman.Count; i++)
        {
            int rastgeleIndex = Random.Range(i, kalan3Dusman.Count);
            int gecici = kalan3Dusman[i];
            kalan3Dusman[i] = kalan3Dusman[rastgeleIndex];
            kalan3Dusman[rastgeleIndex] = gecici;
        }

        PlayerPrefs.SetInt("Dusman1Index", kalan3Dusman[0]);
        PlayerPrefs.SetInt("Dusman2Index", kalan3Dusman[1]);
        PlayerPrefs.SetInt("Dusman3Index", kalan3Dusman[2]);
        PlayerPrefs.Save();

        if (SahneGecisYoneticisi.Instance != null)
            SahneGecisYoneticisi.Instance.SahneyeGec("DusmanTanitim");
        else
            SceneManager.LoadScene("DusmanTanitim");
    }

    private void AtmosferiGuncelle()
    {
        int gercekIdx = GercekKralIndex(sanalAktifIndex);
        KralTanimi aktif = krallar[gercekIdx];

        if (seciliKralAdiYazisi != null)
        {
            seciliKralAdiYazisi.text = aktif.kralAdi;
            seciliKralAdiYazisi.color = aktif.kilitliMi
                ? new Color(0.65f, 0.65f, 0.7f, 1f)
                : Color.Lerp(Color.white, aktif.temaRengi, 0.5f);
        }
        if (spotArkaPlan != null)
        {
            Color hedefSpotRengi = aktif.kilitliMi ? aktif.temaRengi * 0.45f : aktif.temaRengi;
            spotArkaPlan.KralRengineGec(hedefSpotRengi);
        }
    }

    // 16x16 Piksel Art Asma Kilit İkonu Üretici
    private Sprite PikselKilitIkonuOlustur()
    {
        string[] desen = new string[]
        {
            "................",
            ".....XXXXXX.....",
            "....XX....XX....",
            "...XX......XX...",
            "...XX......XX...",
            "...XX......XX...",
            "..XXXXXXXXXXXX..",
            "..XXXXXXXXXXXX..",
            "..XXXXX..XXXXX..",
            "..XXXX....XXXX..",
            "..XXXXX..XXXXX..",
            "..XXXXX..XXXXX..",
            "..XXXXXXXXXXXX..",
            "..XXXXXXXXXXXX..",
            "................",
            "................"
        };

        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point; // Keskin piksel görünümü

        for (int y = 0; y < 16; y++)
        {
            string satir = desen[15 - y];
            for (int x = 0; x < 16; x++)
            {
                tex.SetPixel(x, y, satir[x] == 'X' ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}

public class KralKartSagTikYakala : MonoBehaviour, IPointerClickHandler
{
    public KralTanimi kral;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right && kral != null && kral.kartGorseli != null)
        {
            string durum = kral.kilitliMi ? "Durum: Kilitli (Yakında)" : "Durum: Seçilebilir";
            KartIncelemeYoneticisi.GosterGorsel(kral.kartGorseli, kral.kralAdi, durum);
        }
    }
}