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
    public static SceneControl Instance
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
    // sceneMenuButton is now handled manually to avoid Input System conflicts
    private InputAction localMenuAction;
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
    [Tooltip("Prefab for the Input Field. Please assign Assets/Samples/XR Interaction Toolkit/3.0.3/Spatial Keyboard/Prefabs/Input Field Global Keyboard.prefab")]
    private GameObject inputFieldPrefab;
    [SerializeField]
    [Tooltip("Back Button GameObject")]
    private GameObject backButton;
    [SerializeField]
    [Tooltip("Next Button GameObject")]
    private GameObject nextButton;

    [Header("References")]
    [SerializeField]
    private QuestScreenReceiver questReceiver; // Added reference

    // Workflow State
    public enum MenuStep { Language, EnterServerIP, Manufacturer, Type, Person, SpawnVictim, Room, SimulationMode, Mode, Completed }
    [Header("Menu Configuration")]
    [SerializeField]
    public MenuStep currentStep = MenuStep.Language; // Start with Language
    
    private string selectedMode = "start"; 


    private string selectedManufacturer;
    private string selectedType;
    private string selectedRoom;
    private string selectedPerson;
    private string selectedProcedure = "kpr"; // "kpr" or "aed"
    private string itemID;
    
    public string ServerIP => itemID; // Expose for Scenario Managers
    
    // Current selection in the current step
    private string currentSelection;

    private float currTime;
    private Transform player;
    private bool menuOpen = false;

    // UI Elements for Dynamic Button Generation
    private Transform buttonContainer;
    private GameObject buttonTemplate;
    private List<GameObject> activeButtons = new List<GameObject>();
    private TMP_InputField currentInputField;
    private Vector2 buttonSize = new Vector2(200, 50); // Default fallback

    public bool IsMenuOpen => menuOpen;

    [Header("Audio")]
    public AudioClip menuClickSound;
    private AudioSource audioSource;

    private TMP_FontAsset robotoFont;
    
    private void PlayMenuSound()
    {
        if (menuClickSound != null)
        {
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.PlayOneShot(menuClickSound);
        }
    }

    private void Awake()
    {
        Instance = this;
        
        // Use manual binding to ensure it isn't overriden by other map changes
        localMenuAction = new InputAction("RightPrimaryMenu", InputActionType.Button, "<XRController>{RightHand}/{PrimaryButton}");
        // Also bind to fallback PXR generic path just in case
        localMenuAction.AddBinding("<PXR_Controller>{RightHand}/primaryButton");
        
        localMenuAction.started += OnPrimaryPressed;
        localMenuAction.Enable();
             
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
        // Load stored IP
        itemID = PlayerPrefs.GetString("ServerIP", "");
        InitializeMenuSystem();
        
        // Apply Layer to static UI
        if (sceneMenuObject != null) SetLayerRecursively(sceneMenuObject, uiLayerIndex);
        
        // Ensure menu is populated initially
        ShowStep(currentStep);
    }
    
    private void OnDestroy()
    {
        if (localMenuAction != null)
        {
            localMenuAction.started -= OnPrimaryPressed;
            localMenuAction.Disable();
            localMenuAction.Dispose();
            localMenuAction = null;
        }
    }

    private void Update()
    {
        if(menuOpen)
        {
            currTime += Time.deltaTime;
        }

        // AR Gating Logic
        if (currentStep == MenuStep.SpawnVictim && nextButton != null)
        {
            var btn = nextButton.GetComponent<UnityEngine.UI.Button>();
            if (btn != null)
            {
                // Only allow continuing if an anchor acts as the victim
                if (TorsoAnchorManager.Instance != null && TorsoAnchorManager.Instance.HasPlacedAnchor)
                {
                    btn.interactable = true;
                }
                else
                {
                    btn.interactable = false;
                }
            }
        }
        
        // Lazy Follow Logic - Disabled in favor of MenuFollowCamera component
        /*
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
        */
    }

    /// <summary>
    /// When menu button is pressed on the RIGHT controller only (A button).
    /// Left primary (X button) is reserved for TorsoAnchorManager delete action.
    /// </summary>
    /// <param name="cb"></param>
    public void OnPrimaryPressed(InputAction.CallbackContext cb)
    {
        // Filter: only respond to right-hand primary button
        var control = cb.control;
        if (control != null && control.device != null)
        {
            string devicePath = control.device.path ?? "";
            // If this came from a left-hand device, ignore it
            if (devicePath.Contains("Left") || devicePath.Contains("left"))
            {
                return;
            }
        }

        menuOpen = !menuOpen;
        MenuToggle(menuOpen);
    }

    /// <summary>
    /// Menu logic
    /// </summary>
    /// <param name="menuStatus"></param>
    public void MenuToggle(bool menuStatus)
    {
        // Toggle Follower Component
        if (sceneMenuObject != null)
        {
            var follower = sceneMenuObject.GetComponent<MenuFollowCamera>();
            if (follower != null) follower.enabled = menuStatus;
        }

        // Hide/show instruction panel when menu opens/closes
        if (CPRScenarioManager.Instance != null)
        {
            if (menuStatus)
            {
                // Menu opening: always hide the panel
                CPRScenarioManager.Instance.SetInstructionPanelVisible(false);
            }
            else
            {
                // Menu closing: let CPRScenarioManager decide based on current state
                CPRScenarioManager.Instance.RestoreInstructionState();
            }
        }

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

    /// <summary>
    /// Toggles the menu state.
    /// </summary>
    public void ToggleMenu()
    {
        menuOpen = !menuOpen;
        MenuToggle(menuOpen);
    }

    // --- Workflow Implementation ---

    private void InitializeMenuSystem()
    {
        Debug.Log("SceneControl: InitializeMenuSystem started.");
        // Find ButtonContainer and Template
        if (sceneMenuObject != null)
        {
            // Apply Modern Style to Main Container
            var containerImage = sceneMenuObject.GetComponentInChildren<UnityEngine.UI.Image>();
            if (containerImage != null)
            {
                containerImage.color = new Color(0.05f, 0.05f, 0.05f, 0.9f); // Deep Black/Grey, high opacity
                if (containerImage.sprite == null)
                {
                    containerImage.type = UnityEngine.UI.Image.Type.Simple;
                }
                
                // Add Layout Group to Main Container
                var mainVLG = containerImage.gameObject.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                if (mainVLG == null) mainVLG = containerImage.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
                mainVLG.childControlHeight = true; // Let layout control height based on preferred size
                mainVLG.childControlWidth = true;
                mainVLG.childForceExpandHeight = false; // Don't stretch vertically
                mainVLG.childForceExpandWidth = true; // Stretch horizontally
                mainVLG.spacing = 20;
                mainVLG.padding = new RectOffset(20, 20, 20, 20);
                mainVLG.childAlignment = TextAnchor.UpperCenter;
                
                // Add Content Size Fitter to Main Container
                var mainCSF = containerImage.gameObject.GetComponent<UnityEngine.UI.ContentSizeFitter>();
                if (mainCSF == null) mainCSF = containerImage.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
                mainCSF.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
                mainCSF.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

                // Style Title Text
                if (currentSceneTextUi != null)
                {
                    currentSceneTextUi.color = Color.white;
                    currentSceneTextUi.fontSize = 24;
                    currentSceneTextUi.alignment = TextAlignmentOptions.Center;
                    currentSceneTextUi.fontStyle = FontStyles.Bold;
                    // Ensure it's at the top
                    currentSceneTextUi.transform.SetAsFirstSibling();
                }
            }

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
                
                // Ensure Vertical Layout Group
                var vlg = buttonContainer.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                if (vlg == null) vlg = buttonContainer.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
                vlg.childControlHeight = false;
                vlg.childControlWidth = false;
                vlg.childForceExpandHeight = false;
                vlg.childForceExpandWidth = false;
                vlg.spacing = 10;
                vlg.padding = new RectOffset(10, 10, 10, 10);
                vlg.childAlignment = TextAnchor.UpperCenter;
                
                // Add Content Size Fitter to ButtonContainer
                var btnCSF = buttonContainer.gameObject.GetComponent<UnityEngine.UI.ContentSizeFitter>();
                if (btnCSF == null) btnCSF = buttonContainer.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
                btnCSF.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
                btnCSF.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained; // Allow taking space defined by layout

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
                
                // Capture size
                if (buttonTemplate != null)
                {
                    var rt = buttonTemplate.GetComponent<RectTransform>();
                    if (rt != null) buttonSize = rt.sizeDelta;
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
                    else if (currentSceneTextUi != null && child.gameObject == currentSceneTextUi.gameObject)
                    {
                        // Protect Title Text from being destroyed if it happens to be inside this container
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

            // Ensure Navigation Container has ContentSizeFitter
            if (nextButton != null && nextButton.transform.parent != null)
            {
                var navContainer = nextButton.transform.parent.gameObject;
                var navCSF = navContainer.GetComponent<UnityEngine.UI.ContentSizeFitter>();
                if (navCSF == null) navCSF = navContainer.AddComponent<UnityEngine.UI.ContentSizeFitter>();
                navCSF.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
                navCSF.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
                
                // Also ensure Horizontal Layout Group settings
                var navHLG = navContainer.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                if (navHLG != null)
                {
                    navHLG.childControlWidth = false;
                    navHLG.childControlHeight = false;
                    navHLG.childForceExpandWidth = false;
                    navHLG.childForceExpandHeight = false;
                    navHLG.spacing = 20;
                    navHLG.childAlignment = TextAnchor.MiddleCenter;
                }
                
                // Ensure Navigation Container is at the bottom
                navContainer.transform.SetAsLastSibling();
            }

            // Load Global Font
            robotoFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF");
            if (robotoFont != null)
            {
                if (currentSceneTextUi != null) currentSceneTextUi.font = robotoFont;
                if (nextButton != null)
                {
                    var txt = nextButton.GetComponentInChildren<TextMeshProUGUI>();
                    if (txt != null) txt.font = robotoFont;
                }
                if (backButton != null)
                {
                    var txt = backButton.GetComponentInChildren<TextMeshProUGUI>();
                    if (txt != null) txt.font = robotoFont;
                }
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
        
        // Clear spawned markers
        if (MarkerScanning.Instance != null)
        {
            MarkerScanning.Instance.ClearMarkers();
        }

        if (ScenarioManager.Instance != null)
        {
            ScenarioManager.Instance.ClearEnvironment();
        }

        if (CPRScenarioManager.Instance != null)
        {
            CPRScenarioManager.Instance.ResetScenario();
        }

        // Go back to Language
        currentStep = MenuStep.Language;
        // Reset selections?
        // selectedMode = "start"; 
        // selectedType = "";
        // selectedRoom = "";
        // selectedPerson = "";
        // Maybe we keep them or reset them? Usually reset wizard = clear choices.
        selectedType = "";
        selectedRoom = "";
        selectedPerson = "";
        selectedProcedure = "kpr";
        
        if (TorsoAnchorManager.Instance != null)
        {
             TorsoAnchorManager.Instance.ClearAllAnchors();
        }
        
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
            if (backImg != null) backImg.color = new Color(0.1f, 0.1f, 0.1f, 0.6f); // Semi-transparent Dark Gray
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
                 if (btnText != null) btnText.text = GetTrans("btn_back");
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
            if (nextImg != null) nextImg.color = new Color(0.1f, 0.1f, 0.1f, 0.6f); // Semi-transparent Dark Gray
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
            
            // Allow Next on EnterServerIP even without explicit selection event (user types)
            if (step == MenuStep.EnterServerIP)
            {
                if (btn != null) btn.interactable = true;
            }
            // ScanMarker next button is controlled via Update loop
        }

        if (buttonContainer == null) return; 

        string title = "";
        // Pairs of (Display Text, ID)
        List<KeyValuePair<string, string>> options = new List<KeyValuePair<string, string>>();

        switch (step)
        {
            case MenuStep.Language:
                if (XRModeManager.Instance != null) XRModeManager.Instance.SetMode("vr");
                title = GetTrans("title_language") != "title_language" ? GetTrans("title_language") : "Language / Jazyk"; 
                options.Add(new KeyValuePair<string, string>(GetTrans("lang_cs"), "cs"));
                options.Add(new KeyValuePair<string, string>(GetTrans("lang_sk"), "sk"));
                options.Add(new KeyValuePair<string, string>(GetTrans("lang_en"), "en"));
                options.Add(new KeyValuePair<string, string>(GetTrans("lang_de"), "de"));
                options.Add(new KeyValuePair<string, string>(GetTrans("lang_pl"), "pl"));
                break;

            case MenuStep.EnterServerIP:
                if (XRModeManager.Instance != null) XRModeManager.Instance.SetMode("vr");
                title = GetTrans("title_enter_ip");
                if (inputFieldPrefab != null)
                {
                    GameObject field = Instantiate(inputFieldPrefab, buttonContainer);
                    field.SetActive(true);
                    field.transform.localPosition = Vector3.zero;
                    field.transform.localRotation = Quaternion.identity;
                    field.transform.localScale = Vector3.one;
                    currentInputField = field.GetComponentInChildren<TMP_InputField>();
                    
                    if (currentInputField != null)
                    {
                        if (!string.IsNullOrEmpty(itemID))
                        {
                            // Strip ws:// and :8888 for display if they exist
                            string displayIP = itemID;
                            if (displayIP.StartsWith("ws://")) displayIP = displayIP.Substring(5);
                            if (displayIP.Contains(":")) displayIP = displayIP.Split(':')[0];
                            currentInputField.text = displayIP;
                        }
                        else
                        {
                            currentInputField.text = "192.168.1.199"; // Simpler Default
                        }
                    }
                    
                    RectTransform rect = field.GetComponent<RectTransform>();
                    if (rect != null)
                    {
                         rect.sizeDelta = new Vector2(buttonSize.x, buttonSize.y);
                    }
                    
                    activeButtons.Add(field); 
                    SetLayerRecursively(field, uiLayerIndex);
                }
                else
                {
                    Debug.LogError("SceneControl: inputFieldPrefab is not assigned!");
                }
                
                // FIX: Update Title before returning
                if (currentSceneTextUi != null)
                    currentSceneTextUi.text = title;
                    
                return; 

            case MenuStep.Manufacturer:
                if (XRModeManager.Instance != null) XRModeManager.Instance.SetMode("vr");

                title = GetTrans("title_manufacturer") != "title_manufacturer" ? GetTrans("title_manufacturer") : "Manufacturer";
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_prestan") != "opt_prestan" ? GetTrans("opt_prestan") : "Prestan", "prestan"));
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_laerdal") != "opt_laerdal" ? GetTrans("opt_laerdal") : "Laerdal", "laerdal"));
                break;

            case MenuStep.Type:
                title = GetTrans("title_model_type") != "title_model_type" ? GetTrans("title_model_type") : "Model Type";
                if (selectedManufacturer == "prestan")
                {
                     options.Add(new KeyValuePair<string, string>(GetTrans("opt_adult") != "opt_adult" ? GetTrans("opt_adult") : "Adult", "adult"));
                }
                else if (selectedManufacturer == "laerdal")
                {
                     options.Add(new KeyValuePair<string, string>(GetTrans("opt_adult") != "opt_adult" ? GetTrans("opt_adult") : "Adult", "adult"));
                     string teenagerKey = GetTrans("opt_teenager") != "opt_teenager" ? GetTrans("opt_teenager") : "Teenager";
                     string newbornKey = GetTrans("opt_newborn") != "opt_newborn" ? GetTrans("opt_newborn") : "Newborn";
                     options.Add(new KeyValuePair<string, string>(teenagerKey, "teenager"));
                     options.Add(new KeyValuePair<string, string>(newbornKey, "newborn"));
                }
                break;

            case MenuStep.Person:
                title = GetTrans("title_person");
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_man") != "opt_man" ? GetTrans("opt_man") : "Male", "man"));
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_woman") != "opt_woman" ? GetTrans("opt_woman") : "Female", "woman"));
                break;

            case MenuStep.SpawnVictim:
                if (XRModeManager.Instance != null) XRModeManager.Instance.SetMode("ar");
                title = GetTrans("title_spawn_victim") != "title_spawn_victim" ? GetTrans("title_spawn_victim") : "Spawn Victim";
                break;

            case MenuStep.Room:
                if (XRModeManager.Instance != null) XRModeManager.Instance.SetMode("vr");
                title = GetTrans("title_room");
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_hospital"), "hospital"));
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_street"), "street"));
                break;

            case MenuStep.SimulationMode:
                if (XRModeManager.Instance != null) XRModeManager.Instance.SetMode("vr");
                title = GetTrans("title_procedure") != "title_procedure" ? GetTrans("title_procedure") : "Procedure";
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_kpr"), "kpr"));
                options.Add(new KeyValuePair<string, string>(GetTrans("opt_aed"), "aed"));
                break;

            case MenuStep.Mode:
                if (XRModeManager.Instance != null) XRModeManager.Instance.SetMode("vr");
                title = GetTrans("title_mode");
                options.Add(new KeyValuePair<string, string>(GetTrans("mode_vr"), "vr"));
                options.Add(new KeyValuePair<string, string>(GetTrans("mode_ar"), "ar"));
                break;

            case MenuStep.Completed:
                title = GetTrans("title_summary");
                break;
        }

        // Update Title
        if (currentSceneTextUi != null)
            currentSceneTextUi.text = title;

        // Custom Layout for SpawnVictim and Completed
        if (step == MenuStep.SpawnVictim)
        {
            CreateImageElement("Images/picocontrollers");
            string spawnGuide = GetTrans("desc_spawn_victim");
            CreateTextElement(spawnGuide, 18, robotoFont);
        }
        else if (step == MenuStep.Completed)
        {
            string t_type = GetTrans("opt_" + selectedType) != "opt_" + selectedType ? GetTrans("opt_" + selectedType) : selectedType;
            string t_room = GetTrans("opt_" + selectedRoom) != "opt_" + selectedRoom ? GetTrans("opt_" + selectedRoom) : selectedRoom;
            string t_person = GetTrans("opt_" + selectedPerson) != "opt_" + selectedPerson ? GetTrans("opt_" + selectedPerson) : selectedPerson;
            string t_mode = GetTrans("mode_" + selectedMode) != "mode_" + selectedMode ? GetTrans("mode_" + selectedMode) : selectedMode;
            string t_procedure = GetTrans("opt_" + selectedProcedure) != "opt_" + selectedProcedure ? GetTrans("opt_" + selectedProcedure) : selectedProcedure;
            
            if (selectedMode == "ar")
            {
                CreateTextElement($"{GetTrans("label_type")}: {t_type}", 18, robotoFont);
                // Only show the Finish Test button while the test session is still active
                bool sessionEnded = CPRScenarioManager.Instance != null && CPRScenarioManager.Instance.IsSessionEnded;
                if (!sessionEnded)
                {
                    CreateButton(GetTrans("btn_finish_test"), "finish_test");
                }
                else
                {
                    // Session already submitted — show a placeholder text so the menu isn't empty
                    CreateTextElement(GetTrans("label_test_submitted") != "label_test_submitted"
                        ? GetTrans("label_test_submitted")
                        : "Test submitted.", 16, robotoFont);
                }
            }
            else
            {
                string translatedSummary = string.Format(GetTrans("summary_line"), t_mode, t_type, t_procedure, t_person, t_room);
                if (translatedSummary == "summary_line") 
                    translatedSummary = $"Mode: {selectedMode}\nType: {t_type}\nProcedure: {t_procedure}\nPerson: {t_person}\nRoom: {t_room}";
                    
                CreateTextElement(translatedSummary, 18, robotoFont);
                
                if (!string.IsNullOrEmpty(itemID))
                     CreateTextElement($"\nIP: {itemID}", 14, robotoFont);
            }
        }
        else
        {
            // Create Buttons
            foreach (var option in options)
            {
                CreateButton(option.Key, option.Value); 
            }
        }
    }

    private void CreateTextElement(string text, int fontSize = 18, TMP_FontAsset overrideFont = null)
    {
        GameObject textObj = new GameObject("Text_Display");
        textObj.transform.SetParent(buttonContainer, false);
        
        var textComp = textObj.AddComponent<TextMeshProUGUI>();
        textComp.text = text;
        textComp.color = Color.white;
        textComp.fontSize = fontSize;
        textComp.alignment = TextAlignmentOptions.Center;
        textComp.enableWordWrapping = true;
        textComp.overflowMode = TextOverflowModes.Overflow;
        
        if (overrideFont != null)
        {
            textComp.font = overrideFont;
            textComp.fontStyle = FontStyles.Normal;
        }
        else if (robotoFont != null)
        {
            textComp.font = robotoFont;
            textComp.fontStyle = FontStyles.Normal;
        }
        else if (currentSceneTextUi != null) 
        {
            textComp.font = currentSceneTextUi.font;
            textComp.fontStyle = FontStyles.Normal; // Prevent inheriting bold
        }
        
        // Add top margin to prevent overlapping with the Title text
        textComp.margin = new Vector4(0, 30, 0, 0);
        
        // Force the text component to wrap inside a bounded width
        var le = textObj.AddComponent<UnityEngine.UI.LayoutElement>();
        // Constrain the width so it wraps rather than bleeding off canvas
        le.preferredWidth = 400f; 
        le.flexibleWidth = 0;
        le.minHeight = 100f;
        le.flexibleHeight = 1;
        
        // Let it size itself
        var csf = textObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        csf.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        csf.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        
        activeButtons.Add(textObj);
        SetLayerRecursively(textObj, uiLayerIndex);
    }

    private void CreateImageElement(string resourcePath)
    {
        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite == null)
        {
            Debug.LogWarning($"SceneControl: Image not found at Resources/{resourcePath}");
            return;
        }

        GameObject imgObj = new GameObject("Image_Display");
        imgObj.transform.SetParent(buttonContainer, false);
        
        var imgComp = imgObj.AddComponent<UnityEngine.UI.Image>();
        imgComp.sprite = sprite;
        imgComp.preserveAspect = true;
        
        var rect = imgObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(400, 300); // Increased size
        
        var le = imgObj.AddComponent<UnityEngine.UI.LayoutElement>();
        le.preferredWidth = 400f;
        le.preferredHeight = 300f;
        le.flexibleWidth = 0;
        le.flexibleHeight = 0;
        le.minHeight = 300f; // Ensure it reserves space
        
        activeButtons.Add(imgObj);
        SetLayerRecursively(imgObj, uiLayerIndex);
    }

    private void CreateButton(string text, string id)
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
        
        // Ensure consistent size
        var rt = btn.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.sizeDelta = new Vector2(250, 50); // Make native buttons slight wider
        }

        var ctrl = btn.GetComponent<SceneButtonControl>();
        if (ctrl != null)
        {
            ctrl.UpdateText(text, id); // Pass ID!
            ctrl.SetSelected(false);
            if (robotoFont != null) ctrl.SetFont(robotoFont);
        }
        else
        {
            Debug.LogWarning($"SceneControl: SceneButtonControl script missing on {btn.name}, adding it.");
            ctrl = btn.AddComponent<SceneButtonControl>();
            ctrl.UpdateText(text, id);
            if (robotoFont != null) ctrl.SetFont(robotoFont);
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
            if (btn != null) Destroy(btn);
        }
        activeButtons.Clear();
    }

    public void OnOptionSelected(string value)
    {
        // Only accept if it's a known active menu option
        bool isValidOption = false;
        foreach (GameObject btn in activeButtons)
        {
            if (btn != null && btn.name == "Btn_" + value)
            {
                isValidOption = true;
                break;
            }
        }

        if (!isValidOption)
        {
            Debug.Log($"SceneControl: Ignored non-option click or navigation button: {value}");
            return;
        }

        PlayMenuSound();
        if (currentStep == MenuStep.Completed) 
        {
            if (value == "finish_test")
            {
                if (CPRScenarioManager.Instance != null) CPRScenarioManager.Instance.EndTestSession();
                MenuOff();
            }
            return;
        }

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
        
        // Immediate Actions based on Step
        if (XRModeManager.Instance != null && currentStep == MenuStep.Mode)
        {
             XRModeManager.Instance.SetMode(value);
        }
        else if (ScenarioManager.Instance != null)
        {
            if (currentStep == MenuStep.Manufacturer) ScenarioManager.Instance.SetManufacturer(value);
            else if (currentStep == MenuStep.Type) ScenarioManager.Instance.SetType(value);
            else if (currentStep == MenuStep.Person) ScenarioManager.Instance.SetPerson(value);
            else if (currentStep == MenuStep.Room) ScenarioManager.Instance.SetRoom(value);
        }
        
        // Language Immediate Update
        if (currentStep == MenuStep.Language && LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.SetLanguage(value);
            ShowStep(MenuStep.Language);
            currentSelection = value; 
            foreach (GameObject btn in activeButtons)
            {
                if (btn.name == "Btn_" + value) 
                    btn.GetComponent<SceneButtonControl>()?.SetSelected(true);
            }
        }

        // Enable Next Button (Unless we are in SpawnVictim where TorsoAnchorManager controls it)
        if (currentStep != MenuStep.SpawnVictim)
        {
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
    }
    
    public void OnNextPressed()
    {
        PlayMenuSound();
        if (currentStep == MenuStep.Completed)
        {
            CompleteWorkflow();
            MenuOff(); 
            return;
        }

        if ((currentStep != MenuStep.SpawnVictim && currentStep != MenuStep.EnterServerIP) && string.IsNullOrEmpty(currentSelection))
        {
            Debug.LogWarning("SceneControl: Next pressed but no selection made.");
            return;
        }

        switch (currentStep)
        {
            case MenuStep.Language:
                currentStep = MenuStep.EnterServerIP;
                ShowStep(currentStep);
                break;
            case MenuStep.EnterServerIP:
                 if (currentInputField != null)
                 {
                     string rawIP = currentInputField.text.Trim();
                     // Store raw IP for later use
                     itemID = rawIP;
                     PlayerPrefs.SetString("ServerIP", itemID);
                     PlayerPrefs.Save();

                     // Construct full URL for connection
                     string fullUrl = $"ws://{rawIP}:8888";
                     if (questReceiver != null)
                     {
                         questReceiver.SetServerUrl(fullUrl);
                         questReceiver.Connect();
                     }
                 }
                 currentStep = MenuStep.Manufacturer;
                 ShowStep(currentStep);
                 break;
            case MenuStep.Manufacturer:
                selectedManufacturer = currentSelection;
                currentStep = MenuStep.Type;
                ShowStep(currentStep);
                break;
            case MenuStep.Type:
                selectedType = currentSelection;
                currentStep = MenuStep.Person;
                ShowStep(currentStep);
                break;
            case MenuStep.Person:
                selectedPerson = currentSelection;
                currentStep = MenuStep.SpawnVictim;
                ShowStep(currentStep);
                break;
            case MenuStep.SpawnVictim:
                // Nothing explicitly selected via buttons here, the Torso anchor handles its own state
                currentStep = MenuStep.Room;
                ShowStep(currentStep);
                break;
            case MenuStep.Room:
                selectedRoom = currentSelection;
                currentStep = MenuStep.SimulationMode;
                ShowStep(currentStep);
                break;
            case MenuStep.SimulationMode:
                selectedProcedure = currentSelection;
                currentStep = MenuStep.Mode;
                ShowStep(currentStep);
                break;
            case MenuStep.Mode:
                selectedMode = currentSelection;
                currentStep = MenuStep.Completed;
                ShowStep(currentStep);
                break;
        }
    }
    
    public void OnBackPressed()
    {
        PlayMenuSound();
        switch (currentStep)
        {
            case MenuStep.Type:
                currentStep = MenuStep.Manufacturer;
                ShowStep(currentStep);
                break;
            case MenuStep.Manufacturer:
                currentStep = MenuStep.EnterServerIP;
                ShowStep(currentStep);
                break;
            case MenuStep.EnterServerIP:
                currentStep = MenuStep.Language;
                ShowStep(currentStep);
                break;
            case MenuStep.Person:
                currentStep = MenuStep.Type;
                ShowStep(currentStep);
                break;
            case MenuStep.SpawnVictim:
                currentStep = MenuStep.Person;
                ShowStep(currentStep);
                break;
            case MenuStep.Room:
                currentStep = MenuStep.SpawnVictim;
                ShowStep(currentStep);
                break;
            case MenuStep.SimulationMode:
                currentStep = MenuStep.Room;
                ShowStep(currentStep);
                break;
            case MenuStep.Mode:
                currentStep = MenuStep.SimulationMode;
                ShowStep(currentStep);
                break;
            case MenuStep.Completed:
                ResetWorkflow();
                break;
            case MenuStep.Language:
                break;
        }
    }

    private void CompleteWorkflow()
    {
        Debug.Log("Workflow Completed. Setting up Scenario.");
        
        // TODO: Trigger actual application logic here (e.g. LoadScene or Setup Simulation)
        // Set test mode FIRST so that when the victim spawns and RegisterVictim fires,
        // UpdatePropInteractivity already knows it's test mode and unlocks all triggers.
        if (CPRScenarioManager.Instance != null)
        {
            CPRScenarioManager.Instance.isTestMode = (selectedMode == "ar");
            Debug.Log($"SceneControl: Set Test Mode to {(selectedMode == "ar")}");
        }
        
        // Actual application logic
        if (ScenarioManager.Instance != null)
        {
            ScenarioManager.Instance.SetScenario(selectedType, selectedRoom, selectedPerson);
        }
        else
        {
            Debug.LogWarning("SceneControl: ScenarioManager instance not found!");
        }

        // Trigger CPR Scenario if available
        if (CPRScenarioManager.Instance != null)
        {
            CPRScenarioManager.Instance.SetScenarioType(selectedProcedure);
            
            // Only start if not already running (prevents reset on menu open/close)
            if (CPRScenarioManager.Instance.CurrentState == CPRScenarioManager.CPRState.None)
            {
                CPRScenarioManager.Instance.StartScenario();
            }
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

