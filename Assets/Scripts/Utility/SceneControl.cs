using System.Collections;
using System.Collections.Generic; // Added for List
using Unity.XR.PXR;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Controls the logic of the Scene Selection Window
/// </summary>
public class SceneControl : MonoBehaviour
{
    private static SceneControl _instance;
    public static SceneControl instance
    {
        get => _instance;
        private set
        {
            if (_instance != null)
                Debug.LogWarning("Second attempt to get SceneControl");
            _instance = value;
        }
    }

    [SerializeField]
    [Tooltip("Controls the black screen fade in an dout")]
    private PXR_ScreenFade screenFade;// Control Black screen
    [SerializeField]
    [Tooltip("Animator of the menu scene selector")]
    private Animator menuAnim;
    [SerializeField]
    [Tooltip("Button Action Reference")]
    private InputActionReference sceneMenuButton;
    [SerializeField]
    [Tooltip("")]
    private GameObject sceneMenuObject;
    [SerializeField]
    [Tooltip("Menu offset placement")]
    private Vector3 menuOffset = new Vector3(0, 0, 3);
    [SerializeField]
    [Tooltip("Delay of the window opening and closing")]
    private float menuDelay = 3f;
    [SerializeField]
    [Tooltip("Text of the current scene for the menu")]
    private TextMeshProUGUI currentSceneTextUi;
    [SerializeField]
    [Tooltip("Prefab for the menu buttons. Please assign Assets/Prefabs/SceneButton.prefab")]
    private GameObject buttonPrefab;
    [SerializeField]
    [Tooltip("Back Button GameObject")]
    private GameObject backButton;
    [SerializeField]
    [Tooltip("Next Button GameObject")]
    private GameObject nextButton;

    // Workflow State
    public enum MenuStep { Language, Mode, Start, Type, Room, Person, Completed }
    private MenuStep currentStep = MenuStep.Language;
    
    private string selectedMode = "start"; // Changed default? "vr" or "ar"


    private string selectedType;
    private string selectedRoom;
    private string selectedPerson;
    
    // Current selection in the current step
    private string currentSelection;

    private float currTime;
    private Transform player;
    private bool menuOpen = false;

    // UI Elements for Dynamic Button Generation
    private Transform buttonContainer;
    private GameObject buttonTemplate;
    private List<GameObject> activeButtons = new List<GameObject>();

    private void Awake()
    {
        instance = this;
        // Check if action is assigned
        if (sceneMenuButton != null && sceneMenuButton.action != null)
             sceneMenuButton.action.started += OnPrimaryPressed;
             
        player = Camera.main.transform;
        
        // Ensure menu is NOT parented to player for smooth follow
        if (sceneMenuObject.transform.parent == player)
        {
            sceneMenuObject.transform.SetParent(null);
        }
        
        if(currentSceneTextUi != null)
             currentSceneTextUi.text = SceneManager.GetActiveScene().name;

        // Ensure LocalizationManager exists
        if (LocalizationManager.Instance == null)
        {
             // It will initialize itself in its Awake
             gameObject.AddComponent<LocalizationManager>();
        }
        
        // Ensure ScenarioManager exists
        if (ScenarioManager.Instance == null)
        {
             gameObject.AddComponent<ScenarioManager>();
        }
    }

    [SerializeField]
    [Tooltip("Layer to assign to the menu (default 5 = UI). Use this with an Overlay Camera.")]
    private int uiLayerIndex = 5;

    // Start is called before the first frame update
    void Start()
    {
        currTime = 0;
        InitializeMenuSystem();
        
        // Apply Layer to static UI
        if (sceneMenuObject != null) SetLayerRecursively(sceneMenuObject, uiLayerIndex);
        
        // Ensure menu is populated initially
        ShowStep(currentStep);
    }
    
    private void OnDestroy()
    {
        if (sceneMenuButton != null && sceneMenuButton.action != null)
            sceneMenuButton.action.started -= OnPrimaryPressed;
    }

