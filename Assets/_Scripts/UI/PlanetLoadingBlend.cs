using System.Collections;
using TMPro;
using UI;
using UnityEngine;
using UnityEngine.UI;

public class PlanetLoadingBlend : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;

    [SerializeField] private CanvasGroupController canvasGroupController;
    [SerializeField] private TextMeshProUGUI loadingText;
    [SerializeField] private Image progressImage; 

    

    public void StartBlend()
    {
        GameManager.OnSimulationStart += Hide;
        loadingText.SetText("Finding suitable planet...");
        StartCoroutine(LoadingTextAnimCoro());
        StartCoroutine(ProgressBarAnimCoro());
    }

    private void OnDestroy()
    {
        GameManager.OnSimulationStart -= Hide;
    }

    private void Hide()
    {
        StopAllCoroutines();
        canvasGroupController.FadeIn(0.25f);
    }

    private IEnumerator ProgressBarAnimCoro()
    {
        while (gameManager.BakeProgress < 1)
        {
            yield return null;

            progressImage.fillAmount = gameManager.BakeProgress;
        }
    }

    private IEnumerator LoadingTextAnimCoro()
    {
        while (true) 
        {
            yield return new WaitForSecondsRealtime(0.25f);
            loadingText.SetText("Finding suitable planet");
            yield return new WaitForSecondsRealtime(0.25f);
            loadingText.SetText("Finding suitable planet.");
            yield return new WaitForSecondsRealtime(0.25f);
            loadingText.SetText("Finding suitable planet..");
            yield return new WaitForSecondsRealtime(0.25f);
            loadingText.SetText("Finding suitable planet...");
            yield return new WaitForSecondsRealtime(0.25f);
        }
    }
}
