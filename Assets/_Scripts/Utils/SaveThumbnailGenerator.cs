using UnityEngine;

public class SaveThumbnailGenerator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera targetCamera;

    [Header("Thumbnail Settings")]
    [SerializeField] private int thumbnailWidth = 512;
    [SerializeField] private int thumbnailHeight = 512;
    [Range(1, 100)]
    [SerializeField] private int jpgQuality = 85;

    public byte[] CaptureSaveThumbnailJpg()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null)
        {
            Debug.LogError("SaveThumbnailGenerator: No camera found to capture thumbnail.");
            return null;
        }

        int fullWidth = Screen.width;
        int fullHeight = Screen.height;

        int cropWidth = Mathf.Min(thumbnailWidth, fullWidth);
        int cropHeight = Mathf.Min(thumbnailHeight, fullHeight);

        // 1. Store original camera settings
        RenderTexture previousTarget = targetCamera.targetTexture;
        int previousCullingMask = targetCamera.cullingMask;

        // 2. Exclude the "UI" layer
        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer != -1)
        {
            targetCamera.cullingMask &= ~(1 << uiLayer);
        }

        // 3. Render camera directly (bypasses Screen Space - Overlay Canvases)
        RenderTexture fullRT = RenderTexture.GetTemporary(fullWidth, fullHeight, 24, RenderTextureFormat.ARGB32);
        targetCamera.targetTexture = fullRT;
        targetCamera.Render();

        // 4. Read centered pixels into a temporary Texture2D
        RenderTexture.active = fullRT;
        Texture2D croppedTexture = new Texture2D(cropWidth, cropHeight, TextureFormat.RGB24, false);

        int startX = (fullWidth - cropWidth) / 2;
        int startY = (fullHeight - cropHeight) / 2;

        croppedTexture.ReadPixels(new Rect(startX, startY, cropWidth, cropHeight), 0, 0);
        croppedTexture.Apply();

        // 5. Restore camera and release RenderTexture
        targetCamera.targetTexture = previousTarget;
        targetCamera.cullingMask = previousCullingMask;
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(fullRT);

        // 6. Encode to JPG and immediately destroy the native Texture2D
        byte[] jpgBytes = croppedTexture.EncodeToJPG(jpgQuality);
        Destroy(croppedTexture);

        return jpgBytes;
    }
}