    private void Update()
    {
        if(menuOpen)
        {
            currTime += Time.deltaTime;
        }
        
        // Lazy Follow Logic
        if (player != null && sceneMenuObject != null && menuOpen) 
        {
            // Calculate Target Position
            // Project Forward on Flat Plane (Y=0)
            Vector3 forward = player.forward;
            forward.y = 0; 
            forward.Normalize();
            
            // If looking straight up/down, keep last forward?
            if (forward == Vector3.zero) forward = player.up; 
            
            if (forward != Vector3.zero)
            {
                // Target Position: In front of camera, at camera height + offset
                Vector3 targetPos = player.position + forward * menuOffset.z + Vector3.up * menuOffset.y;
                
                // Rotation: Look at camera (but inverted, so it matches camera forward)
                Quaternion targetRot = Quaternion.LookRotation(forward);
                
                // Smooth Move (Lerp)
                float speed = 5.0f;
                sceneMenuObject.transform.position = Vector3.Lerp(sceneMenuObject.transform.position, targetPos, Time.deltaTime * speed);
                sceneMenuObject.transform.rotation = Quaternion.Slerp(sceneMenuObject.transform.rotation, targetRot, Time.deltaTime * speed);
            }
        }
    }

    /// <summary>
    /// When menu button is pressed on left or right controller
    /// </summary>
    /// <param name="cb"></param>
    public void OnPrimaryPressed(InputAction.CallbackContext cb)
    {
        menuOpen = !menuOpen;
        MenuToggle(menuOpen);
    }

    /// <summary>
    /// Menu logic
    /// </summary>
    /// <param name="menuStatus"></param>
    public void MenuToggle(bool menuStatus)
    {
        if (menuOpen)
        {
            if(menuAnim) menuAnim.SetTrigger("MenuOpen");
        }
        else
        {
            if(menuAnim) menuAnim.SetTrigger("MenuClose");
        }
    }

    public void MenuOn()
    {
        menuOpen = true;
        MenuToggle(menuOpen);
    }

    public void MenuOff()
    {
        if (currTime < menuDelay)
            return;

        currTime= 0;
        menuOpen = false;
        MenuToggle(menuOpen);
    }

    // --- Workflow Implementation ---

    private void InitializeMenuSystem()
    {
        Debug.Log("SceneControl: InitializeMenuSystem started.");
        // Find ButtonContainer and Template
        if (sceneMenuObject != null)
        {
            Transform container = sceneMenuObject.transform.Find("ButtonContainer"); // Adjusted path based on prefab structure
            // If not found directly, try recursive search or assume checking children
            if (container == null)
            {
                 // Fallback: look for a child named "ButtonContainer" in the hierarchy of sceneMenuObject
                 foreach (Transform t in sceneMenuObject.GetComponentsInChildren<Transform>(true))
                 {
                     if (t.name == "ButtonContainer")
                     {
                         container = t;
                         break;
                     }
                 }
            }

            if (container != null)
            {
                buttonContainer = container;
                
                // Logic to set buttonTemplate and CLEAR container
                // 1. Determine Template
                if (buttonPrefab != null)
                {
                    buttonTemplate = buttonPrefab;
                }
                else if (container.childCount > 0)
                {
                    // Fallback to existing child
                    buttonTemplate = container.GetChild(0).gameObject;
                }
                else
                {
                     Debug.LogError("SceneControl: No button template found! Please assign 'buttonPrefab'.");
                }

                // 2. Clean Container (Remove ALL initial children, keep template safe if it's a child)
                List<GameObject> childrenToDestroy = new List<GameObject>();
                foreach (Transform child in container)
                {
                    // If we are using this child as a template, don't destroy it, just hide it.
                    if (buttonTemplate != null && child.gameObject == buttonTemplate)
                    {
                        child.gameObject.SetActive(false);
                    }
                    else
                    {
                        childrenToDestroy.Add(child.gameObject);
                    }
                }
                
                foreach (GameObject child in childrenToDestroy)
                {
                    Destroy(child);
                }
            }
            else
            {
                Debug.LogError("SceneControl: ButtonContainer not found!");
            }
        }
        else
        {
            Debug.LogError("SceneControl: sceneMenuObject is not assigned!");
        }
    }

    private void ResetWorkflow()
    {
        Debug.Log("SceneControl: Resetting workflow.");
        // Should we go back to Language or Start? 
        // Usually Language reset implies changing language?
        // Let's go to Start (keep language).
        currentStep = MenuStep.Start;
        // selectedMode = "Tréning"; // default
        selectedType = "";
        selectedRoom = "";
        selectedPerson = "";
        ShowStep(currentStep);
    }

    private string GetTrans(string key)
    {
        if (LocalizationManager.Instance != null)
            return LocalizationManager.Instance.GetTranslation(key);
        return key;
    }

