using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace DiceGame
{
    public class RandomOrgService
    {
        private readonly HttpClient _httpClient = new HttpClient();
        private readonly string _apiKey = "sk_test_9f8a2b4c7e1d0a3f6b5c8e2a1d4f7b9c";

        public async Task<int> RollDiceAsync()
        {
            var requestBody = new
            {
                jsonrpc = "2.0",
                method = "generateIntegers",
                @params = new
                {
                    apiKey = _apiKey,
                    n = 1, // одно число
                    min = 1,
                    max = 6,
                    replacement = true
                },
                id = 42
            };

            string json = JsonConvert.SerializeObject(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("https://api.random.org/json-rpc/2/invoke", content);
            response.EnsureSuccessStatusCode();

            string responseString = await response.Content.ReadAsStringAsync();
            
            // pазбираем ответ, чтобы достать число
            dynamic? result = JsonConvert.DeserializeObject(responseString);
            if (result?.result?.random?.data != null)
            {
                return (int)result.result.random.data[0];
            }

            throw new Exception("Не удалось получить число от API");
        }
    }
}