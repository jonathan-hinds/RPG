using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using UnityEngine;
using UnityEngine.Networking;

namespace RPGClone.Multiplayer
{
    public static class MMORealmApi
    {
        private static readonly Lazy<string> SimulationSecret = new(() => MMORealmConfiguration.ReadServerFile("simulation.secret"));

        public static async Task<T> SendAsync<T>(string path, object body = null)
        {
            using UnityWebRequest request = new(MMORealmConfiguration.ApiUrl + path, body == null ? "GET" : "POST");
            request.downloadHandler = new DownloadHandlerBuffer();
            request.certificateHandler = new RealmCertificateHandler();
            request.timeout = 20;
            request.redirectLimit = 0;
            if (path.StartsWith("/internal/", StringComparison.Ordinal))
                request.SetRequestHeader("X-Realm-Secret", SimulationSecret.Value);
            else if (path != "/health")
                request.SetRequestHeader("Authorization", "Bearer " + AuthenticationService.Instance.AccessToken);
            if (body != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();
            if (request.result != UnityWebRequest.Result.Success)
            {
                ErrorResponse error = null;
                try { error = JsonUtility.FromJson<ErrorResponse>(request.downloadHandler.text); } catch (ArgumentException) { }
                throw new InvalidOperationException(error?.error ?? $"Realm connection failed ({request.responseCode}). {request.error}");
            }
            return JsonUtility.FromJson<T>(request.downloadHandler.text);
        }

        [Serializable] private sealed class ErrorResponse { public string error; }
        private sealed class RealmCertificateHandler : CertificateHandler
        {
            protected override bool ValidateCertificate(byte[] certificateData)
            {
                using SHA256 hash = SHA256.Create();
                string fingerprint = BitConverter.ToString(hash.ComputeHash(certificateData)).Replace("-", "").ToLowerInvariant();
                return string.Equals(fingerprint, MMORealmConfiguration.CertificateFingerprint, StringComparison.Ordinal);
            }
        }
    }
}
