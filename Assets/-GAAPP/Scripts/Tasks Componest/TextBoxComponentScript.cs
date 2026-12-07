using TMPro;
//using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UI;

public class TextBoxComponentScript : MonoBehaviour, InTaskComponent
{

    public Local localDataBase;
  public   TaskComponentScript taskComponentScript;

     public Slider slider;
     public GameObject sliderg;
    public TMP_Text text;
    public TMP_Text placeholder;
     public TMP_InputField fildtext;
    //public SizeByLines sizeByLines;
    public ContentSizeFitter contentSizeFitter;
 
    public TMP_InputField ID_TMP;
    public GameObject editBar;
    public GameObject Cover;

   /// <summary>
   public string ID ;
   /// </summary>
    public void EditOn()
    {
        sliderg.SetActive(true);
        Cover.SetActive(false);
        editBar.SetActive(true);
    }
    public void EditOff()
    {
        Cover.SetActive(true);
        sliderg.SetActive(false);
        editBar.SetActive(false);

    }

 

    public void Delete()
    {
        localDataBase.TC_TextBox_Delete(ID);
        localDataBase.TC_TextBox_Delete_in_Task(ID);
      
          
    }

    /// <summary>Detaches this TextBox component from the active task without deleting its data.</summary>
    public void Remove()
    {
        localDataBase.TC_TextBox_Delete_in_Task(ID);
    }

   public void SizeText()
    {
      placeholder.fontSize = slider.value;
       text.fontSize = slider.value;
    }


      string InTaskComponent.GetID()
    {
         return ID;
    }


    public void SingleLine()
    {
      

  fildtext.lineType = TMP_InputField.LineType.SingleLine;
    }

        public void MultiLineNewline()
    {
       fildtext.lineType = TMP_InputField.LineType.MultiLineNewline;
       //.LineType.MultiLineSubmit;
    }







}
