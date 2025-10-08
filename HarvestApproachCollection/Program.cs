using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CycleTLS;
using CycleTLS.Interfaces;
using CycleTLS.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

class Program
{
    static async Task Main(string[] args)
    {
        //string Url = "https://forums.thestreamable.com/forums/amazon-prime-video.7/"; // Add your URL here
        string Url = "https://stackoverflow.com/questions/tagged/.net"; // Add your URL here

        await TryHttpClientAsync(Url);
        await TryChromiumWebDriverAsync(Url);
        await TryProxyApproachAsync(Url);
        await TryCycleTLSApproachAsync(Url);
        await TryProxyWithCycleTLSApproachAsync(Url);
    }

    /// <summary>
    /// Try Http Client Approach
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    private static async Task TryHttpClientAsync(string url)
    {
        HttpClient client = new HttpClient();
        string result = null;

        try
        {
            HttpResponseMessage response = null;
            try
            {
                response = await client.GetAsync(url).ConfigureAwait(false);
                Console.WriteLine($"[HttpClient] StatusCode: {response.StatusCode}");
                Console.WriteLine($"[HttpClient] IsSuccessStatusCode: {response.IsSuccessStatusCode}");
                Console.WriteLine($"[HttpClient] ReasonPhrase: {response.ReasonPhrase}");

                if (response.Content != null)
                {
                    result = await response.Content.ReadAsStringAsync();
                    Console.WriteLine("[HttpClient] Response Content:");
                    Console.WriteLine(result);
                }

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[HttpClient] Non-success status code: {(int)response.StatusCode} {response.ReasonPhrase}");
                }
            }
            catch (HttpRequestException hre)
            {
                Console.WriteLine($"[HttpClient] HttpRequestException: {hre.Message}");
            }
            catch (TaskCanceledException tce)
            {
                Console.WriteLine($"[HttpClient] TaskCanceledException (timeout?): {tce.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[HttpClient] General Exception: {ex.Message}");
            }

            if (!string.IsNullOrWhiteSpace(result))
            {
                try
                {
                    JObject latestBlogData = JsonConvert.DeserializeObject<JObject>(result);
                    Console.WriteLine("[HttpClient] Deserialized JSON:");
                    Console.WriteLine(latestBlogData?.ToString());
                }
                catch (JsonException jex)
                {
                    Console.WriteLine($"[HttpClient] JSON Deserialization Error: {jex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[HttpClient] Outer Exception: {ex.Message}");
        }
        finally
        {
            client.Dispose();
            Console.WriteLine("[HttpClient] Finished processing.");
        }
    }

    /// <summary>
    /// Try Chromium WebDriver Approach
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    private static async Task TryChromiumWebDriverAsync(string url)
    {
        ChromeOptions options = new ChromeOptions();
        options.AddArgument("--headless");
        options.AddArgument("--disable-gpu");
        options.AddArgument("--window-size=1920,1080");
        options.AddArgument("--log-level=3");
        IWebDriver driver = null;

        try
        {
            try
            {
                driver = new ChromeDriver(options);
                driver.Navigate().GoToUrl(url);

                string htmlContent = driver.PageSource;
                string filePath = Path.Combine(Directory.GetCurrentDirectory(), "ChromiumWebDriverResponse.html");
                try
                {
                    await File.WriteAllTextAsync(filePath, htmlContent);
                    Console.WriteLine($"Chromium WebDriver Response saved to {filePath}");
                }
                catch (IOException ioex)
                {
                    Console.WriteLine($"[ChromiumWebDriver] File IO Error: {ioex.Message}");
                }
            }
            catch (WebDriverException wdex)
            {
                Console.WriteLine($"[ChromiumWebDriver] WebDriver Error: {wdex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ChromiumWebDriver] General Exception: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ChromiumWebDriver] Outer Exception: {ex.Message}");
        }
        finally
        {
            try
            {
                driver?.Quit();
                driver?.Dispose();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ChromiumWebDriver] Error during driver cleanup: {ex.Message}");
            }
            Console.WriteLine("[ChromiumWebDriver] Finished processing.");
        }
    }

    /// <summary>
    /// Try Proxy Approach
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    private static async Task TryProxyApproachAsync(string url)
    {
        string proxyHost = "la.residential.rayobyte.com";
        int proxyPort = 8000;
        string proxyUsername = "david_carter_materialplus_io";
        string proxyPassword = "TestesTestesone23";

        var proxy = new WebProxy(proxyHost, proxyPort)
        {
            Credentials = new NetworkCredential(proxyUsername, proxyPassword)
        };

        var handler = new HttpClientHandler
        {
            Proxy = proxy,
            UseProxy = true
        };

        using (var client = new HttpClient(handler))
        {
            try
            {
                HttpResponseMessage response = null;
                try
                {
                    response = await client.GetAsync(url);
                    Console.WriteLine($"[Proxy] StatusCode: {response.StatusCode}");
                    Console.WriteLine($"[Proxy] IsSuccessStatusCode: {response.IsSuccessStatusCode}");
                    Console.WriteLine($"[Proxy] ReasonPhrase: {response.ReasonPhrase}");

                    if (response.RequestMessage != null)
                    {
                        Console.WriteLine("RequestMessage:");
                        Console.WriteLine($"  Method: {response.RequestMessage.Method}");
                        Console.WriteLine($"  RequestUri: {response.RequestMessage.RequestUri}");
                        Console.WriteLine($"  Version: {response.RequestMessage.Version}");
                        Console.WriteLine($"  Headers: {response.RequestMessage.Headers}");
                    }
                    else
                    {
                        Console.WriteLine("  (null)");
                    }

                    Console.WriteLine("Headers:");
                    foreach (var header in response.Headers)
                    {
                        Console.WriteLine($"  {header.Key}: {string.Join(", ", header.Value)}");
                    }

                    if (response.Content != null)
                    {
                        Console.WriteLine("Content Headers:");
                        foreach (var header in response.Content.Headers)
                        {
                            Console.WriteLine($"  {header.Key}: {string.Join(", ", header.Value)}");
                        }
                    }

                    string responseBody = response.Content != null
                        ? await response.Content.ReadAsStringAsync()
                        : "(no content)";
                    Console.WriteLine("Content:");
                    Console.WriteLine(responseBody);

                    if (!response.IsSuccessStatusCode)
                    {
                        Console.WriteLine($"[Proxy] Non-success status code: {(int)response.StatusCode} {response.ReasonPhrase}");
                    }
                }
                catch (HttpRequestException hre)
                {
                    Console.WriteLine($"[Proxy] HttpRequestException: {hre.Message}");
                }
                catch (TaskCanceledException tce)
                {
                    Console.WriteLine($"[Proxy] TaskCanceledException (timeout?): {tce.Message}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Proxy] General Exception: {ex.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Proxy] Outer Exception: {ex.Message}");
            }
            finally
            {
                Console.WriteLine("[Proxy] Finished processing.");
            }
        }
    }

    /// <summary>
    /// Try CycleTLS Approach
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    private static async Task TryCycleTLSApproachAsync(string url)
    {
        ICycleServer server = new CycleServer(new CycleServerOptions
        {
            Port = 9112,
            Path = "D:\\Users\\vishal.kanjariya\\source\\repos\\HarvestApproachCollection\\HarvestApproachCollection\\CycleTLS\\index.exe"
        });

        server.Start();
        Thread.Sleep(2000); // Wait 2 seconds for server to start
        ICycleClient cycleClient = new CycleClient(new Uri("ws://127.0.0.1:9112"));

        var headers = new Dictionary<string, string>
        {
            ["User-Agent"] = "Mozilla/5.0 (compatible; MSIE 10.0; Windows NT 6.1; WOW64; Trident/6.0) MQ;http://motivequest.com/",
            ["Accept"] = "text/html,application/xhtml+xml,application/xml;"
        };

        try
        {
            var requestOptions = new CycleRequestOptions
            {
                Url = url,
                Method = "GET",
                Headers = headers,
                Body = url
            };

            var resultCycleTLS = await cycleClient.SendAsync(requestOptions);

            Console.WriteLine("CycleTLS Response:");
            Console.WriteLine($"StatusCode: {resultCycleTLS.Status}");
            Console.WriteLine($"IsSuccessStatusCode: {(int)resultCycleTLS.Status >= 200 && (int)resultCycleTLS.Status <= 299}");
            Console.WriteLine($"ReasonPhrase: {resultCycleTLS.Status.ToString()}");
            Console.WriteLine("RequestMessage:");
            Console.WriteLine($"  Method: {requestOptions.Method}");
            Console.WriteLine($"  RequestUri: {requestOptions.Url}");
            Console.WriteLine("  Headers:");
            if (requestOptions.Headers != null)
            {
                foreach (var header in requestOptions.Headers)
                {
                    Console.WriteLine($"    {header.Key}: {header.Value}");
                }
            }
            else
            {
                Console.WriteLine("    (none)");
            }
            Console.WriteLine("Headers:");
            if (resultCycleTLS.Headers != null)
            {
                foreach (var header in resultCycleTLS.Headers)
                {
                    Console.WriteLine($"  {header.Key}: {header.Value}");
                }
            }
            else
            {
                Console.WriteLine("  (none)");
            }
            Console.WriteLine("Content:");
            Console.WriteLine(resultCycleTLS.Body ?? "(no content)");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Exception for URL: {0}, Error: {1}", url, ex.ToString());
        }
    }

    /// <summary>
    /// Try CycleTLS Approach
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    private static async Task TryProxyWithCycleTLSApproachAsync(string url)
    {
        string proxyHost = "la.residential.rayobyte.com";
        int proxyPort = 8000;
        string proxyUsername = "david_carter_materialplus_io";
        string proxyPassword = "TestesTestesone23";

        ICycleServer server = new CycleServer(new CycleServerOptions
        {
            Port = 9112,
            Path = "D:\\Users\\vishal.kanjariya\\source\\repos\\HarvestApproachCollection\\HarvestApproachCollection\\CycleTLS\\index.exe"
        });

        server.Start();
        Thread.Sleep(2000); // Wait 2 seconds for server to start
        ICycleClient cycleClient = new CycleClient(new Uri("ws://127.0.0.1:9112"));

        var proxyWeb = new WebProxy(proxyHost, proxyPort)
        {
            Credentials = new NetworkCredential(proxyUsername, proxyPassword)
        };

        try
        {
            var requestOptions = new CycleRequestOptions
            {
                Url = url,
                Method = "GET",
                Body = url,
                Proxy = ToStringWithCredentials(proxyWeb)
            };

            var resultCycleTLS = await cycleClient.SendAsync(requestOptions);

            Console.WriteLine("CycleTLS Response (with Proxy):");
            Console.WriteLine($"StatusCode: {resultCycleTLS.Status}");
            Console.WriteLine($"IsSuccessStatusCode: {(int)resultCycleTLS.Status >= 200 && (int)resultCycleTLS.Status <= 299}");
            Console.WriteLine($"ReasonPhrase: {resultCycleTLS.Status.ToString()}");
            Console.WriteLine("RequestMessage:");
            Console.WriteLine($"  Method: {requestOptions.Method}");
            Console.WriteLine($"  RequestUri: {requestOptions.Url}");
            Console.WriteLine($"  Proxy: {requestOptions.Proxy}");
            Console.WriteLine("  Headers:");
            if (requestOptions.Headers != null)
            {
                foreach (var header in requestOptions.Headers)
                {
                    Console.WriteLine($"    {header.Key}: {header.Value}");
                }
            }
            else
            {
                Console.WriteLine("    (none)");
            }
            Console.WriteLine("Headers:");
            if (resultCycleTLS.Headers != null)
            {
                foreach (var header in resultCycleTLS.Headers)
                {
                    Console.WriteLine($"  {header.Key}: {header.Value}");
                }
            }
            else
            {
                Console.WriteLine("  (none)");
            }
            Console.WriteLine("Content:");
            Console.WriteLine(resultCycleTLS.Body ?? "(no content)");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Exception for URL: {0}, Error: {1}", url, ex.ToString());
        }
    }

    /// <summary>
    /// To String With Credentials
    /// </summary>
    /// <param name="proxy"></param>
    /// <returns></returns>
    private static string ToStringWithCredentials(IWebProxy proxy)
    {
        var proxyURL = proxy.GetProxy(new Uri("http://example.com"));
        var creds = proxy.Credentials as NetworkCredential;

        return creds != null
            ? $"{proxyURL.Scheme}://{creds.UserName}:{creds.Password}@{proxyURL.Authority}"
            : $"{proxyURL.Scheme}://{proxyURL.Authority}";
    }
}