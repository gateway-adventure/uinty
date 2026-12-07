using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

public class DeselectKeyboard : MonoBehaviour
{
    [SerializeField] private InputAction clickAction;
    [SerializeField] private GraphicRaycaster raycaster;
    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private Camera uiCamera;
    public VirtualKeyboardsManager virtualKeyboardsManager;
    public LinkedInputFields linkedInputFields;

    private void OnEnable()
    {
        clickAction.Enable();
        clickAction.performed += OnClickPerformed;
    }

    private void OnDisable()
    {
        clickAction.performed -= OnClickPerformed;
        clickAction.Disable();
    }

private void OnClickPerformed(InputAction.CallbackContext ctx)
{
    Vector2 screenPos = GetPointerPosition(ctx);
    if (screenPos == Vector2.zero)
    {
        Debug.LogWarning("No valid pointer position detected.");
        return;
    }

    PointerEventData pointerData = new PointerEventData(eventSystem)
    {
        position = screenPos
    };

    List<RaycastResult> results = new List<RaycastResult>();
    raycaster.Raycast(pointerData, results);

    foreach (RaycastResult result in results)
    {
        GameObject hitObject = result.gameObject;
        if (hitObject.CompareTag("Virtual Keyboard"))
        {
         //   Debug.Log("UI Virtual Keyboard clicked: " + hitObject.name);
            return;
        }
    }

 //   linkedInputFields.Clear();
    virtualKeyboardsManager.DeactivateKeyboard();
   // virtualKeyboardsManager.inputKeyboardRedirect.OnCustomDeselect?.Invoke();
    eventSystem.SetSelectedGameObject(null);

    Debug.Log("Click did not hit any UI element with tag 'Virtual Keyboard'.");
}

private Vector2 GetPointerPosition(InputAction.CallbackContext ctx)
{
    if (ctx.control?.device is Pointer pointer)
    {
        return pointer.position.ReadValue();
    }

    if (Mouse.current != null)
    {
        return Mouse.current.position.ReadValue();
    }
    
    if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
    {
        return Touchscreen.current.primaryTouch.position.ReadValue();
    }
    
    return Vector2.zero;
}

}