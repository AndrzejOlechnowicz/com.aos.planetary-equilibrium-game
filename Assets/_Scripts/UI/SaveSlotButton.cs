using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveSlotButton : MonoBehaviour
{
    [SerializeField] private Button button;

    [SerializeField] private Image slotImage;
    [SerializeField] private TextMeshProUGUI saveNameText;
    [SerializeField] private TextMeshProUGUI saveDateText;

    public void Setup(SaveMetadata saveMetadata, Action<string> callback)
    {
        if(saveMetadata != null && saveMetadata.Thumbnail != null)
        {
            var loadedTexture = LoadThumbnailTexture(saveMetadata.Thumbnail);
            
            Sprite thumbnailSprite = Sprite.Create(loadedTexture,
                new Rect(0, 0, loadedTexture.width, loadedTexture.height),
                new Vector2(0.5f, 0.5f)
            );

            slotImage.sprite = thumbnailSprite;
        }

        
        saveNameText.SetText(saveMetadata.WorldName);
        SetDate(saveMetadata.Date);

        button.onClick.AddListener(() => callback?.Invoke(saveMetadata.WorldName));
    }

    private static Texture2D LoadThumbnailTexture(byte[] jpgBytes)
    {
        if (jpgBytes == null || jpgBytes.Length == 0) return null;

        // Initial size (2x2) is arbitrary; LoadImage automatically resizes it to match the JPG
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGB24, false);

        if (texture.LoadImage(jpgBytes))
        {
            return texture;
        }

        // Clean up if the byte array was corrupted or invalid
        Destroy(texture);
        return null;
    }

    private void SetDate(string savedDate)
    {
        // 1. Parse your saved "o" string back into a DateTime
        if (DateTime.TryParse(savedDate, null, DateTimeStyles.RoundtripKind, out DateTime utcDate))
        {
            // 2. Convert from UTC to the player's local time
            DateTime localDate = utcDate.ToLocalTime();

            // 3. Format it cleanly for UI text
            saveDateText.text = localDate.ToString("g");
        }
    }
}
