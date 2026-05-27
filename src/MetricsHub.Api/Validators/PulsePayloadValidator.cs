using FluentValidation;
using MetricsHub.Core.Contracts;

namespace MetricsHub.Api.Validators;

public class PulsePayloadValidator : AbstractValidator<PulsePayload>
{
    public PulsePayloadValidator()
    {
        RuleFor(x => x.PulseId).NotEmpty();
        RuleFor(x => x.Ts).NotEmpty();
        RuleFor(x => x.Node).NotEmpty();
        RuleFor(x => x.Metrics).NotNull();
    }
}
