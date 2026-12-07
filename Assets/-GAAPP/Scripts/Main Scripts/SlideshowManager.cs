using System.IO;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

public class SlideshowManager : MonoBehaviour
{
    public Local localDataBase;
    public QRGenerator qRGenerator;
    public PageManager pageManager;

    private SlideshowData currentSlideshow;
    private bool isRunning;

    public void Play(TMP_InputField inputField)
    {
        Play(inputField.text);
    }

    public void Play(string slideshowID)
    {
        if (isRunning)
            Stop();

        string path = localDataBase.filePathSlideshows;

        if (!File.Exists(path))
        {
            Debug.LogError("Slideshow file not found.");
            return;
        }

        string json = File.ReadAllText(path);

        SlideshowCollection collection =
            JsonUtility.FromJson<SlideshowCollection>(json);

        if (collection == null || collection.slideshows == null)
        {
            Debug.LogError("Invalid slideshow file.");
            return;
        }

        currentSlideshow = collection.slideshows.Find(s => s.ID == slideshowID);

        if (currentSlideshow == null)
        {
            Debug.LogError($"Slideshow '{slideshowID}' not found.");
            return;
        }

        isRunning = true;

        pageManager.slideShowexit.SetActive(true);
        pageManager.HambergerMenu.SetActive(false);

        RunSlideshow();
    }

    private async void RunSlideshow()
    {
        while (isRunning)
        {
            foreach (SlideData slide in currentSlideshow.slides)
            {
                if (!isRunning)
                    return;

                PlaySlide(slide);

                await Task.Delay((int)(slide.duration * 1000));
            }

            if (!currentSlideshow.loop)
                break;
        }

        Stop();
    }

    private void PlaySlide(SlideData slide)
    {
        switch (slide.page)
        {
            case "Home":

                pageManager.ChangeHomePage();

                
               
                    qRGenerator.qrImage.gameObject.SetActive(slide.showQR);

                    if (slide.showQR)
                    {
                        qRGenerator.GenerateQRCode(
                            "https://gatewayadventure.app"
                        );
                    }
                
                break;

            case "Adventure":

                pageManager.ChangeHomePage();

                pageManager.AdventureDirectPopUp.SetActive(true);
              
                localDataBase.Adventure_Open_ByID(slide.adventureId);

                if (qRGenerator != null)
                {
                    qRGenerator.qrImage.gameObject.SetActive(slide.showQR);

                    if (slide.showQR)
                    {
                        qRGenerator.GenerateQRCode(
                            "https://gatewayadventure.app/?adventure/open/" +
                            slide.adventureId
                        );
                    }
                }

                break;

            case "Developer":

                pageManager.ChangeDevPage();

                if (qRGenerator != null)
                    qRGenerator.qrImage.gameObject.SetActive(false);

                break;

            default:

                Debug.LogWarning("Unknown page: " + slide.page);

                break;
        }
    }

    public void Stop()
    {
        isRunning = false;

        pageManager.slideShowexit.SetActive(false);
        pageManager.HambergerMenu.SetActive(true);
        pageManager.ChangeDevPage();

        if (qRGenerator != null)
            qRGenerator.qrImage.gameObject.SetActive(false);
    }
}