using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using DemoCreationApplication.Interfaces;
using Microsoft.Web.Administration;
using Newtonsoft.Json;

namespace DemoCreationApplication.Service
{
    public class CloudFareIntegrationService: ICloudFlareIntegrationService
    {
        public async Task<bool> CreateCloudflareSubdomain(string subdomain, string zoneId, string apiToken, string ipAddress)
        {
            try
            {
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", apiToken);

                var requestBody = new
                {
                    type = "A",
                    name = $"{subdomain}", // final DNS record
                    content = ipAddress,                  // your server IP
                    ttl = 1,
                    proxied = false
                };

                var json = JsonConvert.SerializeObject(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(
                    $"https://api.cloudflare.com/client/v4/zones/{zoneId}/dns_records",
                    content);

                var result = await response.Content.ReadAsStringAsync();
                Console.WriteLine("Cloudflare Response: " + result);

                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
                return false;
            }
        }

        public async Task<bool> CreateIISWebsite(string subdomain)
        {
            try
            {
                string siteName = subdomain;
                string domain = $"{subdomain}.pepsi.com";
                string sitePath = $@"C:\inetpub\wwwroot\{siteName}";

                // Create physical folder
                if (!Directory.Exists(sitePath))
                    Directory.CreateDirectory(sitePath);

                using var manager = new ServerManager();

                // Find an available port (avoid conflicts)
                int port = GetAvailablePort();

                // Bind only to *:port (no host header) so localhost and the server IP work.
                // Host-specific routing can be added later if needed.
                var bindingInfo = $"*:{port}:";

                // Create new site without a host header restriction
                Site site = manager.Sites.Add(siteName, "http", bindingInfo, sitePath);
                site.ServerAutoStart = true;

                manager.CommitChanges();

                Console.WriteLine($"IIS Site created: {siteName}");
                Console.WriteLine($"Binding: http://localhost:{port} (no host header, also works via server IP)");

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error while creating IIS website for subdomain '{subdomain}': {ex.Message}");
                return false;
            }
            
        }
        /*
        public async Task<bool> CreateIISWebsite(string subdomain)
        {
            try
            {
                string siteName = subdomain;
                string domain = $"{subdomain}.creatTower.com";
                string sitePath = $@"C:\inetpub\wwwroot\{siteName}";

                // Ensure folder exists
                if (!Directory.Exists(sitePath))
                    Directory.CreateDirectory(sitePath);

                using var manager = new ServerManager();

                // If a site with the same name already exists, remove it to avoid
                // configuration corruption that can cause 'Value does not fall within the expected range'.
                var existingSite = manager.Sites.FirstOrDefault(s => s.Name == siteName);
                if (existingSite != null)
                {
                    Console.WriteLine($"Existing IIS site '{siteName}' found. Removing it before recreation.");
                    manager.Sites.Remove(existingSite);
                }

                // Create / find App Pool
                string appPoolName = siteName + "_AppPool";
                var appPool = manager.ApplicationPools.FirstOrDefault(p => p.Name == appPoolName);
                if (appPool == null)
                {
                    appPool = manager.ApplicationPools.Add(appPoolName);
                    appPool.ManagedPipelineMode = ManagedPipelineMode.Integrated;
                    appPool.ManagedRuntimeVersion = ""; // No Managed Code for .NET Core
                    appPool.Enable32BitAppOnWin64 = false;
                }

                // Get available port
                int port = GetAvailablePort();

                // Ensure binding string is in the exact format '*:port:hostHeader' with no extra spaces.
                var bindingInfo = $"*:{port}:{domain}";

                // Add site with a clean binding
                Site site = manager.Sites.Add(siteName, "http", bindingInfo, sitePath);

                // Assign App Pool
                site.ApplicationDefaults.ApplicationPoolName = appPoolName;

                site.ServerAutoStart = true;
                manager.CommitChanges();

                Console.WriteLine($"IIS Site created: {siteName}");
                Console.WriteLine($"Binding: http://{domain}:{port}");

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error while creating IIS website for subdomain '{subdomain}': {ex}");
                return false;
            }
            
        }
        */
        public async Task<string> AddRootDomainToCloudflare(string domainName, string apiToken, string accountId)
        {
            try
            {
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", apiToken);

                var requestBody = new
                {
                    name = domainName,  // Example: "pepsi.com"
                    account = new
                    {
                        id = accountId   // Example: "e31f9c1d8b564d84a6abb044b4f8ba9d"
                    },
                    jump_start = true
                };

                var json = JsonConvert.SerializeObject(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync("https://api.cloudflare.com/client/v4/zones", content);
                var resultJson = await response.Content.ReadAsStringAsync();

                Console.WriteLine("Cloudflare Add Domain Response:");
                Console.WriteLine(resultJson);

                return resultJson;
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERROR: " + ex.Message);
                return null;
            }
        }


        public int GetAvailablePort()
        {
            var usedPorts = new HashSet<int>(
                IPGlobalProperties.GetIPGlobalProperties()
                .GetActiveTcpListeners()
                .Select(p => p.Port));

            for (int port = 8000; port < 9000; port++)
            {
                if (!usedPorts.Contains(port))
                    return port;
            }

            throw new Exception("No available port found.");
        }


    }
}
