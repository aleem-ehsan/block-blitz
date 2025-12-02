using ScreenFrameWork;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class TutorialManager : SingletonComponent<TutorialManager>
{
    [SerializeField]
    private GameObject handObject;
    [SerializeField]
    private Vector3 from, to;
    [SerializeField]
    private bool isUpdate = false;
    [SerializeField]
    private float smoothSpeed = 1;


    [SerializeField]
    private List<TutorialBoardData> tutorialBoardDatasClassic = new List<TutorialBoardData>();
    [SerializeField]
    private List<TutorialBoardData> tutorialBoardDatasHexa = new List<TutorialBoardData>();
    private Vector3 velocity = Vector3.zero;

    private int classicIndex = 0;
    private int hexaIndex = 0;
    public void ActiveTutorialClassic()
    {
        if (classicIndex > tutorialBoardDatasClassic.Count - 1)
        {
            //Complete Tutorial 
            GameManager.Instance.GetGameSetting.tutorialClassic = false;
            GameManager.Instance.SaveSetting();
            PieceManager.Instance.VisiblePiecesInGame(false);
            PieceManager.Instance.CreateNewPieces(true, null);
            handObject.SetActive(false);
           GameManager.Instance.VisibleButton(true);
            return;
        }
        handObject.SetActive(true);
        GameManager.Instance.VisibleButton(false);
        tutorialBoardDatasClassic[classicIndex].Setup();
        classicIndex++;
        GameManager.Instance.ReturnHome += ReturnHome;
    }

    private void ReturnHome()
    {
        classicIndex = 0;
        hexaIndex = 0;
        handObject.SetActive(false);
        isUpdate = false;
    }

    public void ActiveTutorialHexa()
    {
        if (hexaIndex > tutorialBoardDatasHexa.Count - 1)
        {
            //Complete Tutorial 
            GameManager.Instance.GetGameSetting.tutorialHexa = false;
            GameManager.Instance.SaveSetting();
            PieceManager.Instance.VisiblePiecesInGame(false);
            PieceManager.Instance.CreateNewPieces(true, null);
            handObject.SetActive(false);
            GameManager.Instance.VisibleButton(true);
            return;
        }
        handObject.SetActive(true);
        GameManager.Instance.VisibleButton(false);
        tutorialBoardDatasHexa[hexaIndex].Setup();
        hexaIndex++;
    }

    public void MoveHand(Vector3 from, Vector3 to)
    {
        handObject.transform.position = to;
        this.from = from;
        this.to = to;
        isUpdate = true;
    }

    

    private void Update()
    {
        if (!isUpdate) return;
        handObject.transform.position = Vector3.SmoothDamp(handObject.transform.position, to, ref velocity, smoothSpeed);
        float dst = Vector3.Distance(handObject.transform.position, to);
        if (dst <= 0.5f)
        {
            handObject.transform.position = from;
        }
    }

}
