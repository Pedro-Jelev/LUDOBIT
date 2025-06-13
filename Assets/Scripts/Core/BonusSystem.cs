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
    private bool extraDiceRoll = false;
    private static int BONUSSTEP = 4;
    private int roll = 1;
    private int moveCounter = 0;

    private string bonusName = "";
    private string bonusDescription = "";

    private void Awake()
    {
        Instance = this;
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

        //bonusBackground.changeSprite(moveCount - 1);

        return false;
    }

    [ClientRpc]
    public void changeBonusClientRpc(int bonus)
    {
        resetAllBonus();

        switch (bonus)
        {
            case (int)BonusType.BonusDiceNumber:
                bonusDiceNumber();
                break;
            case (int)BonusType.BonusDiceRoll:
                bonusDiceRoll();
                break;
            case (int)BonusType.BonusPawnStep:
                bonusPawnStep();
                break;
            default:
                break;
        }
        Debug.Log("O Bônus da vez é: " + bonus);
    }

    private void bonusDiceNumber()
    {
        bonusName = "Jogada Bonus";
        bonusDescription = "Adiciona +2 Ao Dado, sendo o\nmáximo de 6";

        diceNumber = 2;
    }

    public int applyBonusDiceNumberToRoll(int roll)
    {
        if (bonus == BonusType.BonusDiceNumber)
        {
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

    private void bonusDiceRoll()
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

    public bool isExtraDiceRoll()
    {
        if (extraDiceRoll && roll == 1)
        {
            roll--;
            return true;
        }

        roll = 1;
        return false;
    }

    private void bonusPawnStep()
    {
        bonusName = "Movimento Adicional";
        bonusDescription = "Se movimenta +4 casas, não conta\ncomo bônus ao dado";
    }

    public int applyExtraStepForPawn(int steps)
    {
        if (bonus == BonusType.BonusPawnStep)
        {
            return (steps + BONUSSTEP);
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