using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class PermanentUI : MonoBehaviour
{
    //Player stats
    public int coins = 0;
    public int health = 5;
    public TextMeshProUGUI coinText;
    public TextMeshProUGUI healthAmount;

    public static PermanentUI perm;

    private void Start()
    {
        DontDestroyOnLoad(gameObject);      
        //singleton
        if (!perm)
        {
            perm = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    public void Reset()
    {
        health = 5;
        healthAmount.text = health.ToString();
        coins = 0;
        coinText.text = coins.ToString();
    }
}
