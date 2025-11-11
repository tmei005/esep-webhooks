using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Newtonsoft.Json.Linq;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

public class Function
{
    private static readonly HttpClient http = new HttpClient();
    private static readonly string slackUrl = Environment.GetEnvironmentVariable("SLACK_URL");

    public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
    {
        // 1) Get the raw JSON body from API Gateway
        var raw = request?.Body ?? "{}";
        if (request?.IsBase64Encoded == true)
            raw = Encoding.UTF8.GetString(Convert.FromBase64String(raw));
        context.Logger.LogLine($"Body: {raw}");

        // 2) Try to read issue.html_url (handle both shapes)
        string issueUrl = null;
        try
        {
            var obj = JObject.Parse(raw);
            issueUrl = (string)obj.SelectToken("issue.html_url");

            // Fallback if you accidentally deserialized the entire APIGW event earlier and the real payload is nested as a string
            if (issueUrl == null && obj["body"]?.Type == JTokenType.String)
            {
                var inner = JObject.Parse((string)obj["body"]);
                issueUrl = (string)inner.SelectToken("issue.html_url");
            }
        }
        catch (Exception ex)
        {
            context.Logger.LogLine("Parse error: " + ex);
        }

        if (string.IsNullOrWhiteSpace(slackUrl))
            return new APIGatewayProxyResponse { StatusCode = 500, Body = "{\"error\":\"missing SLACK_URL\"}" };

        var text = $"Issue Created: {(issueUrl ?? "(no issue url)")}";

        var payload = $"{{\"text\":\"{text}\"}}";
        var resp = await http.PostAsync(slackUrl, new StringContent(payload, Encoding.UTF8, "application/json"));
        var respText = await resp.Content.ReadAsStringAsync();

        return new APIGatewayProxyResponse { StatusCode = (int)resp.StatusCode, Body = respText };
    }
}