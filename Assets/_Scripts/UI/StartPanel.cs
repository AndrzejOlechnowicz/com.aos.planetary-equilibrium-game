using UnityEngine;
using UnityEngine.UI;

public class StartPanel : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PlanetLoadingBlend loadingBlend;
    [SerializeField] private SaveSlotsContainer saveSlotsContainer;
    [SerializeField] private Button loadButton; 

    private void Start()
    {
        if (SaveManager.GetSlots().Length > 0)
        {
            saveSlotsContainer.Setup((value) => LoadSlot(value));
        }
        else
            loadButton.interactable = false;
    }

    public void StartBaking()
    {
        gameManager.NewPlanet();
        gameObject.SetActive(false);
        loadingBlend.StartBlend();
    }

    public void Load()
    {
        saveSlotsContainer.Open();
    }

    private void LoadSlot(string slotName)
    {
        gameManager.LoadPlanet(slotName);
        gameObject.SetActive(false);
        loadingBlend.StartBlend();
    }

    public void Quit()
    {
        Application.Quit();
    }
}
