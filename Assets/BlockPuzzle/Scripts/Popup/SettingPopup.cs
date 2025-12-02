/*
 * Created on 2023
 *
 * Copyright (c) 2023 dotmobstudio
 * Support : dotmobstudio@gmail.com
 */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PopUpFrameWork;
using UnityEngine.UI;

public class SettingPopup : Popup
{

    [SerializeField]
    private Sprite on;
    [SerializeField]
    private Sprite off;
    [SerializeField]
    private Image musicIcon;
    [SerializeField]
    private Image soundIcon;

    [SerializeField]
    private Sprite music_on;
    [SerializeField]
    private Sprite music_off;

    [SerializeField]
    private Sprite sound_on;
    [SerializeField]
    private Sprite sound_off;
    



    [SerializeField] private string rateURL = "market://details?id=";


    private void Start()
    {
        musicIcon.sprite = (GameManager.Instance.GetGameSetting.muteMusic) ? music_off : music_on;
        soundIcon.sprite = (GameManager.Instance.GetGameSetting.muteSound) ? sound_off : sound_on;
    }

    public void OnEventMusic()
    {
        GameManager.Instance.GetGameSetting.muteMusic = !GameManager.Instance.GetGameSetting.muteMusic;
        musicIcon.sprite = (GameManager.Instance.GetGameSetting.muteMusic) ? music_off : music_on;

        GameManager.Instance.SaveSetting();
        SoundManager.Instance.MuteSource(false);
    }

    public void OnEventSound()
    {
        GameManager.Instance.GetGameSetting.muteSound = !GameManager.Instance.GetGameSetting.muteSound;
        soundIcon.sprite = (GameManager.Instance.GetGameSetting.muteSound) ? sound_off : sound_on;

        GameManager.Instance.SaveSetting();
        SoundManager.Instance.MuteSource(true);
    }
   
}