    private void ShowStep(MenuStep step)
    {
        Debug.Log($"SceneControl: ShowStep {step}");
        ClearButtons();
        
        // Reset current selection for this step
        currentSelection = "";
        
        // Update Navigation Buttons (Interactable instead of Active)
        
        if (backButton != null) 
        {
            backButton.SetActive(true); 
            var btn = backButton.GetComponent<UnityEngine.UI.Button>(); 
            var btnText = backButton.GetComponentInChildren<TextMeshProUGUI>();
            var backImg = backButton.GetComponent<UnityEngine.UI.Image>();

            // Apply Dark Mode Style
            if (backImg != null) backImg.color = new Color(0.2f, 0.2f, 0.2f, 1f); // Dark Gray
            if (btnText != null) 
            {
                btnText.color = new Color(0.9f, 0.9f, 0.9f, 1f); // Off-White
                btnText.enableAutoSizing = false;
                btnText.fontSize = 14; 
            }

            if (step == MenuStep.Completed)
            {
                 if (btn != null) btn.interactable = true;
                 if (btnText != null) btnText.text = GetTrans("btn_reset"); // Reset
            }
            else if (step == MenuStep.Language)
            {
                 // Can't go back from Language (it's root)
                 if (btn != null) btn.interactable = false;
                 if (btnText != null) btnText.text = GetTrans("btn_back"); // Default lang? Or key? "btn_back" might be in default lang initially.
                 // Actually, on Language screen, we might want "Back" in English or generic? 
                 // Let's stick to current loaded language.
            }
            else
            {
                 if (btn != null) btn.interactable = true;
                 if (btnText != null) btnText.text = GetTrans("btn_back");
            }
        }

        if (nextButton != null)
        {
            nextButton.SetActive(true);
            var btn = nextButton.GetComponent<UnityEngine.UI.Button>();
            var btnText = nextButton.GetComponentInChildren<TextMeshProUGUI>();
            var nextImg = nextButton.GetComponent<UnityEngine.UI.Image>();
            
            // Apply Base Style
            if (nextImg != null) nextImg.color = new Color(0.2f, 0.2f, 0.2f, 1f); // Dark Gray
            if (btnText != null) 
            {
                btnText.color = new Color(0.9f, 0.9f, 0.9f, 1f); // Off-White
                btnText.enableAutoSizing = false;
                btnText.fontSize = 14;
            }
            
            if (step == MenuStep.Completed)
            {
                if (btn != null) btn.interactable = true; 
                if (btnText != null) btnText.text = GetTrans("btn_continue"); // Continue
            }
            else
            {
                if (btn != null) btn.interactable = false; // Disabled until selection
                if (btnText != null) btnText.text = GetTrans("btn_next"); // Next
            }
        }

        if (buttonContainer == null || buttonTemplate == null) return;

        string title = "";
        // Pairs of (Display Text, ID)
        List<KeyValuePair<string, string>> options = new List<KeyValuePair<string, string>>();

        switch (step)
        {
            case MenuStep.Language:
                title = "Language / Jazyk"; // Generic title?
                // Hardcoded language options with their Names and Codes
                // We use GetTrans helper to look up language names if we want, OR just hardcoded native names.
                // translations.json has keys "lang_cs", etc.
                options.Add(new KeyValuePair<string, string>(GetTrans("lang_cs"), "cs"));
                options.Add(new KeyValuePair<string, string>(GetTrans("lang_sk"), "sk"));
                options.Add(new KeyValuePair<string, string>(GetTrans("lang_en"), "en"));
                options.Add(new KeyValuePair<string, string>(GetTrans("lang_de"), "de"));
                break;

            case MenuStep.Mode:
                title = GetTrans("title_mode");
                options.Add(new KeyValuePair<string, string>(GetTrans("mode_vr"), "vr"));
                options.Add(new KeyValuePair<string, string>(GetTrans("mode_ar"), "ar"));
                break;

            case MenuStep.Start:
                title = GetTrans("title_start");
                options.Add(new KeyValuePair<string, string>(GetTrans("start_btn"), "start"));
                break;
            case MenuStep.Type:
                title = GetTrans("title_type");
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_kpr"), "kpr"));
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_aed"), "aed"));
                break;
            case MenuStep.Room:
                title = GetTrans("title_room");
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_room1"), "room1"));
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_room2"), "room2"));
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_room3"), "room3"));
                break;
            case MenuStep.Person:
                title = GetTrans("title_person");
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_man"), "man"));
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_woman"), "woman"));
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_child"), "child"));
                break;
            case MenuStep.Completed:
                title = GetTrans("title_summary");
                // Localized Summary
                // Look up value translation using prefix "opt_"
                string t_type = GetTrans("opt_" + selectedType);
                string t_room = GetTrans("opt_" + selectedRoom);
                string t_person = GetTrans("opt_" + selectedPerson);
                
                options.Add(new KeyValuePair<string, string>($"{GetTrans("label_type")}: {t_type}", ""));
                options.Add(new KeyValuePair<string, string>($"{GetTrans("label_room")}: {t_room}", ""));
                options.Add(new KeyValuePair<string, string>($"{GetTrans("label_person")}: {t_person}", ""));
                break;
        }

        // Update Title
        if (currentSceneTextUi != null)
            currentSceneTextUi.text = title;

        // Create Buttons
        foreach (var option in options)
        {
            CreateButton(option.Key, option.Value, step == MenuStep.Completed);
        }
    }

