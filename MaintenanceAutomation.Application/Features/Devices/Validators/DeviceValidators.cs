using FluentValidation;
using MaintenanceAutomation.Application.Features.Devices.Commands;

namespace MaintenanceAutomation.Application.Features.Devices.Validators;

public class CreateDeviceCommandValidator : AbstractValidator<CreateDeviceCommand>
{
    public CreateDeviceCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Model).NotEmpty().MaximumLength(200);
        RuleFor(x => x.SerialNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.InstallDate).NotEmpty();
        RuleFor(x => x.MaintenanceIntervalDays).GreaterThan(0);
    }
}

public class UpdateDeviceCommandValidator : AbstractValidator<UpdateDeviceCommand>
{
    public UpdateDeviceCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Model).NotEmpty().MaximumLength(200);
        RuleFor(x => x.SerialNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MaintenanceIntervalDays).GreaterThan(0);
    }
}
