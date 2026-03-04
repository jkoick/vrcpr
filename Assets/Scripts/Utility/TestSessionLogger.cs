using System.Collections.Generic;
using UnityEngine;
using System.Text;

public class TestSessionLogger : MonoBehaviour
{
    public static TestSessionLogger Instance { get; private set; }

    [System.Serializable]
    public class LogEntry
    {
        public string action;
        public float timestamp;

        public LogEntry(string act, float time)
        {
            action = act;
            timestamp = time;
        }
    }

    [Header("Session Data")]
    public List<LogEntry> sessionLogs = new List<LogEntry>();
    public bool isSessionActive = false;
    private float startTime;

    [Header("Scoring")]
    public List<string> goldenPathCPR = new List<string>
    {
        "Shout",
        "Shake",
        "Unbutton",
        "HeadTilt",
        "CheckBreathing",
        "CallHelp",
        "CPR_Performed"
    };

    public List<string> goldenPathAED = new List<string>
    {
        "Shout",
        "Shake",
        "Unbutton",
        "HeadTilt",
        "CheckBreathing",
        "CallHelp",
        "AED_Open", // Specific to AED
        "AED_Pads", // Specific to AED
        "CPR_Performed"
    };
    
    private List<string> currentGoldenPath;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    public void StartSession(string scenarioType)
    {
        sessionLogs.Clear();
        isSessionActive = true;
        startTime = Time.time;
        
        // Select Golden Path
        if (scenarioType.ToLower() == "aed")
        {
            currentGoldenPath = goldenPathAED;
            Debug.Log("Test Session Started: AED Mode");
        }
        else
        {
            currentGoldenPath = goldenPathCPR;
            Debug.Log("Test Session Started: CPR Mode");
        }
    }

    public void LogAction(string actionName)
    {
        if (!isSessionActive) return;

        // Prevent duplicate spam for the same action if needed (optional)
        // For now, we log everything to see order.
        sessionLogs.Add(new LogEntry(actionName, Time.time - startTime));
        Debug.Log($"[Test Log] {actionName} at {Time.time - startTime:F2}s");
        
        // Feedback
        if (CPRScenarioManager.Instance != null && CPRScenarioManager.Instance.audioSource != null)
        {
           // Optional: simple click?
        }
    }

    private string GetTrans(string key, string fallback)
    {
        if (LocalizationManager.Instance != null)
        {
            string t = LocalizationManager.Instance.GetTranslation(key);
            if (t != key && !string.IsNullOrEmpty(t)) return t;
        }
        return fallback;
    }

    public string GenerateReport()
    {
        isSessionActive = false;
        StringBuilder sb = new StringBuilder();
        int score = 0;
        if (currentGoldenPath == null) currentGoldenPath = goldenPathCPR; // Fallback
        int maxScore = currentGoldenPath.Count;

        string t_title = GetTrans("report_title", "Test Session Report");
        string t_ok = GetTrans("report_ok", "OK");
        string t_missing = GetTrans("report_missing", "MISSING");

        sb.AppendLine($"<b>{t_title}</b>");
        sb.AppendLine("----------------");

        // Simple Check: Did we do the step?
        // Note: This doesn't strictly penalize order yet, just presence.
        foreach (var step in currentGoldenPath)
        {
            string t_step = GetTrans("step_" + step, step);

            bool found = sessionLogs.Exists(x => x.action == step);
            if (found)
            {
                sb.AppendLine($"[<color=green>{t_ok}</color>] {t_step}");
                score++;
            }
            else
            {
                sb.AppendLine($"[<color=red>{t_missing}</color>] {t_step}");
            }
        }

        // Check for extra/wrong steps?
        // For now, permissive.

        float percentage = (float)score / maxScore * 100f;
        sb.AppendLine("----------------");
        
        string scoreFormat = GetTrans("report_score", "Final Score: {0}%");
        sb.AppendLine($"<b>{string.Format(scoreFormat, percentage.ToString("F0"))}</b>");
        
        return sb.ToString();
    }
}
