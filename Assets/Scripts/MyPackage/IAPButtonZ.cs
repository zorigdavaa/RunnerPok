using System.Collections;
using System.Collections.Generic;
using ZKitSDK;
using UnityEngine;
using UnityEngine.UI;

public class IAPButtonZ : MonoBehaviour
{
    public ZkProduct product;
    public Button Button;
    // Start is called before the first frame update
    void Start()
    {
        if (Button == null)
        {
            Button = GetComponent<Button>();
        }
        Button.onClick.AddListener(BuyProduct);
    }

    // Update is called once per frame
    void BuyProduct()
    {
        ZKit.BuyProduct(product.ID, OnComplete);
    }

    private void OnComplete(bool success)
    {
        // StoreService has already handed out the content.
        if (!success) Debug.Log("Purchase was not completed: " + product.ID);
    }
}
