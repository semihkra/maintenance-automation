using MaintenanceAutomation.Application.Features.Customers.Commands;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;
using MaintenanceAutomation.Domain.Entities;
using Moq;

namespace MaintenanceAutomation.Tests.Application;

public class CreateCustomerCommandHandlerTests
{
    private readonly Mock<ICustomerRepository> _repoMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IEncryptionService> _encMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly CreateCustomerCommandHandler _handler;

    public CreateCustomerCommandHandlerTests()
    {
        _encMock.Setup(e => e.Encrypt(It.IsAny<string>()))
            .Returns<string>(s => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s)));

        _repoMock.Setup(r => r.AddAsync(It.IsAny<Customer>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _uowMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
            
        _currentUserMock.Setup(c => c.UserId).Returns(Guid.NewGuid());

        _handler = new CreateCustomerCommandHandler(_repoMock.Object, _uowMock.Object, _encMock.Object, _currentUserMock.Object);
    }

    [Fact]
    public async Task Handle_ValidCommand_ReturnsCustomerDto()
    {
        var cmd = new CreateCustomerCommand(
            FullName: "Ahmet Yılmaz",
            CompanyName: "Test A.Ş.",
            Phone: "05551234567",
            Email: "ahmet@test.com",
            Address: "İstanbul"
        );

        var result = await _handler.Handle(cmd, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Ahmet Yılmaz", result.FullName);
        Assert.Equal("Test A.Ş.", result.CompanyName);
        Assert.Equal("05551234567", result.Phone);
        Assert.Equal("ahmet@test.com", result.Email);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task Handle_ValidCommand_CallsEncryptForPhoneAndEmail()
    {
        var cmd = new CreateCustomerCommand("Ad", "Şirket", "05001234567", "test@test.com", null);

        await _handler.Handle(cmd, CancellationToken.None);

        _encMock.Verify(e => e.Encrypt("05001234567"), Times.Once);
        _encMock.Verify(e => e.Encrypt("test@test.com"), Times.Once);
    }

    [Fact]
    public async Task Handle_ValidCommand_SavesChanges()
    {
        var cmd = new CreateCustomerCommand("Ad", "Şirket", "05001234567", "test@test.com", null);

        await _handler.Handle(cmd, CancellationToken.None);

        _uowMock.Verify(u => u.SaveChangesAsync(CancellationToken.None), Times.Once);
    }
}
