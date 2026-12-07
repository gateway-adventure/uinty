using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DynamRef : MonoBehaviour
{
    public List<GameObject> gameObjects;
    public List<TMP_InputField> inputFields;
    public List<Image> images;
    public List<Texture2D> textures;
    public List<Button> buttons;
    public List<TMP_Text> tmpTexts0;
    public List<TMP_Text> tmpTexts1;
    // public List<TextReference> textReferences0;
    // public List<TextReference> textReferences1;
    public List<String> strings;

    public void deleteDynrefGameObject()
    {
        Destroy(gameObjects[0]);
    }
     public void deleteGameObject(GameObject g)
    {
        Destroy(g);
    }


 public void DebugString(String s)
    {
        Debug.Log(s);
    }


}
