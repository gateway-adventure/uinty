using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Reflection helpers around Unity's internal Game View size API (GameView / GameViewSizes).
/// </summary>
internal static class GameViewSizeUtility
{
    private const string GameViewTypeName = "UnityEditor.GameView";
    private const string GameViewSizesTypeName = "UnityEditor.GameViewSizes";
    private const string GameViewSizeTypeName = "UnityEditor.GameViewSize";
    private const string GameViewSizeKindTypeName = "UnityEditor.GameViewSizeType";
    private const string FixedResolutionKind = "FixedResolution";

    private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly Assembly EditorAssembly = typeof(Editor).Assembly;
    private static readonly Type GameViewType = EditorAssembly.GetType(GameViewTypeName);
    private static readonly Type GameViewSizesType = EditorAssembly.GetType(GameViewSizesTypeName);
    private static readonly Type GameViewSizeType = EditorAssembly.GetType(GameViewSizeTypeName);
    private static readonly Type GameViewSizeKindType = EditorAssembly.GetType(GameViewSizeKindTypeName);

    /// <summary>
    /// Returns the Game View window, opening it if necessary.
    /// </summary>
    public static EditorWindow GetGameView()
    {
        return EditorWindow.GetWindow(GameViewType, false, null, false);
    }

    /// <summary>
    /// Forces the Game View to repaint (and therefore render a new frame in Edit Mode).
    /// </summary>
    public static void RepaintGameView()
    {
        EditorWindow gameView = GetGameView();
        if (gameView != null)
        {
            gameView.Repaint();
        }
    }

    /// <summary>
    /// Returns the currently selected size index in the Game View's resolution dropdown.
    /// </summary>
    public static int GetSelectedSizeIndex()
    {
        PropertyInfo property = GameViewType.GetProperty("selectedSizeIndex", AnyInstance);
        return property != null ? (int)property.GetValue(GetGameView()) : 0;
    }

    /// <summary>
    /// Selects a size index in the Game View's resolution dropdown.
    /// </summary>
    public static void SelectSize(int index)
    {
        EditorWindow gameView = GetGameView();
        MethodInfo callback = GameViewType.GetMethod("SizeSelectionCallback", AnyInstance);
        if (callback != null)
        {
            callback.Invoke(gameView, new object[] { index, null });
        }
        else
        {
            PropertyInfo property = GameViewType.GetProperty("selectedSizeIndex", AnyInstance);
            property?.SetValue(gameView, index);
        }

        gameView.Repaint();
    }

    /// <summary>
    /// Returns the index of a fixed resolution matching width/height, adding a custom size with the given label if none exists.
    /// </summary>
    public static int FindOrAddFixedSize(int width, int height, string label)
    {
        object group = GetCurrentGroup();
        int existingIndex = FindFixedSize(group, width, height);
        if (existingIndex >= 0)
        {
            return existingIndex;
        }

        object fixedKind = Enum.Parse(GameViewSizeKindType, FixedResolutionKind);
        object newSize = Activator.CreateInstance(GameViewSizeType, fixedKind, width, height, label);
        group.GetType().GetMethod("AddCustomSize", AnyInstance).Invoke(group, new[] { newSize });
        return GetTotalCount(group) - 1;
    }

    /// <summary>
    /// Removes every custom Game View size whose label starts with the given prefix.
    /// </summary>
    public static void RemoveSizesWithPrefix(string labelPrefix)
    {
        object group = GetCurrentGroup();
        MethodInfo getSize = group.GetType().GetMethod("GetGameViewSize", AnyInstance);
        MethodInfo removeSize = group.GetType().GetMethod("RemoveCustomSize", AnyInstance);
        PropertyInfo baseTextProperty = GameViewSizeType.GetProperty("baseText", AnyInstance);

        for (int index = GetTotalCount(group) - 1; index >= 0; index--)
        {
            object size = getSize.Invoke(group, new object[] { index });
            string baseText = baseTextProperty.GetValue(size) as string;
            if (!string.IsNullOrEmpty(baseText) && baseText.StartsWith(labelPrefix, StringComparison.Ordinal))
            {
                removeSize.Invoke(group, new object[] { index });
            }
        }
    }

    /// <summary>
    /// Returns the total number of sizes (built-in + custom) in the active Game View size group.
    /// </summary>
    public static int GetTotalSizeCount()
    {
        return GetTotalCount(GetCurrentGroup());
    }

    private static object GetCurrentGroup()
    {
        Type singletonType = typeof(ScriptableSingleton<>).MakeGenericType(GameViewSizesType);
        object sizesInstance = singletonType.GetProperty("instance").GetValue(null);
        return GameViewSizesType.GetProperty("currentGroup", AnyInstance).GetValue(sizesInstance);
    }

    private static int GetTotalCount(object group)
    {
        return (int)group.GetType().GetMethod("GetTotalCount", AnyInstance).Invoke(group, null);
    }

    private static int FindFixedSize(object group, int width, int height)
    {
        MethodInfo getSize = group.GetType().GetMethod("GetGameViewSize", AnyInstance);
        PropertyInfo widthProperty = GameViewSizeType.GetProperty("width", AnyInstance);
        PropertyInfo heightProperty = GameViewSizeType.GetProperty("height", AnyInstance);
        PropertyInfo kindProperty = GameViewSizeType.GetProperty("sizeType", AnyInstance);

        int total = GetTotalCount(group);
        for (int index = 0; index < total; index++)
        {
            object size = getSize.Invoke(group, new object[] { index });
            bool isFixed = kindProperty.GetValue(size).ToString() == FixedResolutionKind;
            if (isFixed && (int)widthProperty.GetValue(size) == width && (int)heightProperty.GetValue(size) == height)
            {
                return index;
            }
        }

        return -1;
    }
}
