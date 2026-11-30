namespace Aggregatarr.Connectors;

public static class SecretSanitizer
{
    public static string Clean(string? message, string? apiKey, string? password)
    {
        if (string.IsNullOrEmpty(message))
            return "";

        var cleaned = message;
        cleaned = Redact(cleaned, apiKey);
        cleaned = Redact(cleaned, password);
        return cleaned;
    }

    private static string Redact(string text, string? secret)
    {
        if (string.IsNullOrEmpty(secret))
            return text;
        var escaped = Uri.EscapeDataString(secret);
        if (!string.Equals(escaped, secret, StringComparison.Ordinal))
            text = text.Replace(escaped, "***", StringComparison.Ordinal);
        return text.Replace(secret, "***", StringComparison.Ordinal);
    }

    public static string Clean(string? message, ConnectorContext context) =>
        Clean(message, context.ApiKey, context.Password);
}
