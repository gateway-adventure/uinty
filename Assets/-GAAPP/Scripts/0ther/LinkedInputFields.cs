using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.UI;
using System;

public class LinkedInputFields : MonoBehaviour
{
    [Header("Assign all fields you want linked")]
    public List<TMP_InputField> fields = new List<TMP_InputField>();

    private bool isSyncing = false;





    public void Call()
    {
        foreach (var field in fields)
        {
            if (field != null)
            {
                field.onValueChanged.AddListener((string newText) => OnFieldChanged(field, newText));
                field.onSelect.AddListener((string _) => OnFieldFocused(field));
                field.onDeselect.AddListener((string _) => OnFieldDeselected(field));
            }
        }
        OnFieldChanged(fields[0],fields[0].text);
    }

    private void OnFieldChanged(TMP_InputField source, string newText)
    {
        if (isSyncing) return;
        isSyncing = true;

        foreach (var field in fields)
        {
            if (field != null && field != source)
            {
                field.SetTextWithoutNotify(newText);

                field.caretPosition = source.caretPosition;
                field.stringPosition = source.stringPosition;
                field.selectionAnchorPosition = source.selectionAnchorPosition;
                field.selectionFocusPosition = source.selectionFocusPosition;

                // ✅ Force redraw
                field.ForceLabelUpdate();
                field.Rebuild(CanvasUpdate.LatePreRender);
            }
        }

        isSyncing = false;
    }

    private void OnFieldFocused(TMP_InputField source)
    {
        foreach (var field in fields)
        {
            if (field != null && field != source)
            {
                field.caretPosition = source.caretPosition;
                field.stringPosition = source.stringPosition;
                field.selectionAnchorPosition = source.selectionAnchorPosition;
                field.selectionFocusPosition = source.selectionFocusPosition;

                field.ForceLabelUpdate();
                field.Rebuild(CanvasUpdate.LatePreRender);
            }
        }
    }

    private void OnFieldDeselected(TMP_InputField source)
    {
        Debug.Log($"Field {source.name} deselected");
    }



    public void Clear()
    {
       // fields[0].DeactivateInputField();
       //fields[1].DeactivateInputField();
       
         // fields[1]=null;
      


        int i =0;
         foreach(TMP_InputField f in fields)
         {
           // fields[i]=null;
           f.DeactivateInputField();
           i++;
         }
      
       fields[0]=null;


    }
}