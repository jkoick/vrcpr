using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; // Added for Button
using TMPro;

/// <summary>
/// Used to update the buttons in the Scene menu selection window
/// </summary>
public class SceneButtonControl : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI textUi;
    [SerializeField]
    private string buttonValue = "";

    private Button btnComp;
    private Image destImage;
    
    // Modern Dark Mode Colors
    private Color normalColor = new Color(0.1f, 0.1f, 0.1f, 0.6f); // Semi-transparent Dark Gray
    private Color selectedColor = new Color(0.0f, 0.4f, 0.8f, 0.9f); // Modern Blue/Teal
    private Color normalTextColor = new Color(0.9f, 0.9f, 0.9f, 1f); // Off-White
    private Color selectedTextColor = Color.white;

    private void Awake()
    {
        // Auto-find TextMeshProUGUI if missing
        if(!textUi)
            textUi = GetComponentInChildren<TextMeshProUGUI>();
        
        // Auto-wire Button listener
        btnComp = GetComponent<Button>();
        if (btnComp)
        {
            btnComp.onClick.RemoveListener(OnButtonClick); // Prevent double wiring
            btnComp.onClick.AddListener(OnButtonClick);
            Debug.Log($"SceneButtonControl: Wired up click listener on {gameObject.name}");
            
            // Get Image for coloring
            if (btnComp.targetGraphic != null)
                destImage = btnComp.targetGraphic as Image;
            else
                destImage = GetComponent<Image>();
        }
        else
        {
            Debug.LogError($"SceneButtonControl: No Button component found on {gameObject.name}");
        }

        if (string.IsNullOrEmpty(buttonValue) && textUi != null)
        {
            buttonValue = textUi.text;
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        // Initialize to normal state
        SetSelected(false);
    }

    public void UpdateText(string text, string value = null)
    {
        if (textUi != null)
            textUi.text = text;
        
        // Use provided value, or fallback to text if null
        buttonValue = !string.IsNullOrEmpty(value) ? value : text;
        
        gameObject.name = "Btn_" + buttonValue; // Helpful for debugging
        SetSelected(false); // Reset state when recycled or created
    }

    public void SetFont(TMP_FontAsset font)
    {
        if (textUi != null && font != null)
        {
            textUi.font = font;
        }
    }

    /// <summary>
    /// Triggers when you press the button of the specific scene name on the scene selection window
    /// </summary>
    public void OnButtonClick()
    {
        Debug.Log($"SceneButtonControl: Button Clicked! Value: '{buttonValue}'");

        if (buttonValue == null || buttonValue == string.Empty)
        {
            Debug.LogWarning("SceneButtonControl: Button value empty");
            return;
        }

        // Call the new method on SceneControl
        if (SceneControl.Instance != null)
        {
            SceneControl.Instance.OnOptionSelected(buttonValue);
        }
        else
        {
             Debug.LogError("SceneButtonControl: SceneControl.Instance is null!");
        }
    }

    public void SetSelected(bool isSelected)
    {
        if (destImage != null)
        {
            destImage.color = isSelected ? selectedColor : normalColor;
        }
        
        if (textUi != null)
        {
            textUi.color = isSelected ? selectedTextColor : normalTextColor;
            textUi.fontStyle = isSelected ? FontStyles.Bold : FontStyles.Normal;
        }
    }
    public void SetSummaryStyle()
    {
        // For summary, we want just plain text.
        // Disable the image background.
        if (destImage == null) destImage = GetComponent<Image>(); // Force check
        
        if (destImage != null)
        {
            destImage.enabled = false;
        }
        else
        {
            // Try enabling transparent color if image script missing?
            var img = GetComponent<Image>();
            if(img) img.enabled = false;
        }
        
        // Disable Button component to remove interactivity/raycast
        if (btnComp != null)
        {
            btnComp.enabled = false;
        }

        // Ensure text is visible/white and SMALLER and NO WRAPPING
        if (textUi != null)
        {
            textUi.color = Color.white;
            textUi.enableAutoSizing = false; // MUST disable this to enforce fontSize
            textUi.fontSize = 18; // Even smaller
            textUi.enableWordWrapping = false; // Prevent wrapping
            textUi.overflowMode = TextOverflowModes.Truncate; // Or Overflow? Truncate is safer than messy overflow.
            textUi.alignment = TextAlignmentOptions.Midline; 
        }
    }
}
