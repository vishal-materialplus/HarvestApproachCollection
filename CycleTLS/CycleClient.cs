using CycleTLS.Helpers;
using CycleTLS.Interfaces;
using CycleTLS.Models;
using Newtonsoft.Json;
using System;
using System.Threading;
using System.Threading.Tasks;
using WebSocket4Net;

namespace CycleTLS
{
    public class CycleClient : ICycleClient
    {
        private WebSocket CycleWS;
        private TaskCompletionSource<string> WSResponseTask;

        public CycleClient(Uri cycleWS)
        {
            CycleWS = new WebSocket(cycleWS.ToString());
            CycleWS.MessageReceived += (sender, e) =>
            {
                WSResponseTask?.TrySetResult(e.Message);
            };

            CycleWS.Opened += (sender, e) => { };
            CycleWS.Error += (sender, e) => { WSResponseTask?.TrySetException(e.Exception); };
            CycleWS.Closed += (sender, e) => { WSResponseTask?.TrySetCanceled(); };

            CycleWS.Open();
            WaitForConnection();
        }

        private void WaitForConnection()
        {
            int retries = 0;
            while (CycleWS.State != WebSocketState.Open && retries < 10)
            {
                Thread.Sleep(500);
                retries++;
            }

            if (CycleWS.State != WebSocketState.Open)
                throw new Exception("Failed to open WebSocket connection.");
        }

        public async Task<CycleResponse> SendAsync(CycleRequestOptions options)
        {
            WSResponseTask = new TaskCompletionSource<string>();

            if (options.Timeout.HasValue)
            {
                var cancelSource = new CancellationTokenSource(options.Timeout.Value);
                cancelSource.Token.Register(() => WSResponseTask.TrySetException(new TimeoutException($"No response after {options.Timeout.Value.TotalSeconds} seconds.")));
            }

            CycleRequest request = new CycleRequest
            {
                RequestId = $"{DateTime.Now}:{options.Url}",
                Options = options
            };

            try
            {
                var testV = JsonConvert.SerializeObject(request);
                CycleWS.Send(JsonConvert.SerializeObject(request));
                var response = await WSResponseTask.Task;
                var result = JsonConvert.DeserializeObject<CycleResponse>(response);
                return result;
            }
            catch (Exception)
            {
                return new CycleResponse()
                {
                    Status = System.Net.HttpStatusCode.RequestTimeout
                };
            }
        }

        public void Dispose()
        {
            if (CycleWS != null)
            {
                CycleWS.Close();
                CycleWS.Dispose();
                CycleWS = null;
            }
        }
    }
}