using System;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class BonusUI : MonoBehaviour
{

    public static BonusUI Instance;
    public TMP_Text bonusNameTxt;
    public TMP_Text bonusDescription;
    public Image BonusBackground;

    private void Awake()
    {
        Instance = this;
    }

    public void SetBonusUI(string name, string description)
    {
        bonusNameTxt.text = name;
        bonusDescription.text = description;
    }
}
