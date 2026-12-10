using System;
using System.Collections;
using UnityEngine;

namespace Uncut
{
    public sealed class OllamaDialogueAdapter : MonoBehaviour
    {
        const float ClientTimeoutSeconds = 120f;
        const float ClientTimeoutGraceSeconds = 5f;
        const int MaximumResponseWords = 40;
        const int MaximumResponseCharacters = 600;

        [SerializeField] OllamaClient client;
        [SerializeField, Min(1f)] float responseTimeoutSeconds = 45f;

        bool networkRequestInFlight;
        int nextRequestId;
        int activeNetworkRequestId;
        int pendingRequestId;
        Action<string> pendingCallback;
        Coroutine responseTimeoutRoutine;
        Coroutine networkExpiryRoutine;

        public void GenerateHint(string investigationContext, string conversationHistory, string authoritativeHint, Action<string> onCompleted)
        {
            GenerateResponse(investigationContext, conversationHistory, "Gib mir einen Tipp.", authoritativeHint, onCompleted);
        }

        public void GenerateConversationResponse(string investigationContext, string conversationHistory, string userMessage, Action<string> onCompleted)
        {
            GenerateResponse(investigationContext, conversationHistory, userMessage, null, onCompleted);
        }

        void GenerateResponse(string investigationContext, string conversationHistory, string userMessage, string authoritativeHint, Action<string> onCompleted)
        {
            if (onCompleted == null) return;
            Debug.Log("[OLLAMA REQUEST] Adapter received Kim's message request.", this);
            if (!isActiveAndEnabled || string.IsNullOrWhiteSpace(userMessage) ||
                (authoritativeHint != null && string.IsNullOrWhiteSpace(authoritativeHint)))
            {
                Debug.LogError("[OLLAMA ERROR] Adapter is inactive or the message request is invalid.", this);
                onCompleted(null);
                return;
            }

            if (client == null || !client.isActiveAndEnabled)
            {
                Debug.LogError("[OLLAMA ERROR] No active OllamaClient is assigned.", this);
                onCompleted(null);
                return;
            }

            if (networkRequestInFlight)
            {
                Debug.LogError("[OLLAMA ERROR] A previous Ollama request is still in flight.", this);
                onCompleted(null);
                return;
            }

            int requestId = ++nextRequestId;
            networkRequestInFlight = true;
            activeNetworkRequestId = requestId;
            pendingRequestId = requestId;
            pendingCallback = onCompleted;
            responseTimeoutRoutine = StartCoroutine(ResponseTimeout(requestId));
            networkExpiryRoutine = StartCoroutine(ReleaseNetworkLock(requestId));

            Debug.Log($"[OLLAMA REQUEST] Adapter submitting request {requestId} to OllamaClient.", this);
            string prompt = BuildPrompt(investigationContext, conversationHistory, userMessage, authoritativeHint);
            client.GenerateText(prompt, response => CompleteRequest(requestId, response));
        }

        void OnDisable() => CancelPending();

        public void CancelPending()
        {
            pendingRequestId = 0;
            pendingCallback = null;
            if (responseTimeoutRoutine != null)
            {
                StopCoroutine(responseTimeoutRoutine);
                responseTimeoutRoutine = null;
            }
            if (networkExpiryRoutine != null)
            {
                StopCoroutine(networkExpiryRoutine);
                networkExpiryRoutine = null;
            }
            activeNetworkRequestId = 0;
            networkRequestInFlight = false;
            client?.CancelPendingRequest();
        }

        IEnumerator ResponseTimeout(int requestId)
        {
            float timeout = Mathf.Clamp(responseTimeoutSeconds, 1f, 60f);
            yield return new WaitForSecondsRealtime(timeout);
            if (pendingRequestId != requestId) yield break;

            responseTimeoutRoutine = null;
            Action<string> callback = pendingCallback;
            pendingRequestId = 0;
            pendingCallback = null;
            if (activeNetworkRequestId == requestId)
            {
                activeNetworkRequestId = 0;
                networkRequestInFlight = false;
                if (networkExpiryRoutine != null)
                {
                    StopCoroutine(networkExpiryRoutine);
                    networkExpiryRoutine = null;
                }
            }
            client?.CancelPendingRequest();
            Debug.LogError($"[OLLAMA ERROR] No response arrived within {timeout:0.#} seconds.", this);
            callback?.Invoke(null);
        }

