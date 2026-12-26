using FluentValidation;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Domain.Constants;

namespace WorkflowSlaEngine.Application.Validation;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpsertTemplateRequestValidator : AbstractValidator<UpsertTemplateRequest>
{
    public UpsertTemplateRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Stages).NotEmpty().Must(s => s.Count is >= 1 and <= 12)
            .WithMessage("A template must contain between 1 and 12 stages.");
        RuleForEach(x => x.Stages).ChildRules(stage =>
        {
            stage.RuleFor(s => s.Name).NotEmpty().MaximumLength(120);
            stage.RuleFor(s => s.Instructions).MaximumLength(2000);
            stage.RuleFor(s => s.RequiredRole).Must(role => AppRoles.All.Contains(role))
                .WithMessage("Required role must be Admin, Approver, or Requester.");
            stage.RuleFor(s => s.SlaHours).InclusiveBetween(1, 720);
        });
    }
}

public sealed class CreateRequestDtoValidator : AbstractValidator<CreateRequestDto>
{
    public CreateRequestDtoValidator()
    {
        RuleFor(x => x.TemplateId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.BusinessJustification).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0).When(x => x.Amount.HasValue);
        RuleFor(x => x.CostCenter).MaximumLength(40);
    }
}

public sealed class UpdateDraftRequestDtoValidator : AbstractValidator<UpdateDraftRequestDto>
{
    public UpdateDraftRequestDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.BusinessJustification).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0).When(x => x.Amount.HasValue);
        RuleFor(x => x.CostCenter).MaximumLength(40);
    }
}

public sealed class StageActionRequestValidator : AbstractValidator<StageActionRequest>
{
    public StageActionRequestValidator()
    {
        RuleFor(x => x.ConcurrencyStamp).NotEmpty();
        RuleFor(x => x.Rationale).MaximumLength(2000);
    }
}
