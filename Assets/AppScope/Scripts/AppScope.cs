using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Text;
using System.Security.Cryptography;
using System.Collections;
using System.Collections.Generic;

#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class AppScope : MonoBehaviour
{
    [SerializeField] private string appBundleID = "";
    [SerializeField] private string developerKey = "";
    private const string FIRST_LAUNCH_KEY = "AppScope_FirstLaunch";
    private const string INSTANCE_ID_KEY = "AppScope_InstanceID";
    private const string API_ENDPOINT = "https://hq.appscope.co/install/";

    private string deviceFingerprint;
    private string clickId;

    void Awake()
    {
        if (string.IsNullOrEmpty(appBundleID) || string.IsNullOrEmpty(developerKey))
        {
            Debug.LogError("AppScope: App Bundle ID and Developer Key must be set in the Inspector!");
            Debug.LogError("AppScope: Please select the AppScope prefab and fill in these required fields.");
            return;
        }

        // Ensure singleton behavior
        if (FindObjectsOfType<AppScope>().Length > 1)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);

        InitializeAnalytics();
    }

    private void InitializeAnalytics()
    {
        // Generate or retrieve instance ID
        string instanceId = PlayerPrefs.GetString(INSTANCE_ID_KEY, "");
        if (string.IsNullOrEmpty(instanceId))
        {
            instanceId = Guid.NewGuid().ToString();
            PlayerPrefs.SetString(INSTANCE_ID_KEY, instanceId);
            PlayerPrefs.Save();
        }

        // Generate device fingerprint
        deviceFingerprint = GenerateDeviceFingerprint(instanceId);

        // Check if first launch
        bool isFirstLaunch = !PlayerPrefs.HasKey(FIRST_LAUNCH_KEY);
        if (isFirstLaunch)
        {
            PlayerPrefs.SetInt(FIRST_LAUNCH_KEY, 1);
            PlayerPrefs.Save();

            // Get install referrer data and send install event
            StartCoroutine(GetInstallReferrerAndTrack());
        }
    }

    private string GenerateDeviceFingerprint(string instanceId)
    {
        string rawData = instanceId;

        // Add additional stable device info (privacy-safe)
        rawData += SystemInfo.deviceModel;
        rawData += SystemInfo.deviceType.ToString();
        rawData += SystemInfo.operatingSystem;

        // Hash the combined data
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawData));
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
            {
                builder.Append(bytes[i].ToString("x2"));
            }
            return builder.ToString();
        }
    }

    private IEnumerator GetInstallReferrerAndTrack()
    {
        Debug.Log("AppScope: Starting install referrer tracking process");
        
#if UNITY_ANDROID
        // Check if Install Referrer API is available
        if (IsInstallReferrerAvailable())
        {
            Debug.Log("AppScope: Install Referrer API is available, attempting to connect");
            
            // Access Google Play Install Referrer
            try
            {
                using (var referrerClientClass = new AndroidJavaClass("com.android.installreferrer.api.InstallReferrerClient"))
                {
                    var currentActivity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
                    Debug.Log("AppScope: Got current activity, creating InstallReferrer client");
                    
                    using (var builder = referrerClientClass.CallStatic<AndroidJavaObject>("newBuilder", currentActivity))
                    {
                        var client = builder.Call<AndroidJavaObject>("build");
                        Debug.Log("AppScope: InstallReferrer client built successfully");
                        
                        var callback = new InstallReferrerCallback((referrer) =>
                        {
                            Debug.Log($"AppScope: InstallReferrer callback received with referrer: '{referrer ?? "null"}'");
                            clickId = ParseClickId(referrer);
                            Debug.Log($"AppScope: Parsed clickId: '{clickId ?? "null"}'");
                            StartCoroutine(SendInstallEvent());
                        }, client);
                        
                        Debug.Log("AppScope: Starting connection to InstallReferrer service");
                        client.Call("startConnection", callback);
                        yield break; // Exit early if successful
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"AppScope: Install referrer API failed with exception: {e.Message}");
                Debug.LogError($"AppScope: Exception stack trace: {e.StackTrace}");
            }
        }
        else
        {
            Debug.LogWarning("AppScope: Install Referrer API not available - library not included in build");
        }
        
        Debug.Log("AppScope: Attempting fallback referrer detection");
        // Fallback: Try to get referrer from Intent extras
        TryGetReferrerFromIntent();
#else
        Debug.Log("AppScope: Not on Android platform, skipping install referrer");
#endif
        Debug.Log("AppScope: Proceeding to send install event");
        StartCoroutine(SendInstallEvent());
        yield return null;
    }

#if UNITY_ANDROID
    private bool IsInstallReferrerAvailable()
    {
        try
        {
            var referrerClientClass = new AndroidJavaClass("com.android.installreferrer.api.InstallReferrerClient");
            return referrerClientClass != null;
        }
        catch
        {
            return false;
        }
    }

    private void TryGetReferrerFromIntent()
    {
        try
        {
            Debug.Log("AppScope: Attempting fallback referrer detection from Intent");
            var currentActivity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
            var intent = currentActivity.Call<AndroidJavaObject>("getIntent");
            
            if (intent != null)
            {
                Debug.Log("AppScope: Got Intent object, checking for extras");
                var extras = intent.Call<AndroidJavaObject>("getExtras");
                if (extras != null)
                {
                    Debug.Log("AppScope: Intent has extras bundle");
                    
                    // Try different possible keys for referrer data
                    string[] referrerKeys = { "referrer", "install_referrer", "referrer_url" };
                    
                    foreach (string key in referrerKeys)
                    {
                        try
                        {
                            var referrer = extras.Call<string>("getString", key);
                            if (!string.IsNullOrEmpty(referrer))
                            {
                                Debug.Log($"AppScope: Found referrer in Intent extras with key '{key}': {referrer}");
                                clickId = ParseClickId(referrer);
                                return;
                            }
                            else
                            {
                                Debug.Log($"AppScope: No referrer found for key '{key}'");
                            }
                        }
                        catch (Exception keyEx)
                        {
                            Debug.Log($"AppScope: Exception checking key '{key}': {keyEx.Message}");
                        }
                    }
                    
                    Debug.Log("AppScope: No referrer data found in any Intent extras");
                }
                else
                {
                    Debug.Log("AppScope: Intent extras bundle is null");
                }
                
                // Also try to get the data URI from the intent
                try
                {
                    var dataUri = intent.Call<AndroidJavaObject>("getData");
                    if (dataUri != null)
                    {
                        var uriString = dataUri.Call<string>("toString");
                        Debug.Log($"AppScope: Intent data URI: {uriString}");
                    }
                    else
                    {
                        Debug.Log("AppScope: Intent data URI is null");
                    }
                }
                catch (Exception uriEx)
                {
                    Debug.Log($"AppScope: Exception getting Intent data URI: {uriEx.Message}");
                }
            }
            else
            {
                Debug.Log("AppScope: Intent object is null");
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"AppScope: Fallback referrer detection failed: {e.Message}");
            Debug.LogWarning($"AppScope: Exception stack trace: {e.StackTrace}");
        }
    }
#endif

    private string ParseClickId(string referrer)
    {
        Debug.Log($"AppScope: ParseClickId called with referrer string: '{referrer ?? "null"}'");
        
        if (string.IsNullOrEmpty(referrer))
        {
            Debug.Log("AppScope: Referrer string is null or empty, returning null");
            return null;
        }

        Debug.Log($"AppScope: Parsing query string from referrer: {referrer}");
        var queryParams = HttpUtility.ParseQueryString(referrer);
        
        Debug.Log($"AppScope: Parsed {queryParams.Count} query parameters:");
        foreach (var kvp in queryParams)
        {
            Debug.Log($"AppScope: Query param - Key: '{kvp.Key}', Value: '{kvp.Value}'");
        }
        
        string clickIdValue = queryParams.ContainsKey("refcid") ? queryParams["refcid"] : null;
        Debug.Log($"AppScope: Looking for 'refcid' parameter, found: '{clickIdValue ?? "null"}'");
        
        // Also check for other common referrer parameters for debugging
        string[] commonParams = { "utm_source", "utm_medium", "utm_campaign", "gclid", "fbclid" };
        foreach (string param in commonParams)
        {
            if (queryParams.ContainsKey(param))
            {
                Debug.Log($"AppScope: Found additional parameter '{param}': '{queryParams[param]}'");
            }
        }
        
        return clickIdValue;
    }

    private IEnumerator SendInstallEvent()
    {
        Debug.Log("AppScope: Preparing to send install event");
        Debug.Log($"AppScope: Current values - deviceFingerprint: '{deviceFingerprint?.Substring(0, Math.Min(16, deviceFingerprint?.Length ?? 0))}...', clickId: '{clickId ?? "null"}'");
        
        string url = API_ENDPOINT + appBundleID;
        Debug.Log($"AppScope: Sending to URL: {url}");
        
        // Create a proper serializable class for JSON
        var payload = new InstallEventPayload
        {
            developerKey = this.developerKey,
            deviceFingerprint = this.deviceFingerprint,
            clickId = this.clickId
        };

        string json = JsonUtility.ToJson(payload);
        Debug.Log($"AppScope: JSON payload: {json}");
        
        byte[] body = Encoding.UTF8.GetBytes(json);
        Debug.Log($"AppScope: Payload size: {body.Length} bytes");

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            Debug.Log("AppScope: Sending web request...");
            yield return request.SendWebRequest();

            Debug.Log($"AppScope: Web request completed with result: {request.result}");
            Debug.Log($"AppScope: Response code: {request.responseCode}");
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("AppScope: Install event sent successfully");
                Debug.Log($"AppScope: Server response: {request.downloadHandler.text}");
            }
            else
            {
                Debug.LogError($"AppScope: Failed to send install event: {request.error}");
                Debug.LogError($"AppScope: Response code: {request.responseCode}");
                Debug.LogError($"AppScope: Response body: {request.downloadHandler.text}");
            }
        }
    }

    [System.Serializable]
    private class InstallEventPayload
    {
        public string developerKey;
        public string deviceFingerprint;
        public string clickId;
    }

