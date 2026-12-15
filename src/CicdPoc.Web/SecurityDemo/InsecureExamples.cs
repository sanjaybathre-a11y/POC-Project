// =====================================================================================================
// SECURITY DEMO ONLY. THIS FILE IS DELIBERATELY INSECURE AND MUST NEVER BE MERGED OR DEPLOYED.
//
// It exists on a demo branch so that GitHub code scanning (CodeQL) has real findings to show.
// Nothing here is called by the application: the methods are never registered as routes.
// Every credential below is a made-up placeholder, not a real secret.
// See docs/SECURITY-DEMO.md for the walkthrough.
// =====================================================================================================
using System.Data;
using System.Net;
using System.Security.Cryptography;
using System.Xml;
using Newtonsoft.Json;

namespace CicdPoc.Web.SecurityDemo;

public static class InsecureExamples
{
    // 1. SQL injection: user input is concatenated into a query.
    public static async Task FindUser(HttpContext context, IDbConnection connection)
    {
        string id = context.Request.Query["id"]!;
        using IDbCommand command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Users WHERE Id = '" + id + "'";
        using IDataReader reader = command.ExecuteReader();
        await context.Response.WriteAsync(reader.Read() ? "found" : "not found");
    }

    // 2. Cross-site scripting: user input is written into an HTML page unescaped.
    public static async Task Greet(HttpContext context)
    {
        string name = context.Request.Query["name"]!;
        context.Response.ContentType = "text/html";
        await context.Response.WriteAsync("<h1>Hello " + name + "</h1>");
    }

    // 3. Path traversal: a user-supplied file name can climb out of the docs folder (..\..\secrets).
    public static string ReadDocument(HttpContext context)
    {
        string file = context.Request.Query["file"]!;
        return File.ReadAllText(Path.Combine("docs", file));
    }

    // 4. Open redirect: the user chooses where the browser is sent next.
    public static void GoNext(HttpContext context)
    {
        context.Response.Redirect(context.Request.Query["next"]!);
    }

    // 5. Log forging: unsanitised input written to the log can fake log lines.
    public static void LogLogin(HttpContext context, ILogger logger)
    {
        string user = context.Request.Query["user"]!;
        logger.LogInformation("Login attempt for " + user);
    }

    // 6. Hard-coded credentials (a made-up password, for the demo).
    public static NetworkCredential ServiceAccount()
    {
        return new NetworkCredential("svc-demo-admin", "Demo-NotReal-Passw0rd!");
    }

    // 7. Weak encryption: DES is broken, and the key and IV are fixed in code.
    public static byte[] Protect(byte[] data)
    {
        using var des = DES.Create();
        des.Key = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };
        des.IV = new byte[] { 8, 7, 6, 5, 4, 3, 2, 1 };
        using var encryptor = des.CreateEncryptor();
        return encryptor.TransformFinalBlock(data, 0, data.Length);
    }

    // 8. Insecure randomness: Random is predictable and must not generate tokens.
    public static string NewSessionToken()
    {
        var random = new Random();
        return random.Next().ToString("x8");
    }

    // 9. Unsafe deserialization: the type to create comes from the incoming data.
    public static object? Load(string json)
    {
        return JsonConvert.DeserializeObject(json, new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.All });
    }

    // 10. XML external entity (XXE): external entities are resolved.
    public static XmlDocument ParseXml(string xml)
    {
        var document = new XmlDocument { XmlResolver = new XmlUrlResolver() };
        document.LoadXml(xml);
        return document;
    }

    // 11. TLS certificate validation switched off.
    public static HttpClient TrustEveryone()
    {
        var handler = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, _, _, _) => true };
        return new HttpClient(handler);
    }

    // 12. Code-quality findings: an empty catch block hides errors, and the variable is never used.
    public static int ParseOrZero(string text)
    {
        int unused = 42;
        try
        {
            return int.Parse(text);
        }
        catch (Exception)
        {
        }
        return 0;
    }
}
