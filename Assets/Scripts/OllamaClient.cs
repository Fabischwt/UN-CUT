using System;
using System.Collections;
using System.Globalization;
using Stopwatch = System.Diagnostics.Stopwatch;
using UnityEngine;
using UnityEngine.Networking;

public class OllamaClient : MonoBehaviour
{
    [Header("Ollama Settings")]
    [SerializeField] private string model = "qwen3:4b-instruct";

    UnityWebRequest activeRequest;

    public void CancelPendingRequest()
    {
        activeRequest?.Abort();
        activeRequest = null;
    }

    private void OnDisable() => CancelPendingRequest();

    private string url = "http://localhost:11434/api/generate";

    [Serializable]
    private class OllamaRequest
    {
        public string model;
        public string prompt;
        public bool stream;
        public string keep_alive;
        public OllamaOptions options;
    }

    [Serializable]
    private class OllamaOptions
    {
        public int num_predict;
    }

#pragma warning disable 0649
    [Serializable]
    private class OllamaResponse
    {
        public string response;
        public long total_duration;
        public long load_duration;
        public long prompt_eval_duration;
        public int prompt_eval_count;
        public int eval_count;
        public long eval_duration;
    }
#pragma warning restore 0649

    public void GenerateText(string prompt, Action<string> onResult)
    {
        StartCoroutine(SendRequest(prompt, onResult));
    }

    private IEnumerator SendRequest(string prompt, Action<string> onResult)
    {
        OllamaRequest data = new OllamaRequest
        {
            model = model,
            prompt = prompt,
            stream = false,
            keep_alive = "10m",
            options = new OllamaOptions { num_predict = 80 }
        };

        string json = JsonUtility.ToJson(data);

        using (UnityWebRequest request =
            UnityWebRequest.Post(url, json, "application/json"))
        {
            activeRequest = request;
            request.timeout = 120;
            Stopwatch stopwatch = Stopwatch.StartNew();
            int promptLength = prompt == null ? 0 : prompt.Length;
            Debug.Log($"[OLLAMA REQUEST] Start model={model}, promptChars={promptLength}, stream=false, num_predict=80, keep_alive=10m.", this);

            yield return request.SendWebRequest();
            stopwatch.Stop();
            if (activeRequest == request) activeRequest = null;

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[OLLAMA SUCCESS] HTTP {request.responseCode} completed in {stopwatch.Elapsed.TotalSeconds.ToString("F2", CultureInfo.InvariantCulture)}s.", this);
                OllamaResponse response;
                try
                {
                    response = JsonUtility.FromJson<OllamaResponse>(request.downloadHandler.text);
                }
                catch (ArgumentException error)
                {
                    Debug.LogError($"[OLLAMA INVALID] Response JSON could not be parsed: {error.Message}", this);
                    onResult?.Invoke(null);
                    yield break;
                }

                if (response != null)
                {
                    Debug.Log(
                        $"[OLLAMA SUCCESS] Ollama timings: total={Seconds(response.total_duration)}s, " +
                        $"load={Seconds(response.load_duration)}s, prompt_eval_count={response.prompt_eval_count}, " +
                        $"prompt_eval={Seconds(response.prompt_eval_duration)}s, eval_count={response.eval_count}, " +
                        $"eval={Seconds(response.eval_duration)}s.",
                        this);
                }

                if (response != null &&
                    !string.IsNullOrWhiteSpace(response.response))
                {
                    Debug.Log($"[OLLAMA SUCCESS] Raw generated text: {response.response}", this);
                    onResult?.Invoke(response.response.Trim());
                }
                else
                {
                    Debug.LogWarning("[OLLAMA INVALID] Ollama returned an empty response.", this);
                    onResult?.Invoke(null);
                }
            }
            else
            {
                Debug.LogError(
                    $"[OLLAMA INVALID] HTTP request failed after {stopwatch.Elapsed.TotalSeconds.ToString("F2", CultureInfo.InvariantCulture)}s: {request.error}",
                    this);
                onResult?.Invoke(null);
            }
        }
    }

    private static string Seconds(long nanoseconds) =>
        (nanoseconds / 1_000_000_000d).ToString("F2", CultureInfo.InvariantCulture);
}
