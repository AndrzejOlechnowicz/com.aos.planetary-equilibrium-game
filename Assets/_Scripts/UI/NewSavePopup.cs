using DG.Tweening;
using System;
using TMPro;
using UnityEngine;

public class NewSavePopup : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI inputText;

    private Action<string> saveCallback;

    private void Awake()
    {
        gameObject.SetActive(false);
    }

    public void Save()
    {
        string saveName = inputText.text;

        saveCallback?.Invoke(saveName);

        Close();
    }

    public void Open(Action<string> callback)
    {
        saveCallback = callback;

        gameObject.SetActive(true);
        transform.DOScale(1, 0.25f).SetEase(Ease.Flash).SetUpdate(true);
    }

    public void Close()
    {
        transform.DOScale(0, 0.1f).OnComplete(() => gameObject.SetActive(false)).SetUpdate(true);
    }
}
