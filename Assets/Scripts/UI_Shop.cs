using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class UI_Shop : MonoBehaviour
{
    public PlayerStats stats;
    public GameObject shopPanel;
    public TMP_Text feedBackText;
    public int healCost = 10;
    public int healAmount = 2;
    public int upgradeHealthCost = 5000;
    public int uppercutCost = 900;
    public int targetDashCost = 500;
    public int stabCost = 1500;
    public Button stabButton;
    public Button uppercutButton;
    public Button targetDashButton;
    private bool isShopOpen = false;
    void Start()
    {
        if(stats == null) stats = GetComponent<PlayerStats>();
        if(shopPanel != null) shopPanel.SetActive(false);
    }

    public void BuyStab()
    {
        if (stats.hasStab)
        {
            ShowFeedBackText("ya tienes stab tarado");
            return;
        }

        if (stats.SpendCoins(stabCost))
        {
            stats.UnlockStab();
            if(stabButton != null) stabButton.interactable = false;
            ShowFeedBackText("Stab Desbloqueado!");
        }
        else
        {
            ShowFeedBackText("insuficientes orbes");
        }
        
    }

    public void BuyUppercut()
    {
        if (stats.hasUpperCut)
        {
            ShowFeedBackText("Ya tienes Uppercut menso");
            return;
        }

        if (stats.SpendCoins(uppercutCost))
        {
            stats.UnlockUppercut();
            if (uppercutButton != null) uppercutButton.interactable = false;
            ShowFeedBackText("Uppercut Desbloqueado!");
        }
        else
        {
            ShowFeedBackText("insuficientes orbes");
        }
    }

    public void BuyTargetDash()
    {
        if (stats.hasTargetDash)
        {
            ShowFeedBackText("ya tienes dash genio");
        }

        if (stats.SpendCoins(targetDashCost))
        {
            stats.UnlockTargetDash();
            if (targetDashButton != null) targetDashButton.interactable = false;
            ShowFeedBackText("Target dash Desbloqueado!");
        }
        else
        {
            ShowFeedBackText("insuficientes orbes");
        }
    }

    
    
    
    
    public void OpenShop()
    {
        
        isShopOpen = !isShopOpen;
        shopPanel.SetActive(isShopOpen);

        if (isShopOpen)
        {
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (feedBackText != null) feedBackText.text = "";

        }

        else
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }



    public void BuyHeal()
    {
        if (stats.CurrentHealth >= stats.MaxHealth)
        {
            ShowFeedBackText("vida al maximo");
            return;
        }

        if (stats.SpendCoins(healCost))
        {
            stats.Heal(healAmount);
            ShowFeedBackText("vida Restaurada");    
        }
        else
        {
            ShowFeedBackText("insuficientes orbes");
        }
        
        
    }
    
    public void BuyMaxHealthUpgrade()
    {
        if (stats.SpendCoins(upgradeHealthCost))
        {
            stats.TryUpgradeMaxHealth();
            ShowFeedBackText("Vida maxima Mejorada");
        }
        else
        {
            ShowFeedBackText("insuficientes orbes");
        }
    }

    private void ShowFeedBackText(string message)
    {
        if(feedBackText != null) feedBackText.text = message;
    }

    public void OnToggleShop(InputAction.CallbackContext context)
    {
        if (!context.performed)
        {
            OpenShop();
        }
    }
    
    
}
