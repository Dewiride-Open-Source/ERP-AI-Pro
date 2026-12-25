using Dewiride.Erp.BuildingBlocks.Attachments;
using Dewiride.Erp.BuildingBlocks.Authentication.DataProtection;
using Dewiride.Erp.BuildingBlocks.Authentication.Options;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Endpoints.RateLimiting;
using Dewiride.Erp.BuildingBlocks.Persistence.Options;
using Microsoft.Extensions.Hosting;

namespace Dewiride.Erp.Testing;

public sealed class ErpApiFactory : ApiFactory<Program, ErpApiFactory>
{
    public const string ThrowingPath = "/__test/throw";

    public const string ConfigurationSourceSetting = "ERP_CONFIGURATION_SOURCE";

    public const string InMemorySource = "InMemory";

    public const string DatabaseConnectionKey = $"{DatabaseOptions.SectionName}:ConnectionString";

    public const string AttachmentsBlobServiceUriKey = $"{AttachmentsOptions.SectionName}:BlobServiceUri";

    public const string AttachmentsEmulatorHostKey = $"{AttachmentsOptions.SectionName}:EmulatorHost";

    public const string AttachmentsContainerNameKey = $"{AttachmentsOptions.SectionName}:ContainerName";

    public const string AttachmentsEncryptionKeyKey = $"{AttachmentsOptions.SectionName}:EncryptionKey";

    public const string IdentityTenantIdKey = $"{EntraSignInOptions.SectionName}:TenantId";

    public const string IdentityClientIdKey = $"{EntraSignInOptions.SectionName}:ClientId";

    public const string IdentityWebOriginKey = $"{EntraSignInOptions.SectionName}:WebOrigin";

    public const string IdentityClientCertificateKey = $"{EntraSignInOptions.SectionName}:ClientCertificate";

    public const string IdentitySessionIdleTimeoutKey = $"{EntraSignInOptions.SectionName}:SessionIdleTimeout";

    public const string IdentitySessionLifetimeKey = $"{EntraSignInOptions.SectionName}:SessionLifetime";

    public const string DataProtectionKeyIdentifierKey = KeyRingOptions.KeyIdentifierKey;

    public const string EmailDeliveryKey = $"{EmailOptions.SectionName}:{nameof(EmailOptions.Delivery)}";

    public const string EmailSenderAddressKey = $"{EmailOptions.SectionName}:{nameof(EmailOptions.SenderAddress)}";

    public const string EmailSenderNameKey = $"{EmailOptions.SectionName}:{nameof(EmailOptions.SenderName)}";

    public const string SignInPermitLimitKey = $"{RateLimitingOptions.SectionName}:{nameof(RateLimitingOptions.SignInPermitLimit)}";

    public const string TestSignInPermitLimit = "600";

    public ErpApiFactory()
        : this(Environments.Development)
    {
    }

    private ErpApiFactory(string environment)
        : base(environment)
    {
    }

    public static ErpApiFactory ForEnvironment(string environment) => new(environment);
}
