namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.ValueObjects;

public sealed record EndpointUrl
{
    public string Value { get; }

    public EndpointUrl(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Endpoint URL cannot be empty.", nameof(value));

        value = value.Trim();

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
            throw new ArgumentException("Endpoint URL must be an absolute URL.", nameof(value));

        if (uri.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("Only HTTPS URLs are allowed.", nameof(value));

        if (!string.IsNullOrEmpty(uri.UserInfo))
            throw new ArgumentException("Endpoint URL cannot contain credentials.", nameof(value));

        if (!string.IsNullOrEmpty(uri.Fragment))
            throw new ArgumentException("Endpoint URL cannot contain fragments.", nameof(value));

        Value = uri.AbsoluteUri;
    }

    public override string ToString() => Value;
}
