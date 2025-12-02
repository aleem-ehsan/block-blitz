/*
 * Created on 2023
 *
 * Copyright (c) 2023 dotmobstudio
 * Support : dotmobstudio@gmail.com
 */
using System;
using UnityEngine;
using Gley.MobileAds;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

public class GoogleMobileAdsScript : MonoBehaviour
{

  
    public static GoogleMobileAdsScript instance;

    public void Start()
    {

        instance = this;

        API.Initialize(OnInitialized);



    }

    private void OnInitialized()
    {
        API.ShowBanner(BannerPosition.Bottom, BannerType.Adaptive);

        if (!API.GDPRConsentWasSet())
        {
            API.ShowBuiltInConsentPopup(ClosePop);
        }
    }

    private void ClosePop()
    {
        
    }

    public void ShowInterstitial()
    {

        if (API.IsInterstitialAvailable())
        {
            API.ShowInterstitial();
        }
        else
        {
            MonoBehaviour.print("Interstitial is not ready yet");
        }

    }

    private void OnApplicationPause(bool pause)
    {
        if (pause == false)
        {
            API.ShowAppOpen();
        }
    }


    public void ShowBanner()
    {
        API.ShowBanner(BannerPosition.Bottom, BannerType.Adaptive);
    }

   
}
