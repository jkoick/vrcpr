using System.Collections.Generic;
using UnityEngine;

public class LocalizationManager : MonoBehaviour
{
    public static LocalizationManager Instance { get; private set; }

    [SerializeField]
    private string currentLanguage = "cs"; // Default Czech

    // Dictionary<LanguageCode, Dictionary<Key, Value>>
    private Dictionary<string, Dictionary<string, string>> translations;

    [System.Serializable]
    private class TranslationItem
    {
        public string key;
        public string cs;
        public string sk;
        public string en;
        public string de;
        public string pl;
    }

    [System.Serializable]
    private class TranslationList
    {
        public List<TranslationItem> items;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadTranslations();
        }
        else
        {
            Destroy(gameObject); // Or keep existing and update?
            // Usually singleton enforcement means destroy THIS new one.
        }
    }

    private void LoadTranslations()
    {
        translations = new Dictionary<string, Dictionary<string, string>>();
        // Initialize supported languages
        translations["cs"] = new Dictionary<string, string>();
        translations["sk"] = new Dictionary<string, string>();
        translations["en"] = new Dictionary<string, string>();
        translations["de"] = new Dictionary<string, string>();
        translations["pl"] = new Dictionary<string, string>();

        TextAsset jsonFile = Resources.Load<TextAsset>("translations");
        if (jsonFile != null)
        {
            try
            {
                TranslationList data = JsonUtility.FromJson<TranslationList>(jsonFile.text);
                if (data != null && data.items != null)
                {
                    foreach (var item in data.items)
                    {
                        if (!string.IsNullOrEmpty(item.key))
                        {
                            translations["cs"][item.key] = item.cs;
                            translations["sk"][item.key] = item.sk;
                            translations["en"][item.key] = item.en;
                            translations["de"][item.key] = item.de;
                            translations["pl"][item.key] = item.pl;
                        }
                    }
                    Debug.Log($"LocalizationManager: Loaded {data.items.Count} translation keys.");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"LocalizationManager: Failed to parse JSON. Error: {e.Message}");
            }
        }
        else
        {
            Debug.LogError("LocalizationManager: translations.json not found in Resources!");
        }
    }

    public void SetLanguage(string langCode)
    {
        if (translations != null && translations.ContainsKey(langCode))
        {
            currentLanguage = langCode;
            Debug.Log($"LocalizationManager: Language set to {langCode}");
        }
        else
        {
            Debug.LogWarning($"LocalizationManager: Language {langCode} not found! Keeping {currentLanguage}");
        }
    }
    
    public string GetCurrentLanguage()
    {
        return currentLanguage;
    }

    public string GetTranslation(string key)
    {
        if (translations != null && 
            translations.ContainsKey(currentLanguage) && 
            translations[currentLanguage].ContainsKey(key))
        {
            string val = translations[currentLanguage][key];
            if (!string.IsNullOrEmpty(val)) return val;
        }
        
        return key; // Fallback to key if not found
    }
}
