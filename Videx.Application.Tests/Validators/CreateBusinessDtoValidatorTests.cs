using FluentAssertions;
using Videx.Application.DTOs.Business;
using Videx.Application.Validators;
using Xunit;

namespace Videx.Application.Tests.Validators;

public class CreateBusinessDtoValidatorTests
{
    private readonly CreateBusinessDtoValidator _validator = new();

    [Fact]
    public void Valid_Business_Passes()
    {
        var dto = new CreateBusinessDto("Test Restaurant", "Great food", "Restaurant", "https://test.com", "+1234567890", "test@biz.com");
        _validator.Validate(dto).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Empty_Name_Fails()
    {
        var dto = new CreateBusinessDto("", "Desc", "Restaurant", null, null, null);
        var result = _validator.Validate(dto);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Name");
    }

    [Fact]
    public void Invalid_Website_Url_Fails()
    {
        var dto = new CreateBusinessDto("Test", "Desc", "Restaurant", "not-a-url", null, null);
        var result = _validator.Validate(dto);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Invalid_Email_Fails()
    {
        var dto = new CreateBusinessDto("Test", "Desc", "Restaurant", null, null, "not-an-email");
        var result = _validator.Validate(dto);
        result.IsValid.Should().BeFalse();
    }
}
