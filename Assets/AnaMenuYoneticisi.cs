using UnityEngine;
using UnityEngine.SceneManagement;

public class AnaMenuYoneticisi : MonoBehaviour
{
    [Header("Menü Panelleri")]
    public GameObject anaButonlarPaneli;     // Başla, Seçenekler, Çıkış butonlarının olduğu grup
    public GameObject karakterSecimPaneli;   // Zeus, Anubis, Odin vb. seçim ekranı
    public GameObject seceneklerPaneli;      // Ses ve ekran ayarları paneli

    void Start()
    {
        // Oyun açıldığında sadece ana butonlar görünsün, diğer paneller kapalı başlasın
        AnaMenuyeDon();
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