// =====================================================================================================
// SECURITY DEMO ONLY. THIS FILE IS DELIBERATELY INSECURE AND MUST NEVER BE MERGED OR DEPLOYED.
//
// It exists on a demo branch so that GitHub code scanning (CodeQL) has real findings to show.
// Nothing here is called by the application: the methods are never registered as routes.
// Every credential below is a made-up placeholder, not a real secret.
// See docs/SECURITY-DEMO.md for the walkthrough.
// =====================================================================================================
using System.Data;
using Microsoft.AspNetCore.Mvc;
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

    // 6. Unsafe deserialization: the type to create comes from the incoming data.
    public static object? Load(HttpContext context)
    {
        string json = context.Request.Query["data"]!;
        return JsonConvert.DeserializeObject(json, new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.All });
    }

    // 7. XML external entity (XXE): external entities in user-supplied XML are resolved.
    public static XmlDocument ParseXml(HttpContext context)
    {
        string xml = context.Request.Query["xml"]!;
        var document = new XmlDocument { XmlResolver = new XmlUrlResolver() };
        document.LoadXml(xml);
        return document;
    }

    // 8. Code-quality findings: an empty catch block hides errors, and the variable is never used.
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

// 9. Cross-site scripting: a controller returns user input as HTML without encoding it.
public class DemoPageController : ControllerBase
{
    [HttpGet("/demo/hello")]
    public IActionResult Hello(string name)
    {
        return Content("<h1>Hello " + name + "</h1>", "text/html");
    }
}
