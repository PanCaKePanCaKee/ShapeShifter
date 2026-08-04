using UnityEngine;
using TMPro;

namespace ShapeShifter;

public static class UI
{
    private static TextMeshPro pageText;
    private static TextMeshPro leftArrow;
    private static TextMeshPro rightArrow;

    public static void Initialize(PlayerCustomizationMenu menu, int totalPages, int currentPage)
    {
        var template = UnityEngine.Object.FindObjectOfType<TextMeshPro>();
        if (template == null)
        {
            ShapeShifterPlugin.Logger.LogWarning("UI Initialize failed: Could not find a TextMeshPro template.");
            return;
        }

        pageText = CreateTextObject(template, menu.transform, new Vector3(3f, 1.9f, -3f), 4f);
        
        leftArrow = CreateTextObject(template, menu.transform, new Vector3(1.85f, -0.15f, -3f), 10f);
        leftArrow.text = "◀";

        rightArrow = CreateTextObject(template, menu.transform, new Vector3(4.15f, -0.15f, -3f), 10f);
        rightArrow.text = ">";

        UpdatePage(currentPage, totalPages);
    }

    private static TextMeshPro CreateTextObject(TextMeshPro template, Transform parent, Vector3 localPosition, float fontSize)
    {
        var go = new GameObject("ShapeShifterUI_Text");
        
        go.layer = LayerMask.NameToLayer("UI");
        
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        
        var tmp = go.AddComponent<TextMeshPro>();
        
        if (template != null)
        {
            tmp.font = template.font;
            tmp.fontSharedMaterial = template.fontSharedMaterial;
            
            var tmpRenderer = tmp.GetComponent<MeshRenderer>();
            if (tmpRenderer != null)
            {
                tmpRenderer.sortingLayerName = "UI";
                tmpRenderer.sortingOrder = 3000; 
            }
        }
        
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = fontSize; 
        tmp.color = Color.white; 
        
        return tmp;
    }

    public static void UpdatePage(int currentPage, int totalPages)
    {
        if (pageText != null)
        {
            if (currentPage == 0)
            {
               
                pageText.text = "Unsaved Outfit";
            }
            else
            {
                pageText.text = $"Outfit {currentPage} / {totalPages - 1}";
            }
        }
    }
}