        IEnumerator ReleaseNetworkLock(int requestId)
        {
            yield return new WaitForSecondsRealtime(ClientTimeoutSeconds + ClientTimeoutGraceSeconds);
            if (activeNetworkRequestId != requestId) yield break;

            networkRequestInFlight = false;
            activeNetworkRequestId = 0;
            networkExpiryRoutine = null;
            if (pendingRequestId == requestId)
            {
                Action<string> callback = pendingCallback;
                pendingRequestId = 0;
                pendingCallback = null;
                responseTimeoutRoutine = null;
                Debug.LogError("[OLLAMA ERROR] OllamaClient did not complete within its HTTP timeout.", this);
                callback?.Invoke(null);
            }
        }

        void CompleteRequest(int requestId, string response)
        {
            if (activeNetworkRequestId != requestId)
            {
                Debug.LogWarning($"[OLLAMA STALE] Ignored late response for request {requestId}.", this);
                return;
            }

            networkRequestInFlight = false;
            activeNetworkRequestId = 0;
            if (networkExpiryRoutine != null)
            {
                StopCoroutine(networkExpiryRoutine);
                networkExpiryRoutine = null;
            }

            if (pendingRequestId != requestId)
            {
                Debug.LogWarning("[OLLAMA INVALID] Late response ignored because the request timed out or its game session ended.", this);
                return;
            }
            if (responseTimeoutRoutine != null)
            {
                StopCoroutine(responseTimeoutRoutine);
                responseTimeoutRoutine = null;
            }

            Action<string> callback = pendingCallback;
            pendingRequestId = 0;
            pendingCallback = null;
            Debug.Log($"[OLLAMA RESPONSE] Raw generated message: {response ?? "<null>"}", this);
            string message = ValidateResponse(response, out string rejectionReason);
            if (rejectionReason != null)
            {
                Debug.LogError($"[OLLAMA ERROR] Generated response rejected: {rejectionReason}", this);
            }
            else
            {
                Debug.Log($"[OLLAMA SUCCESS] Generated message passed technical validation ({CountWords(message)} words).", this);
            }
            callback?.Invoke(message);
        }

        internal static string BuildPrompt(string investigationContext, string conversationHistory, string userMessage, string authoritativeHint)
        {
            string prompt =
                "Du bist Kim, eine professionelle, leicht geheimnisvolle Assistentin der UN//CUT-Redaktion.\n" +
                "Bestätigter Ermittlungsstand (einzige Faktenquelle):\n" +
                (investigationContext ?? string.Empty) +
                "\nBisheriger Chat (nur für Gesprächskontinuität, nicht als Faktenquelle):\n" +
                (conversationHistory ?? string.Empty) +
                "\nAntworte auf Deutsch, natürlich und direkt auf die aktuelle Frage. Beziehe passende entdeckte Informationen ein und stelle bei Bedarf eine Rückfrage. " +
                "Nutze nur bestätigte Fakten aus dem Ermittlungsstand. Erfinde keine Beweise, Personen oder Ereignisse, verrate oder erschließe keine unbekannte Lösung " +
                "und gib konkrete Handlungsempfehlungen oder Tipps nur, wenn der bezahlte Tipp angefragt wurde. " +
                "Wenn Informationen fehlen, sage das offen. Schreibe 15–35 Wörter und gib ausschließlich den Nachrichtentext aus.\n" +
                "Aktuelle Frage: " +
                (userMessage ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(authoritativeHint))
                prompt += "\nAutoritativer bezahlter Tipp: " + authoritativeHint;
            return prompt;
        }

        internal static string ValidateResponse(string response, out string rejectionReason)
        {
            rejectionReason = null;
            if (string.IsNullOrWhiteSpace(response))
            {
                rejectionReason = "Response is empty or whitespace-only.";
                return null;
            }

            if (response.Length > MaximumResponseCharacters)
            {
                rejectionReason = $"Response has {response.Length} characters; the maximum is {MaximumResponseCharacters}.";
                return null;
            }

            if (ContainsMarkup(response))
            {
                rejectionReason = "Rich-text markup characters '<' or '>' are not allowed.";
                return null;
            }

            foreach (char character in response)
            {
                if (char.IsControl(character))
                {
                    rejectionReason = $"Response contains unsupported control character U+{(int)character:X4}.";
                    return null;
                }
            }

            int wordCount = CountWords(response);
            if (wordCount > MaximumResponseWords)
            {
                rejectionReason = $"Response has {wordCount} words; the maximum is {MaximumResponseWords}.";
                return null;
            }

            return response;
        }

        static int CountWords(string text) =>
            string.IsNullOrWhiteSpace(text) ? 0 : text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length;

        static bool ContainsMarkup(string text) =>
            !string.IsNullOrEmpty(text) && (text.IndexOf('<') >= 0 || text.IndexOf('>') >= 0);
    }
}

