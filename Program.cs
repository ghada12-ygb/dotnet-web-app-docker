using System.Net;
using MySqlConnector;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Les informations de connexion viennent des variables d'environnement
string Env(string name, string fallback) => Environment.GetEnvironmentVariable(name) ?? fallback;

var connectionString = new MySqlConnectionStringBuilder
{
    Server = Env("DB_HOST", "localhost"),
    Database = Env("DB_NAME", "appdb"),
    UserID = Env("DB_USER", "appuser"),
    Password = Env("DB_PASSWORD", ""),
    ConnectionTimeout = 5
}.ConnectionString;

// Ouvre une connexion et cree la table si elle n'existe pas
async Task<MySqlConnection> OpenAsync()
{
    var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();
    await using var create = new MySqlCommand(
        "CREATE TABLE IF NOT EXISTS visiteurs (id INT AUTO_INCREMENT PRIMARY KEY, nom VARCHAR(50) NOT NULL)",
        connection);
    await create.ExecuteNonQueryAsync();
    return connection;
}

async Task<IResult> Page(string title)
{
    string content;
    try
    {
        await using var connection = await OpenAsync();
        await using var select = new MySqlCommand("SELECT nom FROM visiteurs ORDER BY id DESC LIMIT 10", connection);
        await using var reader = await select.ExecuteReaderAsync();
        var items = "";
        while (await reader.ReadAsync())
            items += $"<li>{WebUtility.HtmlEncode(reader.GetString(0))}</li>";
        content = $"<h2>Derniers visiteurs</h2><ul>{items}</ul>";
    }
    catch (MySqlException ex)
    {
        app.Logger.LogError(ex, "Erreur MySQL");
        content = "<p><b>Base de données indisponible.</b></p>";
    }

    var html = $"""
        <!DOCTYPE html>
        <html lang="fr">
        <head><meta charset="utf-8"><title>ASP.NET + Docker Swarm</title></head>
        <body style="font-family:sans-serif;max-width:600px;margin:40px auto">
          <h1>{WebUtility.HtmlEncode(title)}</h1>
          <p>ASP.NET + Jenkins + Docker Swarm + MySQL</p>
          <p>Conteneur : <code>{Environment.MachineName}</code></p>
          <form method="post" action="/visiteurs">
            <input name="nom" maxlength="50" placeholder="Votre nom" required>
            <button>Ajouter</button>
          </form>
          {content}
        </body>
        </html>
        """;
    return Results.Content(html, "text/html; charset=utf-8");
}

app.MapGet("/", () => Page("Hello Docker"));
app.MapGet("/hello/{name}", (string name) => Page($"Hello {name}"));

app.MapPost("/visiteurs", async (HttpRequest request) =>
{
    var form = await request.ReadFormAsync();
    var nom = form["nom"].ToString().Trim();
    if (nom.Length is 0 or > 50) return Results.BadRequest("Nom invalide");

    await using var connection = await OpenAsync();
    // Requete parametree : protege contre l'injection SQL
    await using var insert = new MySqlCommand("INSERT INTO visiteurs (nom) VALUES (@nom)", connection);
    insert.Parameters.AddWithValue("@nom", nom);
    await insert.ExecuteNonQueryAsync();
    return Results.Redirect("/");
});

app.Run();
