using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Newtonsoft.Json.Linq;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]
namespace EsepWebhook
{
    public class Function
    {
        private static readonly HttpClient http = new HttpClient();
        private static readonly string slackUrl = Environment.GetEnvironmentVariable("SLACK_URL");

        public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
        {
            try
            {
                var body = request?.Body ?? "{}";
                context.Logger.LogLine($"Body: {body}");

                var json = JObject.Parse(body);
                var issueUrl = (string)json.SelectToken("issue.html_url") ?? "(no issue url)";

                if (string.IsNullOrWhiteSpace(slackUrl))
                {
                    context.Logger.LogLine("SLACK_URL environment variable is not set.");
                    return new APIGatewayProxyResponse { StatusCode = 500, Body = "{\"error\":\"missing SLACK_URL\"}" };
                }

                var payload = new JObject { ["text"] = $"Issue Created: {issueUrl}" }.ToString();

                var resp = await http.PostAsync(slackUrl, new StringContent(payload, Encoding.UTF8, "application/json"));
                var respText = await resp.Content.ReadAsStringAsync();

                return new APIGatewayProxyResponse { StatusCode = (int)resp.StatusCode, Body = respText };
            }
            catch (Exception ex)
            {
                context.Logger.LogLine(ex.ToString());
                return new APIGatewayProxyResponse { StatusCode = 500, Body = "{\"ok\":false}" };
            }
        }
    }
}