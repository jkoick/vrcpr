using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

using Unity.WebRTC;

// Alias for convenience
using C = System.Threading.CancellationToken;

public class QuestScreenReceiver : MonoBehaviour
{
    [SerializeField] private RawImage targetDisplay;
    [SerializeField] private string signalingServerUrl = "ws://192.168.10.51:8888"; // Ensure IP matches Android

    // Capture main thread context
    private SynchronizationContext mainThreadContext;

    private RTCPeerConnection peerConnection;
    private ClientWebSocket webSocket;
    private CancellationTokenSource cts;
    private ConcurrentQueue<string> messageQueue = new ConcurrentQueue<string>();

    private void Start()
    {
        mainThreadContext = SynchronizationContext.Current;

        // Load persisted IP if available into the URL, but don't connect yet
        string savedIP = PlayerPrefs.GetString("ServerIP", "");
        if (!string.IsNullOrEmpty(savedIP))
        {
            signalingServerUrl = $"ws://{savedIP}:8888";
        }

        if (targetDisplay != null) targetDisplay.color = new Color(0, 0, 0, targetDisplay.color.a); // Start with Black, preserve alpha
        
        StartCoroutine(WebRTC.Update());
        ConnectToSignalingServer(); 
        Debug.LogWarning("QuestScreenReceiver: UNITY_WEBRTC symbol not defined. WebRTC logic is disabled.");
    }

    public void SetServerUrl(string url)
    {
        signalingServerUrl = url;
    }

    public void Connect()
    {
        ConnectToSignalingServer();
    }

    private async void ConnectToSignalingServer()
    {
        // FIX: Prevent Duplicate Connections
        if (webSocket != null)
        {
            if (webSocket.State == WebSocketState.Open)
            {
                Debug.Log("QuestScreenReceiver: Already connected to Signaling Server. Reusing connection.");
                return;
            }
            // If active but not open (e.g. Aborted), dispose it first
            webSocket.Dispose();
        }

        webSocket = new ClientWebSocket();
        cts = new CancellationTokenSource();

        try
        {
            Debug.Log($"QuestScreenReceiver: Attempting connection to Signaling Server: {signalingServerUrl}");
            Uri serverUri = new Uri(signalingServerUrl);
            using (var tcpClient = new System.Net.Sockets.TcpClient())
            {
                var connectTask = tcpClient.ConnectAsync(serverUri.Host, serverUri.Port);
                if (await Task.WhenAny(connectTask, Task.Delay(3000)) != connectTask)
                {
                    Debug.LogError($"QuestScreenReceiver: TCP Handshake failed (Timeout) to {serverUri.Host}:{serverUri.Port}");
                    mainThreadContext.Post(_ => { if(targetDisplay != null) targetDisplay.color = new Color(Color.red.r, Color.red.g, Color.red.b, targetDisplay.color.a); }, null);
                    return;
                }
            }

            var wsConnectTask = webSocket.ConnectAsync(serverUri, cts.Token);
            var timeoutTask = Task.Delay(5000);
            
            if (await Task.WhenAny(wsConnectTask, timeoutTask) == timeoutTask)
            {
                throw new TimeoutException($"WebSocket Connection timed out after 5 seconds to {signalingServerUrl}");
            }
            await wsConnectTask; // Propagate any connection errors
            
            Debug.Log($"QuestScreenReceiver: WebSocket Connected successfully to {signalingServerUrl}");
            mainThreadContext.Post(_ => { if(targetDisplay != null) targetDisplay.color = new Color(Color.yellow.r, Color.yellow.g, Color.yellow.b, targetDisplay.color.a); }, null); // Yellow = WS Connected
            
            _ = ReceiveLoop();
        }
        catch (Exception e)
        {
            Debug.LogError($"QuestScreenReceiver: Connection failed to {signalingServerUrl}. Error: {e.Message}");
            mainThreadContext.Post(_ => { if(targetDisplay != null) targetDisplay.color = new Color(Color.red.r, Color.red.g, Color.red.b, targetDisplay.color.a); }, null); // Red = WS Failed
        }
    }

