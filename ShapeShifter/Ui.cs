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

        var poolablePlayer = menu.GetComponentInChildren<PoolablePlayer>(true);
        if (poolablePlayer == null)
        {
            ShapeShifterPlugin.Logger.LogWarning("UI Initialize failed: Could not find a PoolablePlayer anchor.");
            return;
        }

        var anchor = poolablePlayer.transform;
        pageText = CreateTextObject(
            template,
            anchor,
            new Vector3(0f, 1.5f, -3f),
            4f
        );
        
        leftArrow = CreateClickableArrow(template, anchor, new Vector3(-1.15f, -0.15f, -3f), "<", 10f, () => {
            Patches.ChangePageDelta(-1, menu);
        });

        rightArrow = CreateClickableArrow(template, anchor, new Vector3(1.15f, -0.15f, -3f), ">", 10f, () => {
            Patches.ChangePageDelta(1, menu);
        });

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

    private static TextMeshPro CreateClickableArrow(TextMeshPro template, Transform parent, Vector3 localPosition, string text, float fontSize, System.Action onClick)
    {
        var tmp = CreateTextObject(template, parent, localPosition, fontSize);
        tmp.text = text;

        var go = tmp.gameObject;

        var collider = go.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(0.8f, 0.8f);
        collider.isTrigger = true; 

        var button = go.AddComponent<PassiveButton>();
        
        
        button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        button.OnMouseOver = new UnityEngine.Events.UnityEvent();
        button.OnMouseOut = new UnityEngine.Events.UnityEvent();
        button.OnClick.AddListener((UnityEngine.Events.UnityAction)onClick);
        button.enabled = true;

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
