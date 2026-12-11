using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace UnityAi.Backend
{
    [Serializable]
    public sealed class BackendStatusResponse
    {
        public string service;
        public string status;
        public string utcTime;
        public int activeEntities;
    }

    [Serializable]
    public sealed class UpsertEntityPayload
    {
        public string id;
        public string type;
        public float x;
        public float y;
        public float z;
    }

    /// <summary>
    /// Connects the Unity runtime to the Aspire-orchestrated GameBackend service.
    /// Automatically reads GAME_BACKEND_URL injected by Aspire AppHost (`AddUnity(...).WithBackend(...)`).
    /// </summary>
    public sealed class AspireBackendClient : MonoBehaviour
    {
        public static AspireBackendClient Instance { get; private set; }

        [SerializeField] private string fallbackBackendUrl = "http://localhost:5000";
        [SerializeField] private bool checkStatusOnStart = true;

        public string BackendUrl { get; private set; }
        public BackendStatusResponse LastKnownStatus { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            string envUrl = Environment.GetEnvironmentVariable("GAME_BACKEND_URL");
            BackendUrl = string.IsNullOrWhiteSpace(envUrl)
                ? fallbackBackendUrl.TrimEnd('/')
                : envUrl.TrimEnd('/');
        }

        private void Start()
        {
            if (checkStatusOnStart)
            {
                StartCoroutine(CheckStatusCoroutine());
            }
        }

        public void CheckStatus(Action<BackendStatusResponse> onCompleted = null)
        {
            StartCoroutine(CheckStatusCoroutine(onCompleted));
        }

        public void ReportEntityState(string id, string type, Vector3 position, Action<bool> onCompleted = null)
        {
            StartCoroutine(ReportEntityStateCoroutine(id, type, position, onCompleted));
        }

        private IEnumerator CheckStatusCoroutine(Action<BackendStatusResponse> onCompleted = null)
        {
            string url = $"{BackendUrl}/api/status";
            using UnityWebRequest request = UnityWebRequest.Get(url);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                LastKnownStatus = JsonUtility.FromJson<BackendStatusResponse>(request.downloadHandler.text);
                Debug.Log($"[AspireBackendClient] Connected to {BackendUrl} (status: {LastKnownStatus?.status}, entities: {LastKnownStatus?.activeEntities})");
                onCompleted?.Invoke(LastKnownStatus);
            }
            else
            {
                Debug.LogWarning($"[AspireBackendClient] Backend unreachable at {url}: {request.error}");
                onCompleted?.Invoke(null);
            }
        }

        private IEnumerator ReportEntityStateCoroutine(string id, string type, Vector3 position, Action<bool> onCompleted)
        {
            string url = $"{BackendUrl}/api/entities";
            string json = JsonUtility.ToJson(new UpsertEntityPayload
            {
                id = id,
                type = type,
                x = position.x,
                y = position.y,
                z = position.z
            });

            using UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer()
            };
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            bool ok = request.result == UnityWebRequest.Result.Success;
            if (!ok)
            {
                Debug.LogWarning($"[AspireBackendClient] Failed to report entity '{id}': {request.error}");
            }

            onCompleted?.Invoke(ok);
        }
    }
}
