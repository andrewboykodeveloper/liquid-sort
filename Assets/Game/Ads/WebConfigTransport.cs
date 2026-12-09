using System;
using UnityEngine.Networking;

namespace Game.Ads
{
    public sealed class WebConfigTransport : IConfigTransport
    {
        private readonly string _url;

        public WebConfigTransport(string url)
        {
            if (!url.StartsWith("https://", StringComparison.Ordinal))
            {
                throw new ArgumentException("the config comes over HTTPS only", nameof(url));
            }

            _url = url;
        }

        public void Fetch(string etag, Action<FetchResult> done)
        {
            var limit = new LimitedDownload(AdsConfig.MaxBytes);
            var request = new UnityWebRequest(_url, UnityWebRequest.kHttpVerbGET, limit, null)
            {
                timeout = ConfigClient.TimeoutSeconds,
                redirectLimit = 0,
            };
            if (etag != null)
            {
                request.SetRequestHeader("If-None-Match", etag);
            }

            request.SendWebRequest().completed += _ =>
            {
                FetchResult result;
                if (limit.TooLarge)
                {
                    result = FetchResult.Failed("the answer is over 64 KiB");
                }
                else if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.DataProcessingError)
                {
                    result = FetchResult.Failed("no answer: " + request.error);
                }
                else if (request.responseCode == 304)
                {
                    result = FetchResult.NotModified();
                }
                else if (request.responseCode == 200)
                {
                    result = FetchResult.Ok(limit.Text, request.GetResponseHeader("ETag"));
                }
                else
                {
                    result = FetchResult.Failed("HTTP " + request.responseCode);
                }

                request.Dispose();
                done(result);
            };
        }

        private sealed class LimitedDownload : DownloadHandlerScript
        {
            private readonly int _max;
            private readonly System.IO.MemoryStream _bytes = new System.IO.MemoryStream();

            public LimitedDownload(int max)
            {
                _max = max;
            }

            public bool TooLarge { get; private set; }

            public string Text => System.Text.Encoding.UTF8.GetString(_bytes.ToArray());

            protected override bool ReceiveData(byte[] data, int dataLength)
            {
                if (_bytes.Length + dataLength > _max)
                {
                    TooLarge = true;
                    return false;
                }

                _bytes.Write(data, 0, dataLength);
                return true;
            }
        }
    }
}
