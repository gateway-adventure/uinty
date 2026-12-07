using TMPro;
using UnityEngine;

public class SettingsManager : MonoBehaviour
{
public VirtualKeyboardsManager virtualKeyboardsManager;

   public void SetHideKeyboardForAll(bool b)
    {

        Debug.Log($"Hide keyboard: {b}");
        
        // Pass true to include inactive objects
        TMP_InputField[] inputFields = FindObjectsOfType<TMP_InputField>(true); 
        
        foreach (var field in inputFields)
        {
           field.shouldHideMobileInput = b;
            field.shouldHideSoftKeyboard = b;
        }
    }


// public void checkifloaded()
//     {
//         if (!virtualKeyboardsManager.loaded)
//         {
//             virtualKeyboardsManager.ControlledStart();
            
//         }
//     }
}
