/*
 * Created on 2023
 *
 * Copyright (c) 2023 dotmobstudio
 * Support : dotmobstudio@gmail.com
 */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IGameMode 
{
    GameMode GetGameMode();
    bool NextPiece();
    void Setup();
    void ActionPlacePiece();

    void ActionDestroyBlock();

    void Reset();

    void ReturnHome();
}
