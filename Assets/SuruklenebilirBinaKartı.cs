using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SuruklenebilirBinaKarti : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Bu Kartın Verisi")]
    public OyunKartVerisi kartVerisi;
    public Image kartUIResmi;

    [Header("9 Kings Kart Hissi Ayarları")]
    public float hoverYukariKalkma = 85f;     // Fare üstüne gelince yukarı yükselme miktarı
    public float hoverOlcegi = 1.15f;          // Fare üstüne gelince büyüme oranı
    public float suruklemeOlcegi = 0.55f;      // Sürüklerken haritayı kapatmaması için küçülme oranı
    public float animasyonHizi = 12f;

    private RectTransform rectTransform;
    private Canvas anaCanvas;
    private Vector2 dinlenmeKonumu;
    private float dinlenmeAcisi = 0f;
    private Vector2 hedefKonum;
    private float hedefAci = 0f;
    private Vector3 hedefOlcek;
    private int baslangicSiblingIndex;

    private bool surukleniyorMu = false;
    private bool copUzerindeMi = false;
    private IzgaraHucresi uzerindekiHucre;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        anaCanvas = GetComponentInParent<Canvas>();
        if (kartUIResmi == null) kartUIResmi = GetComponent<Image>();

        dinlenmeKonumu = rectTransform.anchoredPosition;
        hedefKonum = dinlenmeKonumu;
        hedefOlcek = Vector3.one;
    }

    void Start()
    {
        KartiGorsellestir(kartVerisi);
    }

    void Update()
    {
        if (!surukleniyorMu)
        {
            rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, hedefKonum, Time.deltaTime * animasyonHizi);
        }
        rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, hedefOlcek, Time.deltaTime * animasyonHizi);
        Quaternion hedefRot = Quaternion.Euler(0f, 0f, hedefAci);
        rectTransform.localRotation = Quaternion.Lerp(rectTransform.localRotation, hedefRot, Time.deltaTime * animasyonHizi);
    }

    // Kartı ekranın en altından başlatıp eldeki yuvasına doğru yukarı kaydırarak getirir (9 Kings deste açılışı)
    public void DesteYuvasinaGonder(Vector2 hedefYuva, float yelpazeAcisi, float gecikme = 0f)
    {
        dinlenmeKonumu = hedefYuva;
        dinlenmeAcisi = yelpazeAcisi;
        hedefKonum = dinlenmeKonumu;
        hedefAci = dinlenmeAcisi;
        hedefOlcek = Vector3.one;
        surukleniyorMu = false;

        // Başlangıçta ekranın en altında gizli noktadan yukarı süzülsün
        rectTransform.anchoredPosition = new Vector2(hedefYuva.x * 0.3f, hedefYuva.y - 380f - (gecikme * 120f));
        rectTransform.localRotation = Quaternion.Euler(0f, 0f, yelpazeAcisi * 2f);
    }

    public void KartiGorsellestir(OyunKartVerisi yeniVeri)
    {
        kartVerisi = yeniVeri;
        if (kartVerisi != null && kartUIResmi != null && kartVerisi.kartUIResmi != null)
        {
            kartUIResmi.sprite = kartVerisi.kartUIResmi;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (surukleniyorMu) return;
        baslangicSiblingIndex = transform.GetSiblingIndex();
        transform.SetAsLastSibling();

        hedefKonum = dinlenmeKonumu + new Vector2(0f, hoverYukariKalkma);
        hedefAci = 0f; // Üstüne gelince kart düzelir ve rahat okunur
        hedefOlcek = Vector3.one * hoverOlcegi;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (surukleniyorMu) return;
        transform.SetSiblingIndex(baslangicSiblingIndex);

        hedefKonum = dinlenmeKonumu;
        hedefAci = dinlenmeAcisi;
        hedefOlcek = Vector3.one;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right && !surukleniyorMu && kartVerisi != null)
        {
            KartIncelemeYoneticisi.Goster(kartVerisi, kartUIResmi != null ? kartUIResmi.sprite : null);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (KartIncelemeYoneticisi.IncelemeAcikMi) return;

        OyunDesteYoneticisi yonetici = FindFirstObjectByType<OyunDesteYoneticisi>();
        if (yonetici != null && !yonetici.KartOynanabilirMi()) return;

        surukleniyorMu = true;
        copUzerindeMi = false;
        hedefAci = 0f;
        transform.SetAsLastSibling();
        hedefOlcek = Vector3.one * suruklemeOlcegi;

        if (yonetici != null && (kartVerisi == null || kartVerisi.kartTuru != KartTuru.AnaBina || yonetici.AnaBinaKurulduMu()))
        {
            yonetici.CopKutusunuGoster(true);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!surukleniyorMu || anaCanvas == null) return;
        rectTransform.anchoredPosition += eventData.delta / anaCanvas.scaleFactor;

        OyunDesteYoneticisi yonetici = FindFirstObjectByType<OyunDesteYoneticisi>();
        Camera uiCam = anaCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : anaCanvas.worldCamera;
        copUzerindeMi = yonetici != null && yonetici.CopKutusununUzerindeMi(eventData.position, uiCam);

        if (copUzerindeMi)
        {
            if (uzerindekiHucre != null)
            {
                uzerindekiHucre.SecimVurgusuAyarla(false);
                uzerindekiHucre = null;
            }
            return;
        }

        Vector2 dunyaNoktasi = Camera.main.ScreenToWorldPoint(eventData.position);
        Collider2D carpan = Physics2D.OverlapPoint(dunyaNoktasi);

        IzgaraHucresi yeniHucre = carpan != null ? carpan.GetComponent<IzgaraHucresi>() : null;

        if (yeniHucre != uzerindekiHucre)
        {
            if (uzerindekiHucre != null)
                uzerindekiHucre.SecimVurgusuAyarla(false);

            uzerindekiHucre = yeniHucre;

            if (uzerindekiHucre != null && uzerindekiHucre.KartKabulEdilirMi(kartVerisi))
            {
                uzerindekiHucre.SecimVurgusuAyarla(true);
            }
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!surukleniyorMu) return;
        surukleniyorMu = false;

        OyunDesteYoneticisi desteYoneticisi = FindFirstObjectByType<OyunDesteYoneticisi>();
        if (desteYoneticisi != null)
            desteYoneticisi.CopKutusunuGoster(false);

        if (uzerindekiHucre != null)
            uzerindekiHucre.SecimVurgusuAyarla(false);

        if (copUzerindeMi)
        {
            copUzerindeMi = false;
            OyunKartVerisi atilanVeri = kartVerisi;
            uzerindekiHucre = null;
            gameObject.SetActive(false);

            if (desteYoneticisi != null)
                desteYoneticisi.KartOynandi(atilanVeri);
            return;
        }

        if (uzerindekiHucre != null && uzerindekiHucre.KartiUygula(kartVerisi))
        {
            OyunKartVerisi yerlesenVeri = kartVerisi;
            uzerindekiHucre = null;
            gameObject.SetActive(false);

            if (desteYoneticisi != null)
            {
                desteYoneticisi.KartOynandi(yerlesenVeri);
            }
            return;
        }

        uzerindekiHucre = null;
        hedefKonum = dinlenmeKonumu;
        hedefAci = dinlenmeAcisi;
        hedefOlcek = Vector3.one;
        transform.SetSiblingIndex(baslangicSiblingIndex);
    }
}