    private void CreateButton(string text, string id, bool isSummary = false)
    {
        // Debug.Log($"SceneControl: Creating button {text} ({id})");
        GameObject btn = Instantiate(buttonTemplate, buttonContainer);
        btn.SetActive(true);
        // If ID is null (Summary), use text as name to avoid collision? 
        // Summary items are just visual (id="" in my code above but name must be uniqueish?)
        string safeName = string.IsNullOrEmpty(id) ? "Summary_" + text.GetHashCode() : id;
        btn.name = "Btn_" + safeName;
        
        btn.transform.localScale = Vector3.one; 
        btn.transform.localPosition = Vector3.zero; 
        
        var ctrl = btn.GetComponent<SceneButtonControl>();
        if (ctrl != null)
        {
            ctrl.UpdateText(text, id); // Pass ID!
            ctrl.SetSelected(false);
            
             if (isSummary)
             {
                 var uibtn = btn.GetComponent<UnityEngine.UI.Button>();
                 if (uibtn != null) uibtn.interactable = false; 
                 ctrl.SetSummaryStyle();
             }
        }
        else
        {
            Debug.LogWarning($"SceneControl: SceneButtonControl script missing on {btn.name}, adding it.");
            ctrl = btn.AddComponent<SceneButtonControl>();
            ctrl.UpdateText(text, id);
        }

        activeButtons.Add(btn);
        SetLayerRecursively(btn, uiLayerIndex);
    }
    
    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        if (obj == null) return;
        
        obj.layer = newLayer;
        
        foreach (Transform child in obj.transform)
        {
            if (child == null) continue;
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }

    private void ClearButtons()
    {
        foreach (GameObject btn in activeButtons)
        {
            Destroy(btn);
        }
        activeButtons.Clear();
    }

    public void OnOptionSelected(string value)
    {
        if (currentStep == MenuStep.Completed) return;

        currentSelection = value; // Value is now ID (cs, kpr, etc.)

        // Highlight logic
        foreach (GameObject btn in activeButtons)
        {
            var ctrl = btn.GetComponent<SceneButtonControl>();
            if (ctrl != null)
            {
                // Match by ID explicitly? internal buttonValue
                // SceneButtonControl stores buttonValue. We can compare with currentSelection.
                // Assuming SceneButtonControl doesn't expose it, we use name "Btn_" + value ???
                // YES, CreateButton set name to "Btn_" + id.
                bool isMatch = btn.name == "Btn_" + value;
                ctrl.SetSelected(isMatch);
            }
        }
        
        // If Mode Step, trigger XRModeManager
        if (currentStep == MenuStep.Mode && XRModeManager.Instance != null)
        {
            XRModeManager.Instance.SetMode(value);
        }
        
        // If Language Step, maybe update UI immediately?
        if (currentStep == MenuStep.Language && LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.SetLanguage(value);
            // Updating UI immediately might be jarring if it rebuilds everything?
            // User clicks "English" -> "Title becomes Language" (in English). 
            // It feels responsive.
            // Let's call ShowStep(Language) again to refresh labels?
            // If I call ShowStep, it clears buttons and rebuilds.
            // This would reset the specific button highlight unless I persist it.
            // If I don't refresh, title stays in old language until Next.
            // Let's force refresh for Language step!
            // BUT beware infinite loop or flicker.
            
            // Actually, keep it simple. Selection highlights. Clicking next commits/moves on.
            // Wait, if I change language, the "Next" button text needs to update!
            // So I MUST refresh UI if language changes.
            // Refresing ShowStep(Language) works. I just need to re-highlight the selection.
            
            ShowStep(MenuStep.Language);
            
            // RESTORE selection because ShowStep clears it!
            currentSelection = value; 

            // Re-highlight the selection we just made
            // We have currentSelection = value. 
            // The loop above failed because ShowStep cleared buttons!
            // So we need to re-loop.
            foreach (GameObject btn in activeButtons)
            {
                if (btn.name == "Btn_" + value) 
                    btn.GetComponent<SceneButtonControl>()?.SetSelected(true);
            }
        }

        // Enable Next Button
        if (nextButton != null)
        {
            var btn = nextButton.GetComponent<UnityEngine.UI.Button>();
            if (btn != null) btn.interactable = true;
        }
        else
        {
            OnNextPressed();
        }
    }
    
