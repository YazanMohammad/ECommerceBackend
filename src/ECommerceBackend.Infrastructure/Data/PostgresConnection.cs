using Npgsql;
using System.Text.RegularExpressions;

namespace ECommerceBackend.Infrastructure.Data;

public static class PostgresConnection
{
    public static string FromUri(string? value, string variableName = "DATABASE_URL")
    {
        InvalidOperationException Invalid() => new($"{variableName} must be a PostgreSQL URI with a host, username, password and database.");
        if (string.IsNullOrWhiteSpace(value) || Regex.IsMatch(value, @"%(?![0-9a-fA-F]{2})")
            || !Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || (uri.Scheme != "postgresql" && uri.Scheme != "postgres")
            || Uri.CheckHostName(uri.Host) == UriHostNameType.Unknown
            || string.IsNullOrWhiteSpace(uri.Host) || uri.Fragment.Length > 0 || uri.Port == 0)
            throw Invalid();
        var credentials = uri.UserInfo.Split(':', 2);
        if (credentials.Length != 2) throw Invalid();
        var username = Uri.UnescapeDataString(credentials[0]);
        var password = Uri.UnescapeDataString(credentials[1]);
        var database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password)
            || string.IsNullOrWhiteSpace(database) || database.Contains('/')
            || username.Any(char.IsControl) || password.Any(char.IsControl) || database.Any(char.IsControl)) throw Invalid();
        return new NpgsqlConnectionStringBuilder
        {
            Host = uri.DnsSafeHost, Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Username = username, Password = password, Database = database,
            SslMode = SslMode.VerifyFull, Pooling = true, MinPoolSize = 0, MaxPoolSize = 10,
            Timeout = 15, CommandTimeout = 30, IncludeErrorDetail = false, LogParameters = false,
        }.ConnectionString;
    }
}