    private async Task ReceiveLoop()
    {
        var buffer = new byte[8192];
        try
        {
            while (webSocket.State == WebSocketState.Open && !cts.IsCancellationRequested)
            {
                var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
                if (result.MessageType == WebSocketMessageType.Text)
                {
                    string message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    messageQueue.Enqueue(message);
                }
                else if (result.MessageType == WebSocketMessageType.Close)
                {
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, C.None);
                }
            }
        }
        catch (Exception)
        {
        }
    }

    private void Update()
    {
        while (messageQueue.TryDequeue(out string message))
        {
            HandleSignalingMessage(JsonUtility.FromJson<SignalingMessage>(message));
        }
    }

    private void HandleSignalingMessage(SignalingMessage msg)
    {
        if (msg.type == "offer")
        {
            StartCoroutine(HandleOffer(msg.sdp));
        }
        else if (msg.type == "candidate")
        {
            if (peerConnection != null)
            {
                var candidate = new RTCIceCandidate(new RTCIceCandidateInit { candidate = msg.candidate, sdpMid = msg.sdpMid, sdpMLineIndex = msg.sdpMLineIndex });
                peerConnection.AddIceCandidate(candidate);
            }
            else
            {
                Debug.LogWarning($"[Receiver] Received candidate but PeerConnection is null");
            }
        }
    }

    private IEnumerator HandleOffer(string sdp)
    {
        if (peerConnection != null) peerConnection.Close();

        var config = GetRTCConfiguration();
        peerConnection = new RTCPeerConnection(ref config);

        peerConnection.OnConnectionStateChange = state => {
        };

        peerConnection.OnIceConnectionChange = state => {
            if (state == RTCIceConnectionState.Connected || state == RTCIceConnectionState.Completed)
                 mainThreadContext.Post(_ => { if(targetDisplay != null) targetDisplay.color = new Color(Color.magenta.r, Color.magenta.g, Color.magenta.b, targetDisplay.color.a); }, null); // Magenta = ICE Connected
        };

        peerConnection.OnTrack = e => {
            if (e.Track is VideoStreamTrack videoTrack)
            {
                // Feedback: Connection Logic OK
                mainThreadContext.Post(_ => { if(targetDisplay != null) targetDisplay.color = new Color(Color.green.r, Color.green.g, Color.green.b, targetDisplay.color.a); }, null);

                videoTrack.OnVideoReceived += tex =>
                {
                    // Ensure UI update is on main thread
                    mainThreadContext.Post(_ => {
                         if (targetDisplay != null) {
                             targetDisplay.texture = tex;
                             targetDisplay.color = new Color(1, 1, 1, targetDisplay.color.a); // Restore white for video, preserve alpha
                         }
                    }, null);
                };
            }
        };

        peerConnection.OnIceCandidate = candidate => {
            // Visual feedback: Generating Candidates
            mainThreadContext.Post(_ => { if(targetDisplay != null) targetDisplay.color = new Color(Color.cyan.r, Color.cyan.g, Color.cyan.b, targetDisplay.color.a); }, null); // Cyan = Generating Candidates
            SendSignalingMessage(new SignalingMessage { type = "candidate", candidate = candidate.Candidate, sdpMid = candidate.SdpMid, sdpMLineIndex = candidate.SdpMLineIndex });
        };

        var desc = new RTCSessionDescription { type = RTCSdpType.Offer, sdp = sdp };
        var op = peerConnection.SetRemoteDescription(ref desc);
        yield return op;

        if (op.IsError)
        {
            yield break;
        }

        var op2 = peerConnection.CreateAnswer();
        yield return op2;

        if (op2.IsError)
        {
            yield break;
        }

        var answerDesc = op2.Desc;
        var op3 = peerConnection.SetLocalDescription(ref answerDesc);
        yield return op3;

        SendSignalingMessage(new SignalingMessage { type = "answer", sdp = answerDesc.sdp });
    }

    private async void SendSignalingMessage(SignalingMessage msg)
    {
        if (webSocket != null && webSocket.State == WebSocketState.Open)
        {
            string json = JsonUtility.ToJson(msg);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            await webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, C.None);
        }
    }

    private RTCConfiguration GetRTCConfiguration()
    {
        RTCConfiguration config = default;
        // Important: Use Google STUN server to help connectivity
        config.iceServers = new[] { new RTCIceServer { urls = new[] { "stun:stun.l.google.com:19302" } } };
        return config;
    }

    private void OnDestroy()
    {
        cts?.Cancel();
        webSocket?.Dispose();
        peerConnection?.Close();
        peerConnection?.Dispose();
    }
}

[Serializable]
public class SignalingMessage
{
    public string type;
    public string sdp;
    public string candidate;
    public string sdpMid;
    public int? sdpMLineIndex;
}
