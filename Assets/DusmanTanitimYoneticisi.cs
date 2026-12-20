using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class DusmanTanitimYoneticisi : MonoBehaviour
{
    [Header("8 Kralın Listesi (KarakterSecim ile Aynı Sıra)")]
    public List<KralTanimi> tumKrallar = new List<KralTanimi>();

    [Header("Sahnedeki UI Referansları")]
    public RectTransform desteUstKart;           // Sağdaki lacivert destenin en üstündeki kart
    public RectTransform[] hedefSlotlar;         // Ortadaki 3 beyaz kart yuvası (Soldan sağa 0, 1, 2)
    public SpotArkaPlanEfekti spotArkaPlan;      // İsteğe bağlı arka plan spot efekti

    [Header("Animasyon ve Süre Ayarları")]
    public float desteKaristirmaSuresi = 0.25f;  // Desteden kart çekilmeden önceki sıyrılma animasyonu
    public float kartUcusSuresi = 0.50f;         // Kartın desteden yuvasına uçma süresi
    public float kartlarArasiBekleme = 0.25f;    // İki kart arası bekleme
    public float kavisYuksekligi = 150f;         // Havada çizeceği yay yüksekliği
    public float ekrandaKalmaSuresi = 3.0f;      // 3 düşman dizildikten sonra ekranda kalma süresi

    private int secilenKralIdx = 0;
    private bool gecisBasladiMi = false;
    private Coroutine dagitimRutini;

    void Start()
    {
        Time.timeScale = 1f;
        secilenKralIdx = PlayerPrefs.GetInt("SecilenKralIndex", 0);

        if (spotArkaPlan != null)
        {
            spotArkaPlan.KralRengineGec(new Color(0.85f, 0.15f, 0.25f, 1f));
        }

        // Başlangıçta ortadaki 3 beyaz yuvayı gizle (desteden uçarak gelecekler)
        for (int i = 0; i < hedefSlotlar.Length; i++)
        {
            if (hedefSlotlar[i] != null)
                hedefSlotlar[i].gameObject.SetActive(false);
        }

        AtlaButonunuOlustur();
        dagitimRutini = StartCoroutine(DestedenSecVeDagitRutini());
    }

    private void AtlaButonunuOlustur()
    {
        Canvas hedefCanvas = FindFirstObjectByType<Canvas>();
        if (hedefCanvas == null) return;

        if (hedefCanvas.transform.Find("AtlaButonu") != null) return;

        GameObject btnObj = new GameObject("AtlaButonu");
        btnObj.transform.SetParent(hedefCanvas.transform, false);
        btnObj.transform.SetAsLastSibling();

        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-28f, 28f);
        rect.sizeDelta = new Vector2(132f, 44f);

        Image arkaPlan = btnObj.AddComponent<Image>();
        arkaPlan.color = new Color(0.08f, 0.08f, 0.12f, 0.36f);

        Outline kenar = btnObj.AddComponent<Outline>();
        kenar.effectColor = new Color(1f, 1f, 1f, 0.26f);
        kenar.effectDistance = new Vector2(1.5f, -1.5f);

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock renkler = btn.colors;
        renkler.normalColor = Color.white;
        renkler.highlightedColor = new Color(1f, 0.92f, 0.65f, 1f);
        renkler.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        btn.colors = renkler;
        btn.onClick.AddListener(Atla);

        GameObject yaziObj = new GameObject("AtlaYazi");
        yaziObj.transform.SetParent(btnObj.transform, false);

        RectTransform yRect = yaziObj.AddComponent<RectTransform>();
        yRect.anchorMin = Vector2.zero;
        yRect.anchorMax = Vector2.one;
        yRect.offsetMin = Vector2.zero;
        yRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = yaziObj.AddComponent<TextMeshProUGUI>();
        tmp.text = "ATLA >>";
        tmp.fontSize = 22f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 1f, 1f, 0.82f);
        tmp.raycastTarget = false;

        TextMeshProUGUI ornekYazi = hedefCanvas.GetComponentInChildren<TextMeshProUGUI>(true);
        if (ornekYazi != null && ornekYazi.font != null)
            tmp.font = ornekYazi.font;
    }

    public void Atla()
    {
        if (gecisBasladiMi) return;
        if (dagitimRutini != null)
            StopCoroutine(dagitimRutini);

        HedefHaritayaGec();
    }

    private void HedefHaritayaGec()
    {
        if (gecisBasladiMi) return;
        gecisBasladiMi = true;

        string hedefHarita = "SampleScene";
        if (tumKrallar.Count > 0)
        {
            int guvenliIdx = Mathf.Clamp(secilenKralIdx, 0, tumKrallar.Count - 1);
            if (!string.IsNullOrWhiteSpace(tumKrallar[guvenliIdx].haritaSahneAdi))
                hedefHarita = tumKrallar[guvenliIdx].haritaSahneAdi.Trim();
        }

        if (SahneGecisYoneticisi.Instance != null)
            SahneGecisYoneticisi.Instance.SahneyeGec(hedefHarita);
        else
            SceneManager.LoadScene(hedefHarita);
    }

    private IEnumerator DestedenSecVeDagitRutini()
    {
        if (tumKrallar.Count < 4)
        {
            Debug.LogWarning("DusmanManager -> Tum Krallar listesine 8 kralı eklemelisin!");
            yield break;
        }

        yield return new WaitForSecondsRealtime(0.4f);

        // 1. Seçilmeyen 7 kral arasından 3 düşmanı al (veya direkt test ediliyorsa rastgele 3 seç)
        int secilenKralIdx = PlayerPrefs.GetInt("SecilenKralIndex", 0);
        int[] dusmanIndexleri = new int[3];

        if (PlayerPrefs.HasKey("Dusman1Index") && PlayerPrefs.HasKey("SecilenKralIndex"))
        {
            dusmanIndexleri[0] = PlayerPrefs.GetInt("Dusman1Index");
            dusmanIndexleri[1] = PlayerPrefs.GetInt("Dusman2Index");
            dusmanIndexleri[2] = PlayerPrefs.GetInt("Dusman3Index");
        }
        else
        {
            List<int> kalan7Kral = new List<int>();
            for (int k = 0; k < tumKrallar.Count; k++)
            {
                if (k != secilenKralIdx) kalan7Kral.Add(k);
            }
            for (int k = 0; k < kalan7Kral.Count; k++)
            {
                int r = Random.Range(k, kalan7Kral.Count);
                int temp = kalan7Kral[k];
                kalan7Kral[k] = kalan7Kral[r];
                kalan7Kral[r] = temp;
            }
            dusmanIndexleri[0] = kalan7Kral[0];
            dusmanIndexleri[1] = kalan7Kral[1];
            dusmanIndexleri[2] = kalan7Kral[2];
        }

        Vector2 desteOrijinalPos = desteUstKart != null ? desteUstKart.anchoredPosition : new Vector2(760f, -20f);

        // 2. Destenin arasından 3 kartı tek tek sıyırıp ortadaki yuvalara fırlat
        for (int i = 0; i < 3; i++)
        {
            if (i >= hedefSlotlar.Length || hedefSlotlar[i] == null) break;

            // A) Destenin arasından kart çekilme / sıyrılma hareketi
            if (desteUstKart != null)
            {
                float dGecen = 0f;
                while (dGecen < desteKaristirmaSuresi)
                {
                    dGecen += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(dGecen / desteKaristirmaSuresi);
                    // Deste hafifçe sola ve yukarı kayıp geri oturur (kart çekme hissi)
                    float kayma = Mathf.Sin(t * Mathf.PI);
                    desteUstKart.anchoredPosition = desteOrijinalPos + new Vector2(-kayma * 35f, kayma * 15f);
                    desteUstKart.localRotation = Quaternion.Euler(0f, 0f, kayma * 8f);
                    yield return null;
                }
                desteUstKart.anchoredPosition = desteOrijinalPos;
                desteUstKart.localRotation = Quaternion.identity;
            }

            // B) Çekilen kral kartını desteden hedefine kavisle uçur
            int kralIdx = Mathf.Clamp(dusmanIndexleri[i], 0, tumKrallar.Count - 1);
            RectTransform kart = hedefSlotlar[i];
            kart.GetComponent<Image>().sprite = tumKrallar[kralIdx].kartGorseli;

            Vector2 hedefPos = kart.anchoredPosition;
            Vector2 cikisPos = desteOrijinalPos + new Vector2(-40f, 15f); // Destenin arasından çıkıyormuş gibi

            kart.anchoredPosition = cikisPos;
            kart.localRotation = Quaternion.Euler(0f, 0f, -32f);
            kart.localScale = Vector3.one * 0.6f;
            kart.gameObject.SetActive(true);

            float gecen = 0f;
            while (gecen < kartUcusSuresi)
            {
                gecen += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(gecen / kartUcusSuresi);
                float egrilik = 1f - Mathf.Pow(1f - t, 3f);

                Vector2 duzYol = Vector2.Lerp(cikisPos, hedefPos, egrilik);
                float yayY = Mathf.Sin(t * Mathf.PI) * kavisYuksekligi;
                kart.anchoredPosition = duzYol + new Vector2(0f, yayY);

                kart.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-32f, 0f, egrilik));
                kart.localScale = Vector3.Lerp(Vector3.one * 0.6f, Vector3.one, egrilik);

                yield return null;
            }

            // C) Yerine oturma (Tok!) çarpma efekti
            kart.anchoredPosition = hedefPos;
            kart.localRotation = Quaternion.identity;
            kart.localScale = Vector3.one * 1.1f;

            float pGecen = 0f;
            while (pGecen < 0.1f)
            {
                pGecen += Time.unscaledDeltaTime;
                kart.localScale = Vector3.Lerp(Vector3.one * 1.1f, Vector3.one, pGecen / 0.1f);
                yield return null;
            }
            kart.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(kartlarArasiBekleme);
        }

        // 3. Oyuncunun 3 düşmanı görmesi için bekle
        yield return new WaitForSecondsRealtime(ekrandaKalmaSuresi);

        // 4. Seçili kralın haritasına (veya SampleScene'e) geç
        HedefHaritayaGec();
    }
}