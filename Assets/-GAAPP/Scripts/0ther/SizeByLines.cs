using UnityEngine;

public class SizeByLines : MonoBehaviour
{
    
    public int line;
    public Text2Field text2Field;
  public RectTransform rectTransform;


  public void UpdateSize()
    {
       print(100*text2Field.LineCount);
        if (line != text2Field.LineCount)
        {
              rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,100*text2Field.LineCount);
              text2Field.LineCount = line;
         }
        }

         public void UpdateSizestart(int i)
    {
       print(100*text2Field.LineCount);
        if (line != i)
        {
              rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,100*i);
              text2Field.LineCount = line;
         }
        }
      
}
