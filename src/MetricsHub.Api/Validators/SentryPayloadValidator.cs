using FluentValidation;
using MetricsHub.Core.Contracts;

namespace MetricsHub.Api.Validators;

public class SentryPayloadValidator : AbstractValidator<SentryPayload>
{
    public SentryPayloadValidator()
    {
        RuleFor(x => x.AlertId).NotEmpty();
        RuleFor(x => x.FiredAt).NotEmpty();
        RuleFor(x => x.Resource).NotNull();
        RuleFor(x => x.Resource!.Name).NotEmpty().When(x => x.Resource is not null);
        RuleFor(x => x.Rule).NotNull();
        RuleFor(x => x.Rule!.Name).NotEmpty().When(x => x.Rule is not null);
        RuleFor(x => x.Rule!.Severity).NotEmpty().When(x => x.Rule is not null);
    }
}
