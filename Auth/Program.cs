using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using SocietyHub;

var app = Service.Create("auth");

using (var db = Service.Db())
    db.Execute(@"INSERT INTO users(name,email,password_hash,role) VALUES('Admin','admin@example.com',@hash,'ADMIN')
        ON DUPLICATE KEY UPDATE password_hash=@hash", new { hash = Passwords.Hash(app.Configuration["admin.password"]) });

app.MapPost("/api/login", async (Login login, HttpContext ctx) =>
{
    using var db = Service.Db();
    var user = await db.QuerySingleOrDefaultAsync<User>(
        "SELECT id AS Id, name AS Name, role AS Role, password_hash AS Hash FROM users WHERE email=@Email", login);
    if (user == null || !Passwords.Matches(login.Password, user.Hash))
        return Results.Json(new { error = "Wrong email or password" }, statusCode: 401);
    var identity = new ClaimsIdentity(new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Role, user.Role)
    }, CookieAuthenticationDefaults.AuthenticationScheme);
    await ctx.SignInAsync(new ClaimsPrincipal(identity));
    return Results.Ok(new { name = user.Name, role = user.Role });
});

app.MapPost("/api/logout", async (HttpContext ctx) => { await ctx.SignOutAsync(); return Results.Ok(new { }); });

app.MapPost("/api/password", async (Change change, ClaimsPrincipal me) =>
{
    var id = me.FindFirstValue(ClaimTypes.NameIdentifier);
    using var db = Service.Db();
    var hash = await db.QuerySingleAsync<string>("SELECT password_hash FROM users WHERE id=@id", new { id });
    if (!Passwords.Matches(change.Current, hash)) return Results.BadRequest(new { error = "Current password is wrong" });
    if (change.Next.Length < 8) return Results.BadRequest(new { error = "Use at least 8 characters" });
    await db.ExecuteAsync("UPDATE users SET password_hash=@h WHERE id=@id", new { h = Passwords.Hash(change.Next), id });
    return Results.Ok(new { });
}).RequireAuthorization();

app.MapGet("/internal/emails", async (HttpContext ctx, string id) =>
{
    var key = app.Configuration["notify.key"];
    if (string.IsNullOrEmpty(key) || ctx.Request.Headers["X-Key"] != key) return Results.Unauthorized();
    using var db = Service.Db();
    return Results.Ok(await db.QueryAsync<string>(
        "SELECT email FROM users WHERE role='RESIDENT' AND (@id IS NULL OR @id='' OR id=@id)", new { id }));
});
app.Crud("residents", "users", "name,email,flat_no,phone");
app.Run("http://localhost:5001");

record Login(string Email, string Password);
record Change(string Current, string Next);
class User
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Role { get; set; }
    public string Hash { get; set; }
}
