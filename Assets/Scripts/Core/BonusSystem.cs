using System;
using Microsoft.Unity.VisualStudio.Editor;
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class BonusSystem : NetworkBehaviour
{
    enum BonusType
    {
        NoBonus,
        BonusDiceNumber,
        BonusDiceRoll,
        BonusPawnStep
    }

    public BonusBackground bonusBackground;

    public static BonusSystem Instance;
    private BonusType bonus = BonusType.NoBonus;
    private int diceNumber = 0;
    private bool extraDiceRoll = true;
    private static int BONUSSTEP = 4;
    private int moveCounter = 0;
    private string bonusName = "";
    private string bonusDescription = "";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void resetMoveCount()
    {
        moveCounter = 1;
    }


    public bool addMoveCounter()
    {
        if (moveCounter < 4)
        {
            moveCounter++;
        }
        else
        {
            resetMoveCount();
            return true;
        }
        return false;
    }

    [ClientRpc]
    public void changeBonusClientRpc(int bonus)
    {
        resetAllBonus();

        switch (bonus)
        {
            case (int)BonusType.BonusDiceNumber:
                SetBonusDiceNumberUIText();
                break;
            case (int)BonusType.BonusDiceRoll:
                SetBonusDiceRollUIText();
                break;
            case (int)BonusType.BonusPawnStep:
                SetBonusPawnStepUIText();
                break;
            default:
                break;
        }

        SetBonus(bonus);
        Debug.Log("O Bônus da vez é: " + bonus);
    }

    public void SetBonus(int bonus)
    {
        this.bonus = (BonusType)bonus;
    }

    private void SetBonusDiceNumberUIText()
    {
        bonusName = "Jogada Bonus";
        bonusDescription = "Adiciona +2 Ao Dado, sendo o\nmáximo de 6";

        diceNumber = 2;
    }

    public int applyBonusDiceNumberToRoll(int roll)
    {
        if (bonus == BonusType.BonusDiceNumber)
        {
            Debug.Log("Original: " + Convert.ToString(roll));

            int sum = roll + diceNumber;

            if (roll == 6 || sum > 6)
            {
                return 6;
            }
            else
            {
                return sum;
            }
        }
        return roll;
    }

    private void SetBonusDiceRollUIText()
    {
        bonusName =  "Jogada Adicional";
        bonusDescription = "Pode jogar o dado novamente\ncaso não consiga mover \nnenhum peão";

        extraDiceRoll = true;
    }

    public void resetAllBonus()
    {
        diceNumber = 0;
        extraDiceRoll = false;
    }

    public int getBonusDiceNumber()
    {
        return diceNumber;
    }

    public bool isExtraDiceRoll(int diceRollCounter)
    {
        Debug.Log("Dice Roll Counter: " + diceRollCounter.ToString());
        Debug.Log("Extra dice roll  : " + extraDiceRoll.ToString());

        if (bonus == BonusType.BonusDiceRoll)
        {
            if (extraDiceRoll && diceRollCounter <= 1)
            {
                Debug.Log("Joga novamente o dado");
                return true;
            }
            else
            {
                Debug.Log("Não joga o dado novamente");
                extraDiceRoll = true;
                return false;
            }
        }
        return false;
    }

    private void SetBonusPawnStepUIText()
    {
        bonusName = "Movimento Adicional";
        bonusDescription = "Se movimenta +4 casas, não conta\ncomo bônus ao dado";
    }

    public int applyExtraStepForPawn(int steps)
    {
        if (bonus == BonusType.BonusPawnStep)
        {
            Debug.Log("Previous Step" + steps);
            return steps + BONUSSTEP;
        }
        else
        {
            return steps;
        }
    }

    public string getBonusName()
    {
        return bonusName;
    }

    public string getBonusDescription()
    {
        return bonusDescription;
    }

    public int getMoveCounter()
    {
        return moveCounter;
    }

    public int currentBonus()
    {
        return (int)bonus;
    }
}