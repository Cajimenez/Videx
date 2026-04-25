using FluentAssertions;
using Videx.Application.DTOs.Auth;
using Videx.Application.Validators;
using Xunit;

namespace Videx.Application.Tests.Validators;

public class RegisterDtoValidatorTests
{
    private readonly RegisterDtoValidator _validator = new();

    [Fact]
    public void Valid_Registration_Passes()
    {
        var dto = new RegisterDto("John", "Doe", "john@test.com", "Secure@123", "Secure@123", "Client");
        var result = _validator.Validate(dto);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Empty_Email_Fails()
    {
        var dto = new RegisterDto("John", "Doe", "", "Secure@123", "Secure@123", "Client");
        var result = _validator.Validate(dto);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Email");
    }

    [Fact]
    public void Password_Mismatch_Fails()
    {
        var dto = new RegisterDto("John", "Doe", "john@test.com", "Secure@123", "Different@456", "Client");
        var result = _validator.Validate(dto);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Invalid_Role_Fails()
    {
        var dto = new RegisterDto("John", "Doe", "john@test.com", "Secure@123", "Secure@123", "SuperUser");
        var result = _validator.Validate(dto);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Weak_Password_No_Uppercase_Fails()
    {
        var dto = new RegisterDto("John", "Doe", "john@test.com", "secure@123", "secure@123", "Client");
        var result = _validator.Validate(dto);
        result.IsValid.Should().BeFalse();
    }
}
