using DG.Tweening;
using UnityEngine;

public class SaveButton : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private RectTransform saveCompletedTextTransform;
    [SerializeField] private SaveSlotsContainer saveSlotsContainer;
    [SerializeField] private NewSavePopup newSavePopup;

    private void Start()
    {
        // setup the saveSlotsController so the slots can overwrite the existing saves
        saveSlotsContainer.Setup(Save);

        saveCompletedTextTransform.gameObject.SetActive(false);
    }

    public void OpenSaveSlotsContainer()
    {
        gameManager.TimeController.HandlePlay();
        saveSlotsContainer.Open(() => gameManager.TimeController.HandlePlay());
    }

    public void NewSave()
    {
        newSavePopup.Open(Save);
    }

    private void Save(string saveName)
    {
        gameManager.SavePlanet(saveName);

        SaveManager.SaveCompleted -= EnableButton;
        SaveManager.SaveCompleted += EnableButton;

        gameObject.SetActive(false);
    }

    private void EnableButton()
    {
        gameObject.SetActive(true);
        SaveManager.SaveCompleted -= EnableButton;

        saveCompletedTextTransform.gameObject.SetActive(true);
        saveCompletedTextTransform.DOLocalMoveY(350f, 0.5f).SetUpdate(true).OnComplete(() => RepositionSaveCompletedText());

        // refresh the saveSlotsController so the slots can overwrite the existing saves
        saveSlotsContainer.Clear();
        saveSlotsContainer.Setup(Save);
    }

    private void RepositionSaveCompletedText()
    {
        saveCompletedTextTransform.gameObject.SetActive(false);
        saveCompletedTextTransform.DOLocalMoveY(200f, 0f);
    }
}
