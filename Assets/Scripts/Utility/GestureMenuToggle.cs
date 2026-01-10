using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.Gestures;

namespace UnityEngine.XR.Hands.Samples.GestureSample
{
    /// <summary>
    /// Toggles the Main Menu when a specific gesture (e.g. Call/Shaka) is performed.
    /// Based on SimpleStaticHandGesture.
    /// </summary>
    public class GestureMenuToggle : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        [Tooltip("The hand tracking events component to subscribe to.")]
        XRHandTrackingEvents m_HandTrackingEvents;

        [SerializeField]
        [Tooltip("The hand shape/pose that triggers the toggle (e.g. Shaka).")]
        ScriptableObject m_GestureToDetect;

        [Header("Settings")]
        [SerializeField]
        [Tooltip("Time in seconds the gesture must be held.")]
        float m_MinimumHoldTime = 0.5f;

        [SerializeField]
        [Tooltip("Time in seconds to wait before allowing another toggle (Cooldown).")]
        float m_ToggleCooldown = 1.0f;

        [SerializeField]
        [Tooltip("Interval to check gesture conditions.")]
        float m_DetectionInterval = 0.1f;

        // Internal State
        XRHandShape m_HandShape;
        XRHandPose m_HandPose;
        
        bool m_IsGestureCurrentlyDetected;
        float m_HoldStartTime;
        float m_LastToggleTime;
        float m_LastCheckTime;

        void OnEnable()
        {
            if (m_HandTrackingEvents != null)
                m_HandTrackingEvents.jointsUpdated.AddListener(OnJointsUpdated);

            m_HandShape = m_GestureToDetect as XRHandShape;
            m_HandPose = m_GestureToDetect as XRHandPose;
        }

        void OnDisable()
        {
            if (m_HandTrackingEvents != null)
                m_HandTrackingEvents.jointsUpdated.RemoveListener(OnJointsUpdated);
        }

        void OnJointsUpdated(XRHandJointsUpdatedEventArgs eventArgs)
        {
            // interval check
            if (Time.time < m_LastCheckTime + m_DetectionInterval) return;
            m_LastCheckTime = Time.time;

            if (m_HandTrackingEvents == null) { Debug.LogError("HandTrackingEvents null"); return; }
            if (m_GestureToDetect == null) { Debug.LogError("GestureToDetect null"); return; }
            
            // Cooldown check
            if (Time.time < m_LastToggleTime + m_ToggleCooldown) return;

            // Detect
            bool detected = false;
            
            // Helpful Debug
            // Debug.Log($"GestureMenuToggle: Checking. IsTracked={m_HandTrackingEvents.handIsTracked}");

            if (m_HandTrackingEvents.handIsTracked)
            {
                if (m_HandShape != null) 
                {
                     // Debug.Log($"GestureMenuToggle: Check Shape {m_HandShape.name}"); 
                     if (m_HandShape.CheckConditions(eventArgs)) detected = true;
                }
                else if (m_HandPose != null) 
                {
                     // Debug.Log($"GestureMenuToggle: Check Pose {m_HandPose.name}");
                     if(m_HandPose.CheckConditions(eventArgs)) detected = true;
                }
            }

            // State Logic
            if (detected)
            {
                if (!m_IsGestureCurrentlyDetected)
                {
                    Debug.Log("GestureMenuToggle: Gesture DETECTED (Start Hold)");
                    // Newly detected
                    m_IsGestureCurrentlyDetected = true;
                    m_HoldStartTime = Time.time;
                }
                else
                {
                    // Still detected, check hold time
                    // Debug.Log($"GestureMenuToggle: Holding... {(Time.time - m_HoldStartTime):F2}/{m_MinimumHoldTime}");
                    if (Time.time - m_HoldStartTime >= m_MinimumHoldTime)
                    {
                        PerformToggle();
                    }
                }
            }
            else
            {
                if (m_IsGestureCurrentlyDetected)
                {
                     Debug.Log("GestureMenuToggle: Gesture LOST");
                }
                m_IsGestureCurrentlyDetected = false;
            }
        }

        void PerformToggle()
        {
            Debug.Log("GestureMenuToggle: Gesture Held! Toggling Menu.");
            
            if (SceneControl.Instance != null)
            {
                SceneControl.Instance.ToggleMenu();
            }
            else
            {
                Debug.LogWarning("GestureMenuToggle: SceneControl Instance not found.");
            }

            // Reset state and apply cooldown
            m_IsGestureCurrentlyDetected = false; // Force release requirement? 
            // Actually, if they keep holding, we might toggle again? 
            // Better to force release or just use cooldown.
            m_LastToggleTime = Time.time;
        }
    }
}
