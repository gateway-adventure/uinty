using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;

public class DynamButtonRef : MonoBehaviour
{
    public bool runOnStart;
    public bool runButton;
    public DynamRef dynamRef;
    public List<GameObject> gameObjects;
    public List<TMP_InputField> inputFields;
    public List<Image> images;
    public List<Texture2D> textures;
    public List<Button> buttons;
   // public List<TextReference> textReferences0;
   // public List<TextReference> textReferences1;
    public List<TMP_Text> tmpTexts0;
    public List<TMP_Text> tmpTexts1;
    public List<String> strings;

    private void Start()
    {


        if (runButton)
        {
            buttons[0].onClick.Invoke();
        }
        else
        {


            if (runOnStart)
            {
                if (inputFields != null && inputFields.Count > 0)
                {
                    dynamRef.inputFields = inputFields;
                }
                if (gameObjects != null && gameObjects.Count > 0)
                {
                    dynamRef.gameObjects = gameObjects;
                }
                if (images != null && images.Count > 0)
                {
                    dynamRef.images = images;
                }
                if (textures != null && textures.Count > 0)
                {
                    dynamRef.textures = textures;
                }
                if (tmpTexts0 != null && tmpTexts0.Count > 0)
                {
                    dynamRef.tmpTexts0 = tmpTexts0;
                }
                if (tmpTexts1 != null && tmpTexts1.Count > 0)
                {
                    dynamRef.tmpTexts1 = tmpTexts1;
                }
                // if (textReferences0 != null && textReferences0.Count > 0)
                // {
                //     dynamRef.textReferences0 = textReferences0;
                // }
                // if (textReferences1 != null && textReferences1.Count > 0)
                // {
                //     dynamRef.textReferences1 = textReferences1;
                // }
                if (strings != null && strings.Count > 0)
                {
                    dynamRef.strings = strings;
                }

                if (buttons != null && buttons.Count > 0)
                {
                    buttons[0].onClick.Invoke();
                }
            }

        }
       


    }

  
    public void onClick()
    {
        if (inputFields != null && inputFields.Count > 0)
        {
            dynamRef.inputFields = inputFields;
        }
        if (gameObjects != null && gameObjects.Count > 0)
        {
            dynamRef.gameObjects = gameObjects;
        }
        if (images != null && images.Count > 0)
        {
            dynamRef.images = images;
        }
        if (textures != null && textures.Count > 0)
        {
            dynamRef.textures = textures;
        }
        if (tmpTexts0 != null && tmpTexts0.Count > 0)
        {
            dynamRef.tmpTexts0 = tmpTexts0;
        }
        if (tmpTexts1 != null && tmpTexts1.Count > 0)
        {
            dynamRef.tmpTexts1 = tmpTexts1;
        }
        // if (textReferences0 != null && textReferences0.Count > 0)
        // {
        //     dynamRef.textReferences0 = textReferences0;
        // }
        // if (textReferences1 != null && textReferences1.Count > 0)
        // {
        //     dynamRef.textReferences1 = textReferences1;
        // }
        if (strings != null && strings.Count > 0)
        {
            dynamRef.strings = strings;
        }
    }
}
