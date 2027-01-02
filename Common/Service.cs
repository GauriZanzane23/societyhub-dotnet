using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MySqlConnector;

namespace SocietyHub;

public static class Service
{
    static string connection;
    public static MySqlConnection Db() => new(connection);
    static IResult Error(string message, int status) => Results.Json(new { error = message }, statusCode: status);

    public static WebApplication Create(string name)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddIniFile(Path.Combine(home, "societyhub.properties"));
        connection = new MySqlConnectionStringBuilder
        {
            Server = "localhost", UserID = "root", Database = "societyhub_" + name,
            Password = builder.Configuration["db.password"]
        }.ConnectionString;

        // All services share these keys, so each one can read the login cookie.
        builder.Services.AddDataProtection().SetApplicationName("societyhub")
            .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(home, ".societyhub-keys")));
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
        {
            o.Cookie.Name = "societyhub";
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.Events.OnRedirectToLogin = c =>
            {
                c.Response.StatusCode = 401;
                return c.Response.WriteAsJsonAsync(new { error = "Log in to continue" });
            };
        });
        builder.Services.AddAuthorization();

        builder.Services.AddSingleton<INotificationPublisher, RabbitMqPublisher>();
        var app = builder.Build();
        app.Use(async (ctx, next) =>
        {
            try { await next(); }
            catch (MySqlException e)
            {
                app.Logger.LogError(e, "Database error");
                await Error("Database error: check the values and the service window", 400).ExecuteAsync(ctx);
            }
        });
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    // Table and column names come only from the code; user values are always parameters.
    public static void Crud(this WebApplication app, string name, string table, string columns,
        bool owned = false, bool residentCreates = false)
    {
        var cols = columns.Split(',');
        var publisher = app.Services.GetRequiredService<INotificationPublisher>();
        var filter = table == "users" ? " AND role='RESIDENT'" : "";

        app.MapGet($"/api/{name}", async (ClaimsPrincipal user) =>
        {
            var admin = user.IsInRole("ADMIN");
            if (table == "users" && !admin) return Error("Admins only", 403);
            var select = string.Join(",", cols.Prepend("id").Select(c => $"CAST({c} AS CHAR) AS {c}"));
            var where = " WHERE 1=1" + filter + (owned && !admin ? " AND resident_id=@uid" : "");
            using var db = Db();
            return Results.Ok(await db.QueryAsync($"SELECT {select} FROM {table}{where} ORDER BY {table}.id DESC",
                new { uid = user.FindFirstValue(ClaimTypes.NameIdentifier) }));
        }).RequireAuthorization();

        async Task<IResult> Save(JsonElement body, ClaimsPrincipal user, int? id)
        {
            var admin = user.IsInRole("ADMIN");
            if (!admin && !(residentCreates && id == null)) return Error("Admins only", 403);
            var values = new Dictionary<string, object>();
            foreach (var c in cols)
            {
                if (!admin && c is "status" or "resident_id" or "amount" or "pay_mode") continue;
                if (!body.TryGetProperty(c, out var v)) continue;
                var text = v.ToString().Trim();
                values[c] = text == "" ? null : text;
            }
            if (!admin) values["resident_id"] = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (table == "users" && id == null)
            {
                var password = body.TryGetProperty("password", out var p) ? p.ToString() : "";
                if (password.Length < 8) return Error("Password needs at least 8 characters", 400);
                values["password_hash"] = Passwords.Hash(password);
            }
            if (values.Count == 0) return Error("Nothing to save", 400);
            var keys = values.Keys.ToList();
            var sql = id == null
                ? $"INSERT INTO {table}({string.Join(",", keys)}) VALUES({string.Join(",", keys.Select(k => "@" + k))})"
                : $"UPDATE {table} SET {string.Join(",", keys.Select(k => k + "=@" + k))} WHERE id=@id{filter}";
            var args = new DynamicParameters(values);
            args.Add("id", id);
            using var db = Db();
            await db.ExecuteAsync(sql, args);
            if (id == null)
            {
                try
                {
                    if (table == "notices")
                        await publisher.Publish("New notice: " + values.GetValueOrDefault("title"), values.GetValueOrDefault("body")?.ToString());
                    if (table == "dues")
                        await publisher.Publish("New bill", $"A bill of Rs. {values.GetValueOrDefault("amount")} is due on {values.GetValueOrDefault("due_date")}.", values.GetValueOrDefault("resident_id"));
                }
                catch (Exception e) { app.Logger.LogWarning(e, "Notification not queued"); }
            }
            return Results.Ok(new { });
        }

        app.MapPost($"/api/{name}", (JsonElement body, ClaimsPrincipal user) => Save(body, user, null)).RequireAuthorization();
        app.MapPut($"/api/{name}/{{id:int}}", (int id, JsonElement body, ClaimsPrincipal user) => Save(body, user, id)).RequireAuthorization();
        app.MapDelete($"/api/{name}/{{id:int}}", async (int id, ClaimsPrincipal user) =>
        {
            if (!user.IsInRole("ADMIN")) return Error("Admins only", 403);
            using var db = Db();
            await db.ExecuteAsync($"DELETE FROM {table} WHERE id=@id{filter}", new { id });
            return Results.Ok(new { });
        }).RequireAuthorization();
    }
}
