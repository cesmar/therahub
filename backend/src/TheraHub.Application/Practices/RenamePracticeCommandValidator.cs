using FluentValidation;

namespace TheraHub.Application.Practices;

public class RenamePracticeCommandValidator : AbstractValidator<RenamePracticeCommand>
{
    public const int NameMaxLength = 150;

    public RenamePracticeCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(NameMaxLength).WithMessage($"El nombre no puede superar los {NameMaxLength} caracteres.");
    }
}
