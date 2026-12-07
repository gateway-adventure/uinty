using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZXing;
using ZXing.QrCode;

public class QRGenerator : MonoBehaviour
{
    public RawImage qrImage;
    
   

    public Texture2D GenerateQRCode(string text)
    {
        int width = 512;
        int height = 512;

        var writer = new BarcodeWriter
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new QrCodeEncodingOptions
            {
                Width = width,
                Height = height,
                Margin = 1
            }
        };

        Color32[] pixels = writer.Write(text);

        Texture2D texture = new Texture2D(width, height);
        texture.SetPixels32(pixels);
        texture.Apply();

        return texture;
    }
    
    // public void GenerateQRCodeimage(string text,Image Image)
    // {
    //     int width = 512;
    //     int height = 512;

    //     var writer = new BarcodeWriter
    //     {
    //         Format = BarcodeFormat.QR_CODE,
    //         Options = new QrCodeEncodingOptions
    //         {
    //             Width = width,
    //             Height = height,
    //             Margin = 1
    //         }
    //     };

    //     Color32[] pixels = writer.Write(text);

    //     Image.sprite = new Texture2D(width, height);
    //    // texture.SetPixels32(pixels);
    //   //  texture.Apply();
      
    // }
    

// Threshold used to decide whether a raw QR pixel from ZXing counts as a "dark module".
private const byte DarkModuleThreshold = 128;

/// <summary>
/// Generates a QR code sprite for the given text and assigns it to the target Image,
/// recoloring the dark modules to match the Image's own color instead of leaving them black.
/// </summary>
public void GenerateQRCodeImage(string text, Image image)
{
    GenerateQRCodeImage(text, image, image.color);
}

/// <summary>
/// Generates a QR code sprite for the given text and assigns it to the target Image,
/// recoloring the dark modules with the supplied foreground color. Light modules are
/// made transparent so the Image's tint and background show through correctly.
/// </summary>
public void GenerateQRCodeImage(string text, Image image, Color foregroundColor)
{
    const int width = 512;
    const int height = 512;

    BarcodeWriter writer = new BarcodeWriter
    {
        Format = BarcodeFormat.QR_CODE,
        Options = new QrCodeEncodingOptions
        {
            Width = width,
            Height = height,
            Margin = 1
        }
    };

    Color32[] rawPixels = writer.Write(text);
    Color32 opaqueForeground = Color.white;
    Color32 transparentBackground = new Color32(255, 255, 255, 0);

    Color32[] recoloredPixels = new Color32[rawPixels.Length];
    for (int i = 0; i < rawPixels.Length; i++)
    {
        bool isDarkModule = rawPixels[i].r < DarkModuleThreshold;
        recoloredPixels[i] = isDarkModule ? opaqueForeground : transparentBackground;
    }

    Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
    texture.SetPixels32(recoloredPixels);
    texture.Apply();

    Sprite sprite = Sprite.Create(
        texture,
        new Rect(0, 0, width, height),
        new Vector2(0.5f, 0.5f)
    );

    // Dark modules are baked as opaque white and light modules as transparent, so the
    // Image's own tint color multiplies cleanly onto the dark modules while the light
    // modules stay invisible and let whatever is behind the Image show through.
    image.color = foregroundColor;
    image.sprite = sprite;
}

}