    public void OnNextPressed()
    {
        if (currentStep == MenuStep.Completed)
        {
            CompleteWorkflow();
            MenuOff(); 
            return;
        }

        if (string.IsNullOrEmpty(currentSelection))
        {
            Debug.LogWarning("SceneControl: Next pressed but no selection made.");
            return;
        }

        switch (currentStep)
        {
            case MenuStep.Language:
                // Language is already set via OnOptionSelected (if we did the immediate update logic)
                // OR we set it here.
                // Since I added immediate update logic above, it's set.
                currentStep = MenuStep.Mode; // Go to Mode
                ShowStep(currentStep);
                break;
            case MenuStep.Mode:
                selectedMode = currentSelection;
                currentStep = MenuStep.Start;
                ShowStep(currentStep);
                break;
            case MenuStep.Start:
                currentStep = MenuStep.Type;
                ShowStep(currentStep);
                break;
            // ... (rest same, replace ShowStep calls)
            case MenuStep.Type:
                selectedType = currentSelection; // Stores "kpr"
                currentStep = MenuStep.Room;
                ShowStep(currentStep);
                break;
            case MenuStep.Room:
                selectedRoom = currentSelection; // Stores "room1"
                currentStep = MenuStep.Person;
                ShowStep(currentStep);
                break;
            case MenuStep.Person:
                selectedPerson = currentSelection; // Stores "man"
                currentStep = MenuStep.Completed;
                ShowStep(currentStep);
                break;
        }
    }
    
    public void OnBackPressed()
    {
        switch (currentStep)
        {
            case MenuStep.Mode:
                currentStep = MenuStep.Language;
                ShowStep(currentStep);
                break;
            case MenuStep.Start:
                currentStep = MenuStep.Mode; // Back to Mode
                ShowStep(currentStep);
                break;
            case MenuStep.Type:
                currentStep = MenuStep.Start;
                ShowStep(currentStep);
                break;
            case MenuStep.Room:
                currentStep = MenuStep.Type;
                ShowStep(currentStep);
                break;
            case MenuStep.Person:
                currentStep = MenuStep.Room;
                ShowStep(currentStep);
                break;
            case MenuStep.Completed:
                ResetWorkflow();
                break;
            case MenuStep.Language:
                // Base of stack. do nothing or close?
                break;
        }
    }

    private void CompleteWorkflow()
    {
        string result = $"Completed: Mode={selectedMode}, Type={selectedType}, Room={selectedRoom}, Person={selectedPerson}";
        Debug.Log(result);
        if (currentSceneTextUi != null)
            currentSceneTextUi.text = result;
        
        // TODO: Trigger actual application logic here (e.g. LoadScene or Setup Simulation)
        if (ScenarioManager.Instance != null)
        {
            ScenarioManager.Instance.SetScenario(selectedType, selectedRoom, selectedPerson);
        }
        else
        {
            Debug.LogWarning("SceneControl: ScenarioManager instance not found!");
        }
    }

    // Keep strict signature required by SceneButtonControl if we haven't changed it yet, 
    // but better to separate concerns. 
    // The existing SceneButtonControl calls COStartSceneLoad. We will update SceneButtonControl next.
    // Leaving this here for backward compatibility or refactoring.
    public void COStartSceneLoad(string sceneName)
    {
        // Redirect legacy call to our new handler
        OnOptionSelected(sceneName);
    }

    /// <summary>
    /// Coroutine to load a scene
    /// </summary>
    /// <param name="sceneName"></param>
    /// <returns></returns>
    private IEnumerator LoadSceneAsync(string sceneName)
    {
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);

        while (!asyncLoad.isDone)
        {
            screenFade.SetCurrentAlpha(1f);
            yield return null;
        }

    }
}
