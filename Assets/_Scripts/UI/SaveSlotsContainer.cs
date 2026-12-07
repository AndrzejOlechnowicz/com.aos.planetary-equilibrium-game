using DG.Tweening;
using System;
using UnityEngine;

public class SaveSlotsContainer : MonoBehaviour
{
    [SerializeField] private RectTransform slotsContent;
    [SerializeField] private SaveSlotButton slotButtonPrefab;

    private SaveMetadata[] slotsMeta;

    private Action<string> callback;
    private Action onClose;
    private int initialCount;

    private void Awake()
    {
        transform.localScale = Vector3.zero;
        gameObject.SetActive(false);
        initialCount = slotsContent.childCount;
    }

    public void Setup(Action<string> callback)
    {
        this.callback = callback;

        var saves = SaveManager.GetSlotsMeta();

        slotsMeta = saves;
        
        foreach (var slot in slotsMeta)
        {
            if(slot != null)
            {
                var slotButton = Instantiate(slotButtonPrefab, slotsContent);
                slotButton.Setup(slot, callback);
            }
        }
    }

    public void Open(Action onClose = null)
    {
        this.onClose = onClose;
        gameObject.SetActive(true);
        transform.DOScale(1, 0.25f).SetEase(Ease.Flash).SetUpdate(true);
    }

    public void Close()
    {
        transform.DOScale(0, 0.05f).OnComplete(() => gameObject.SetActive(false)).SetUpdate(true);
        if(onClose != null)
        {
            onClose?.Invoke();
            onClose = null;
        }
    }

    public void Clear()
    {
        for(int i = initialCount; i < slotsContent.childCount; i++)
        {
            var child = slotsContent.GetChild(i);
            // deactivate first so Unity's Layout Group immediately ignores it
            child.gameObject.SetActive(false);
            // destroy the gameObject
            Destroy(child.gameObject);
        }
    }
}
