using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.Email.Options;

internal sealed class EmailOptionsValidator(IHostEnvironment environment, IOptions<WebOriginOptions> web) : IValidateOptions<EmailOptions>
{
    private const string Section = EmailOptions.SectionName;

    public ValidateOptionsResult Validate(string? name, EmailOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!Enum.IsDefined(options.Delivery))
        {
            return ValidateOptionsResult.Fail($"{Section}:Delivery must be none, folder or microsoft365.");
        }

        if (options.Delivery == EmailDelivery.None)
        {
            return ValidateOptionsResult.Success;
        }

        var failures = new List<string>();
        if (options.Delivery == EmailDelivery.Folder && environment.IsProduction())
        {
            failures.Add($"{Section}:Delivery must not be folder in Production, where nobody would open the files.");
        }

        if (!EmailAddresses.IsWellFormed(options.SenderAddress))
        {
            failures.Add($"{Section}:SenderAddress must be the address of the mailbox the ERP sends from, such as erp@example.com.");
        }

        if (string.IsNullOrWhiteSpace(options.SenderName) || options.SenderName.Length > EmailOptions.SenderNameMaxLength || options.SenderName.Any(char.IsControl))
        {
            failures.Add($"{Section}:SenderName must be the name people see as the sender, 1 to {EmailOptions.SenderNameMaxLength} characters.");
        }

        if (string.IsNullOrWhiteSpace(web.Value.WebOrigin))
        {
            failures.Add($"{WebOriginOptions.SectionName}:{nameof(WebOriginOptions.WebOrigin)} is required once {Section}:Delivery is set, because the links of an email lead there.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
