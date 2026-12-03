using UnityEngine;

public class ShopPanel : MenuPanel
{
    void OnEnable()
    {
        ShopUI.Tampil(this);
    }

    void OnDisable()
    {
        ShopUI.Sembunyi();
    }

    public void Kembali()
    {
        if (MenuNavigator.Instance != null) MenuNavigator.Instance.Kembali();
    }
}