#if UNITY_ANDROID
    private class InstallReferrerCallback : AndroidJavaProxy
    {
        private Action<string> callback;
        private AndroidJavaObject client;

        public InstallReferrerCallback(Action<string> callback, AndroidJavaObject client) 
            : base("com.android.installreferrer.api.InstallReferrerStateListener")
        {
            this.callback = callback;
            this.client = client;
        }

        public void onInstallReferrerSetupFinished(int responseCode)
        {
            Debug.Log($"AppScope: Install referrer setup finished with response code: {responseCode}");
            
            try
            {
                if (responseCode == 0) // INSTALL_REFERRER_RESPONSE_OK
                {
                    Debug.Log("AppScope: Install referrer response OK, getting referrer details");
                    using (var referrerDetails = client.Call<AndroidJavaObject>("getInstallReferrer"))
                    {
                        if (referrerDetails != null)
                        {
                            string referrer = referrerDetails.Call<string>("getInstallReferrer");
                            Debug.Log($"AppScope: Raw install referrer string: '{referrer ?? "null"}'");
                            
                            // Get additional referrer info for debugging
                            try
                            {
                                long clickTime = referrerDetails.Call<long>("getReferrerClickTimestampSeconds");
                                long installTime = referrerDetails.Call<long>("getInstallBeginTimestampSeconds");
                                Debug.Log($"AppScope: Referrer click time: {clickTime}, install time: {installTime}");
                            }
                            catch (Exception timeEx)
                            {
                                Debug.Log($"AppScope: Could not get referrer timestamps: {timeEx.Message}");
                            }
                            
                            callback?.Invoke(referrer);
                        }
                        else
                        {
                            Debug.LogWarning("AppScope: Install referrer details object is null");
                            callback?.Invoke(null);
                        }
                    }
                }
                else
                {
                    string errorMsg = GetReferrerErrorMessage(responseCode);
                    Debug.LogWarning($"AppScope: Install referrer setup failed with code: {responseCode} ({errorMsg})");
                    callback?.Invoke(null);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"AppScope: Error getting install referrer: {e.Message}");
                Debug.LogError($"AppScope: Exception stack trace: {e.StackTrace}");
                callback?.Invoke(null);
            }
            finally
            {
                // Clean up the client connection
                try
                {
                    Debug.Log("AppScope: Closing install referrer client connection");
                    client?.Call("endConnection");
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"AppScope: Error closing install referrer client: {e.Message}");
                }
            }
        }

        public void onInstallReferrerServiceDisconnected()
        {
            Debug.LogWarning("AppScope: Install referrer service disconnected");
            callback?.Invoke(null);
        }
        
        private string GetReferrerErrorMessage(int responseCode)
        {
            switch (responseCode)
            {
                case 1: return "SERVICE_UNAVAILABLE";
                case 2: return "FEATURE_NOT_SUPPORTED"; 
                case 3: return "SERVICE_DISCONNECTED";
                case 4: return "DEVELOPER_ERROR";
                case 5: return "SERVICE_TIMEOUT";
                default: return "UNKNOWN_ERROR";
            }
        }
    }
#endif
}