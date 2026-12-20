using UnityEngine;
using UnityEngine.SceneManagement;

public class SesYoneticisi : MonoBehaviour
{
    public static SesYoneticisi Instance;

    [Header("Müzik Dosyaları (Loop)")]
    public AudioClip anaMenuMuzigi;
    public AudioClip oyunIciMuzigi;

    [Header("Varsayılan Ses Seviyeleri (0 - 1)")]
    [Range(0f, 1f)] public float menuMuzikSesi = 0.7f;
    [Range(0f, 1f)] public float oyunSesi = 0.8f;

    [Header("Müzik Denge Çarpanları (Dosya Ses Farkı İçin)")]
    [Range(0f, 1f)] public float menuMuzikCarpani = 1.0f;
    [Range(0f, 1f)] public float oyunMuzikCarpani = 0.45f;

    private AudioSource muzikKaynagi;
    private bool suAnAnaMenudeMi = true;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        muzikKaynagi = GetComponent<AudioSource>();
        if (muzikKaynagi == null)
            muzikKaynagi = gameObject.AddComponent<AudioSource>();

        muzikKaynagi.loop = true;
        muzikKaynagi.playOnAwake = false;
        muzikKaynagi.priority = 0;

        // Kayıtlı ayarları yükle
        menuMuzikSesi = PlayerPrefs.GetFloat("Ayar_MenuSesi", 0.7f);
        oyunSesi = PlayerPrefs.GetFloat("Ayar_OyunSesi", 0.8f);

        SceneManager.sceneLoaded += SahneYuklendi;
    }

    void Start()
    {
        SahneyeGoreMuzikCal(SceneManager.GetActiveScene().name);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= SahneYuklendi;
    }

    private void SahneYuklendi(Scene sahne, LoadSceneMode mod)
    {
        SahneyeGoreMuzikCal(sahne.name);
    }

    private void SahneyeGoreMuzikCal(string sahneAdi)
    {
        suAnAnaMenudeMi = sahneAdi.ToLower().Contains("anamenu") || sahneAdi.ToLower().Contains("menu");
        AudioClip hedefKlip = suAnAnaMenudeMi ? anaMenuMuzigi : (oyunIciMuzigi != null ? oyunIciMuzigi : anaMenuMuzigi);

        MuzikSesiniUygula();

        if (hedefKlip != null && muzikKaynagi.clip != hedefKlip)
        {
            muzikKaynagi.clip = hedefKlip;
            muzikKaynagi.Play();
        }
        else if (hedefKlip != null && !muzikKaynagi.isPlaying)
        {
            muzikKaynagi.Play();
        }

        OyunSfxSesiniUygula();
    }

    public void MenuSesiniAyarla(float yeniDeger)
    {
        menuMuzikSesi = Mathf.Clamp01(yeniDeger);
        PlayerPrefs.SetFloat("Ayar_MenuSesi", menuMuzikSesi);
        PlayerPrefs.Save();

        MuzikSesiniUygula();
    }

    private void MuzikSesiniUygula()
    {
        if (muzikKaynagi == null) return;
        float carpan = suAnAnaMenudeMi ? menuMuzikCarpani : oyunMuzikCarpani;
        muzikKaynagi.volume = Mathf.Clamp01(menuMuzikSesi * carpan);
    }

    public void OyunSesiniAyarla(float yeniDeger)
    {
        oyunSesi = Mathf.Clamp01(yeniDeger);
        PlayerPrefs.SetFloat("Ayar_OyunSesi", oyunSesi);
        PlayerPrefs.Save();

        OyunSfxSesiniUygula();
    }

    private void OyunSfxSesiniUygula()
    {
        OyunDesteYoneticisi deste = FindFirstObjectByType<OyunDesteYoneticisi>();
        if (deste != null)
        {
            AudioSource sfx = deste.GetComponent<AudioSource>();
            if (sfx != null) sfx.volume = oyunSesi;
        }
    }
}